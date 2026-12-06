using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using Xbox_Discord_Presence.Models;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>
    /// Null safe readers for xbl.io responses and the text shown to the user when a lookup fails.
    /// A failed lookup must never reach the UI as a half filled object: these helpers report it instead
    /// of letting the caller dereference it.
    /// </summary>
    internal static class XboxApiResults
    {
        private static readonly Regex LoopbackEndpoint = new(@"\b(?:127\.0\.0\.1|localhost|\[::1\]):\d+", RegexOptions.IgnoreCase);
        /// <summary>
        /// Gets the first profile of a search response, or false when the search failed and left no usable account.
        /// </summary>
        public static bool TryGetFirstProfile(SearchAccount accounts, out ProfileUser profile)
        {
            profile = null;

            if (accounts?.Content?.ProfileUsers is not { Length: > 0 })
            {
                return false;
            }

            profile = accounts.Content.ProfileUsers[0];
            return profile is not null;
        }

        /// <summary>
        /// Gets the state of a presence response, or false when the presence request failed and left no content.
        /// </summary>
        public static bool TryGetPresenceState(Presence presence, out string state)
        {
            state = null;

            if (presence?.Content?.State is null)
            {
                return false;
            }

            state = presence.Content.State;
            return true;
        }

        /// <summary>
        /// Turns a failed xbl.io call into something the user can act on: what failed and what to try.
        /// </summary>
        public static string DescribeFailure(Exception exception, bool whileSearching)
        {
            string action = whileSearching ? "search your Xbox account" : "read your Xbox presence";
            HttpRequestException httpException = Find<HttpRequestException>(exception);

            if (httpException?.StatusCode == HttpStatusCode.Unauthorized || httpException?.StatusCode == HttpStatusCode.Forbidden)
            {
                return "xbl.io rejected your API key while trying to " + action + " (HTTP " + (int)httpException.StatusCode.Value + "). "
                     + "Open https://xbl.io, create a new key, replace OXBL_API in settings.json with it, then restart the app.";
            }

            if (httpException?.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return "xbl.io is rate limiting this API key, so it could not " + action + " (HTTP 429). Wait a few minutes and try again.";
            }

            if (httpException?.StatusCode == HttpStatusCode.NotFound)
            {
                return whileSearching
                    ? "The Gamertag was not found! Check for any typos"
                    : "xbl.io has no presence for this account (HTTP 404). Check the Gamertag in settings.json.";
            }

            if (httpException?.StatusCode is not null)
            {
                return "xbl.io answered HTTP " + (int)httpException.StatusCode.Value + " while trying to " + action + ". "
                     + "The service may be down; try again in a few minutes.";
            }

            if (TryFindLocalProxy(exception, out string proxyEndpoint))
            {
                return "A local proxy at " + proxyEndpoint + " refused the connection while trying to " + action + ". "
                     + "A proxy is configured on this PC but nothing is listening there, usually mitmproxy or Fiddler left over from "
                     + "forwarding the connection by hand. Close it and turn off the proxy in Windows Settings > Network & Internet > Proxy, "
                     + "then try again.";
            }

            if (ApiRequestPolicy.IsTlsVersionFailure(exception))
            {
                return "This PC could not make the secure (TLS) connection api.xbl.io now requires, so the app could not " + action + ". "
                     + "xbl.io only accepts TLS 1.3 and Windows 10 has no TLS 1.3. "
                     + "Turn the local bridge back on in Settings: it forwards these requests through a small helper on this PC. "
                     + "Windows 11 does not need it.";
            }

            if (IsCertificateFailure(exception))
            {
                return "Windows could not verify the certificate api.xbl.io presented while trying to " + action + ". "
                     + "This is usually a proxy, an antivirus that scans HTTPS, or a wrong system clock. Check those, then try again.";
            }

            if (IsSecureChannelFailure(exception))
            {
                return "Windows could not complete the secure (TLS) connection to api.xbl.io, so the app could not " + action + ". "
                     + "An antivirus that scans HTTPS, a VPN or a proxy is the usual cause; turn it off and try again.";
            }

            if (Find<SocketException>(exception) is not null || Find<TimeoutException>(exception) is not null
                || Find<OperationCanceledException>(exception) is not null)
            {
                return "Could not reach api.xbl.io to " + action + ". Check your internet connection, firewall and proxy, then try again.";
            }

            string detail = string.IsNullOrWhiteSpace(exception?.Message)
                ? exception?.GetType().Name ?? "unknown error"
                : exception.GetType().Name + ": " + exception.Message;

            return "Could not " + action + ": " + detail;
        }

        /// <summary>
        /// A refused connection to a loopback address is a local proxy (mitmproxy, Fiddler) that is
        /// configured or running but not listening, not a network or antivirus problem.
        /// </summary>
        private static bool TryFindLocalProxy(Exception exception, out string endpoint)
        {
            endpoint = null;

            SocketException socket = Find<SocketException>(exception);
            if (socket is null || socket.SocketErrorCode != SocketError.ConnectionRefused)
            {
                return false;
            }

            for (Exception current = exception; current is not null; current = current.InnerException)
            {
                Match match = LoopbackEndpoint.Match(current.Message ?? string.Empty);
                if (match.Success)
                {
                    endpoint = match.Value;
                    return true;
                }
            }

            return false;
        }

        private static bool IsCertificateFailure(Exception exception)
        {
            for (Exception current = exception; current is not null; current = current.InnerException)
            {
                if (current is AuthenticationException && current.Message.IndexOf("certificate", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSecureChannelFailure(Exception exception)
        {
            for (Exception current = exception; current is not null; current = current.InnerException)
            {
                if (current is AuthenticationException || current is IOException)
                {
                    return true;
                }
            }

            return false;
        }

        private static T Find<T>(Exception exception) where T : Exception
        {
            for (Exception current = exception; current is not null; current = current.InnerException)
            {
                if (current is T match)
                {
                    return match;
                }
            }

            return null;
        }
    }
}
