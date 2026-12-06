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
        private const string ReadyPrefix = "LISTENING ";
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

        private static byte[] embeddedCache;
        private static bool embeddedLookedUp;

        private readonly Action<string> _log;
        private readonly string _executablePath;
        private readonly byte[] _embeddedBinary;
        private readonly string[] _extraArguments;
        private Process _process;
        private int _port;

        /// <param name="executablePath">An explicit helper to use instead of the embedded copy.</param>
        /// <param name="embeddedBinary">Expected bytes for the extracted copy; null reads them from the app.</param>
        public LocalBridgeProcess(Action<string> log, string executablePath = null, byte[] embeddedBinary = null, params string[] extraArguments)
        {
            _log = log;
            _executablePath = executablePath;
            _embeddedBinary = embeddedBinary;
            _extraArguments = extraArguments ?? Array.Empty<string>();
        }

        /// <summary>True when the app carries the helper or one sits next to it, or an override points at one.</summary>
        public static bool IsAvailable(string executablePath = null)
        {
            if (!string.IsNullOrWhiteSpace(executablePath))
            {
                return File.Exists(executablePath);
            }

            return HasEmbedded || File.Exists(Path.Combine(AppContext.BaseDirectory, BridgeBinary.FileName));
        }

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

            string executable = ResolveExecutable(out string resolveError);
            if (executable is null)
            {
                return resolveError;
            }

            Process process = new()
            {
                StartInfo = new ProcessStartInfo(executable)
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

        /// <summary>
        /// An explicit path wins, then the helper embedded in the app (extracted and verified), then a
        /// helper next to the executable so folder builds keep working without extracting anything.
        /// </summary>
        private string ResolveExecutable(out string error)
        {
            error = null;

            if (!string.IsNullOrWhiteSpace(_executablePath))
            {
                if (File.Exists(_executablePath))
                {
                    return _executablePath;
                }

                error = "the configured bridge path does not exist: " + _executablePath;
                return null;
            }

            byte[] embedded = _embeddedBinary ?? Embedded;
            if (embedded is not null)
            {
                return BridgeBinary.EnsureExtracted(BridgeBinary.DefaultDirectory, embedded, out error);
            }

            string beside = Path.Combine(AppContext.BaseDirectory, BridgeBinary.FileName);
            if (File.Exists(beside))
            {
                return beside;
            }

            error = BridgeBinary.FileName + " is not embedded in the app and is not next to it";
            return null;
        }

        private static byte[] Embedded
        {
            get
            {
                if (!embeddedLookedUp)
                {
                    embeddedCache = BridgeBinary.ReadEmbedded();
                    embeddedLookedUp = true;
                }

                return embeddedCache;
            }
        }

        private static bool HasEmbedded => Embedded is not null;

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
