using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>
    /// Runs xbl-bridge.exe, the small helper that can complete a TLS 1.3 handshake because it uses its
    /// own TLS implementation instead of Windows Schannel. The helper listens on loopback only, picks a
    /// free port and reports it on stdout; it exits when this process goes away.
    /// </summary>
    internal sealed class LocalBridgeProcess : IDisposable
    {
        public const string ExecutableName = "xbl-bridge.exe";

        private const string ReadyPrefix = "LISTENING ";
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

        private readonly Action<string> _log;
        private readonly string[] _extraArguments;
        private Process _process;
        private int _port;

        public LocalBridgeProcess(Action<string> log, params string[] extraArguments)
        {
            _log = log;
            _extraArguments = extraArguments ?? Array.Empty<string>();
        }

        public static string ExecutablePath => Path.Combine(AppContext.BaseDirectory, ExecutableName);

        public static bool IsAvailable => File.Exists(ExecutablePath);

        public bool IsRunning => _process is { HasExited: false };

        /// <summary>The loopback address to send requests to, or null before the helper started.</summary>
        public string BaseAddress => _port > 0 ? "http://127.0.0.1:" + _port : null;

        /// <summary>
        /// Starts the helper and waits for the port it chose. Returns null on success, otherwise the
        /// reason it could not start; a failure here must leave the app on its direct connection.
        /// </summary>
        public async Task<string> TryStartAsync()
        {
            if (IsRunning)
            {
                return null;
            }

            if (!IsAvailable)
            {
                return ExecutableName + " is not next to the app";
            }

            Process process = new()
            {
                StartInfo = new ProcessStartInfo(ExecutablePath)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            process.StartInfo.ArgumentList.Add("-listen");
            process.StartInfo.ArgumentList.Add("127.0.0.1:0");
            foreach (string argument in _extraArguments)
            {
                process.StartInfo.ArgumentList.Add(argument);
            }

            // The helper logs one line per request and never a header value, so its stderr is safe to keep.
            process.ErrorDataReceived += (_, line) =>
            {
                if (!string.IsNullOrWhiteSpace(line.Data))
                {
                    _log?.Invoke("Bridge: " + line.Data);
                }
            };

            try
            {
                if (!process.Start())
                {
                    process.Dispose();
                    return "the bridge process did not start";
                }
            }
            catch (Exception ex)
            {
                process.Dispose();
                return ex.Message;
            }

            process.BeginErrorReadLine();

            Task<string> ready = process.StandardOutput.ReadLineAsync();
            Task finished = await Task.WhenAny(ready, Task.Delay(StartTimeout)).ConfigureAwait(false);
            if (finished != ready)
            {
                Stop(process);
                return "the bridge did not report a port in time";
            }

            string line = await ready.ConfigureAwait(false);
            if (!TryReadAddress(line, out int port))
            {
                Stop(process);
                return "the bridge reported an unexpected address: " + (line ?? "nothing");
            }

            _process = process;
            _port = port;
            _log?.Invoke("Local bridge listening on " + BaseAddress);
            return null;
        }

        public void Stop()
        {
            Process process = _process;
            _process = null;
            _port = 0;

            if (process is null)
            {
                return;
            }

            Stop(process);
        }

        public void Dispose()
        {
            Stop();
        }

        private void Stop(Process process)
        {
            // Closing stdin asks the helper to shut down on its own; killing is the fallback.
            try
            {
                process.StandardInput.Close();
            }
            catch (Exception ex)
            {
                _log?.Invoke("Could not ask the local bridge to stop: " + ex.Message);
            }

            try
            {
                if (!process.HasExited && !process.WaitForExit(1000))
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (Exception ex)
            {
                _log?.Invoke("Could not stop the local bridge: " + ex.Message);
            }

            try
            {
                process.Dispose();
            }
            catch (Exception ex)
            {
                _log?.Invoke("Could not release the local bridge process: " + ex.Message);
            }
        }

        private static bool TryReadAddress(string line, out int port)
        {
            port = 0;

            if (line is null || !line.StartsWith(ReadyPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            if (!Uri.TryCreate(line.Substring(ReadyPrefix.Length).Trim(), UriKind.Absolute, out Uri address))
            {
                return false;
            }

            if (!address.IsLoopback || address.Port <= 0)
            {
                return false;
            }

            port = address.Port;
            return true;
        }
    }
}
