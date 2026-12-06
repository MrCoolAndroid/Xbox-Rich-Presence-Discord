using System;
using System.ComponentModel;
using System.Security.Authentication;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>Where an API call goes: straight to xbl.io, or through the loopback bridge.</summary>
    internal enum ApiRoute
    {
        Direct,
        LocalBridge
    }

    /// <summary>
    /// Decides when the loopback bridge is used. It is only ever a fallback for one failure: the server
    /// refusing the TLS version this Windows can offer, which is what Windows 10 hits now that
    /// api.xbl.io requires TLS 1.3. Auth, rate limit, missing gamertag and connection failures stay direct,
    /// because the bridge cannot fix any of them.
    /// </summary>
    internal static class ApiRequestPolicy
    {
        /// <summary>
        /// Diagnostic switch: set XRP_BRIDGE=force to send API calls through the bridge even though the
        /// direct connection works. It exists to exercise the bridge on Windows 11; unset, nothing changes.
        /// </summary>
        public const string BridgeModeVariable = "XRP_BRIDGE";

        public const string ForceValue = "force";

        // Schannel results that mean "this Windows cannot negotiate a TLS version the server accepts".
        // SEC_E_ILLEGAL_MESSAGE is the peer's alert it could not act on (usually ProtocolVersion);
        // SEC_E_UNSUPPORTED_FUNCTION is what Windows 10 reports when TLS 1.3 is requested and the OS
        // has no support for it. Certificate codes (0x800B0109, 0x80090325, ...) must never match.
        private const int SecEIllegalMessage = unchecked((int)0x80090326);
        private const int SecEUnsupportedFunction = unchecked((int)0x80090302);

        public static ApiRoute RouteFor(bool bridgeEnabled, bool bridgeAvailable, bool alreadyBridged)
        {
            return bridgeEnabled && bridgeAvailable && alreadyBridged ? ApiRoute.LocalBridge : ApiRoute.Direct;
        }

        /// <summary>True only for exactly "force" (case and surrounding spaces ignored); anything else is off.</summary>
        public static bool IsForceRequested(string bridgeMode)
        {
            return string.Equals(bridgeMode?.Trim(), ForceValue, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The forced switch skips the direct attempt, so the bridge is used from the first call.</summary>
        public static bool ShouldBeginWithBridge(bool bridgeEnabled, bool bridgeAvailable, bool forced)
        {
            return bridgeEnabled && bridgeAvailable && forced;
        }

        public static bool ShouldRetryThroughBridge(bool bridgeEnabled, bool bridgeAvailable, bool alreadyBridged, Exception failure)
        {
            return !alreadyBridged && bridgeEnabled && bridgeAvailable && IsTlsVersionFailure(failure);
        }

        /// <summary>
        /// True only for "the TLS version you offered is not accepted", never for a certificate problem,
        /// a timeout or an HTTP status: those would fail through the bridge as well. Matches the HRESULT
        /// through the whole inner-exception chain, because the message text is localized and the code
        /// differs between Windows builds (0x80090326 on one, 0x80090302 on the tester's Windows 10).
        /// </summary>
        public static bool IsTlsVersionFailure(Exception failure)
        {
            for (Exception current = failure; current is not null; current = current.InnerException)
            {
                if (IsTlsVersionHResult(current.HResult))
                {
                    return true;
                }

                if (current is Win32Exception win32 && IsTlsVersionHResult(win32.NativeErrorCode))
                {
                    return true;
                }

                // Some builds name the alert without a code we recognise, so the name still counts.
                if (current is AuthenticationException && MentionsProtocolVersion(current.Message))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsTlsVersionHResult(int hresult)
        {
            return hresult == SecEIllegalMessage || hresult == SecEUnsupportedFunction;
        }

        private static bool MentionsProtocolVersion(string message)
        {
            return message is not null
                && (message.IndexOf("ProtocolVersion", StringComparison.OrdinalIgnoreCase) >= 0
                    || message.IndexOf("protocol version", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
