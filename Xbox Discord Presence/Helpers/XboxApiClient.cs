using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>
    /// Calls the xbl.io API directly, or through the loopback bridge when this Windows cannot make a
    /// TLS 1.3 connection on its own. A call is retried through the bridge at most once, and only for a
    /// TLS version failure: if TLS 1.2 already works, the bridge is never touched.
    /// </summary>
    public sealed class XboxApiClient : IDisposable
    {
        public const string ApiOrigin = "https://api.xbl.io";

        private readonly Func<bool> _bridgeEnabled;
        private readonly Func<bool> _bridgeAvailable;
        private readonly Action<string> _log;
        private readonly LocalBridgeProcess _bridge;
        private readonly HttpClient _direct = new();
        private readonly HttpClient _bridged = new(new HttpClientHandler { UseProxy = false });
        private int _bridgeNoticePending;

        public XboxApiClient(Func<bool> bridgeEnabled, Action<string> log, string bridgePath = null)
        {
            _bridgeEnabled = bridgeEnabled ?? throw new ArgumentNullException(nameof(bridgeEnabled));
            _log = log;
            _bridge = new LocalBridgeProcess(log, bridgePath);
            _bridgeAvailable = () => LocalBridgeProcess.IsAvailable(bridgePath);

            IsForced = ApiRequestPolicy.IsForceRequested(Environment.GetEnvironmentVariable(ApiRequestPolicy.BridgeModeVariable));
            if (IsForced)
            {
                _log?.Invoke("XRP_BRIDGE=force: sending Xbox API calls through the local bridge");
            }
        }

        /// <summary>True when the diagnostic force switch asked for the bridge regardless of the direct connection.</summary>
        public bool IsForced { get; }

        /// <summary>True once requests have been switched to the loopback bridge.</summary>
        public bool IsBridged { get; private set; }

        /// <summary>The address requests are forwarded through, or null while they go direct.</summary>
        public string BridgeAddress => IsBridged ? _bridge.BaseAddress : null;

        /// <summary>True exactly once per app run, when the user still has to be told about the bridge.</summary>
        public bool TakeBridgeNotice()
        {
            return Interlocked.Exchange(ref _bridgeNoticePending, 0) == 1;
        }

        public async Task<string> GetStringAsync(string path, string apiKey, string language)
        {
            if (!IsBridged && ApiRequestPolicy.ShouldBeginWithBridge(_bridgeEnabled(), _bridgeAvailable(), IsForced))
            {
                // The diagnostic switch behaves like a TLS version failure: bridge first, no direct attempt.
                if (!await ActivateBridgeAsync())
                {
                    _log?.Invoke("XRP_BRIDGE=force was set but the local bridge could not start, using the direct connection");
                }
            }

            if (IsBridged)
            {
                return await SendAsync(_bridged, _bridge.BaseAddress, path, apiKey, language);
            }

            try
            {
                return await SendAsync(_direct, ApiOrigin, path, apiKey, language);
            }
            catch (Exception failure) when (ApiRequestPolicy.ShouldRetryThroughBridge(_bridgeEnabled(), _bridgeAvailable(), IsBridged, failure))
            {
                _log?.Invoke("api.xbl.io refused the TLS handshake this PC offered, retrying once through the local bridge");
                if (!await ActivateBridgeAsync())
                {
                    throw;
                }

                return await SendAsync(_bridged, _bridge.BaseAddress, path, apiKey, language);
            }
        }

        public void Stop()
        {
            _bridge.Stop();
            IsBridged = false;
        }

        public void Dispose()
        {
            _direct.Dispose();
            _bridged.Dispose();
            _bridge.Dispose();
        }

        private async Task<bool> ActivateBridgeAsync()
        {
            string error = await _bridge.TryStartAsync();
            if (error is not null)
            {
                // Fail safe: stay on the direct connection, which reports the TLS problem to the user.
                _log?.Invoke("The local bridge could not start, staying on the direct connection: " + error);
                return false;
            }

            IsBridged = true;
            Interlocked.Exchange(ref _bridgeNoticePending, 1);
            _log?.Invoke("Forwarding xbl.io requests through the local bridge at " + _bridge.BaseAddress);
            return true;
        }

        private static async Task<string> SendAsync(HttpClient client, string origin, string path, string apiKey, string language)
        {
            if (origin is null)
            {
                throw new InvalidOperationException("The local bridge did not report an address.");
            }

            using HttpRequestMessage request = new(HttpMethod.Get, origin + path);
            request.Headers.TryAddWithoutValidation("X-Authorization", apiKey);

            string culture = language switch
            {
                "Spanish" => "es-AR",
                "English" => "en-US",
                _ => null
            };

            if (culture is not null)
            {
                request.Headers.TryAddWithoutValidation("Accept-Language", culture);
            }

            using HttpResponseMessage response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
    }
}
