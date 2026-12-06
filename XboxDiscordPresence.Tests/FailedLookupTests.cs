using System;
using System.ComponentModel;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using Xbox_Discord_Presence.Helpers;
using Xbox_Discord_Presence.Models;
using Xunit;

namespace XboxDiscordPresence.Tests
{
    /// <summary>
    /// The crash in issue #167 came from a search that failed and still returned an account object with no
    /// content, which the load path dereferenced. These tests pin the guard that replaced that dereference
    /// and the text the user sees instead.
    /// </summary>
    public class FailedLookupTests
    {
        [Fact]
        public void FailedSearch_LeavesNoProfileToDereference()
        {
            Assert.False(XboxApiResults.TryGetFirstProfile(null, out _));

            // The exact object SearchXboxAccountAsync returned after any failure before the fix.
            Assert.False(XboxApiResults.TryGetFirstProfile(new SearchAccount(), out _));
            Assert.False(XboxApiResults.TryGetFirstProfile(new SearchAccount { Content = new Content() }, out _));
            Assert.False(XboxApiResults.TryGetFirstProfile(
                new SearchAccount { Content = new Content { ProfileUsers = Array.Empty<ProfileUser>() } }, out _));
        }

        [Fact]
        public void FoundAccount_IsHandedBack()
        {
            SearchAccount accounts = new()
            {
                Content = new Content
                {
                    ProfileUsers = new[] { new ProfileUser { Id = "2533274812345678", Settings = Array.Empty<Setting>() } }
                }
            };

            Assert.True(XboxApiResults.TryGetFirstProfile(accounts, out ProfileUser profile));
            Assert.Equal("2533274812345678", profile.Id);
        }

        [Fact]
        public void FailedPresence_LeavesNoStateToRead()
        {
            Assert.False(XboxApiResults.TryGetPresenceState(null, out _));
            Assert.False(XboxApiResults.TryGetPresenceState(new Presence(), out _));
            Assert.False(XboxApiResults.TryGetPresenceState(new Presence { Content = new Content() }, out _));
        }

        [Fact]
        public void FoundPresence_ReportsItsState()
        {
            Assert.True(XboxApiResults.TryGetPresenceState(
                new Presence { Content = new Content { State = "Online" } }, out string state));
            Assert.Equal("Online", state);
        }

        [Fact]
        public void RejectedKey_IsNamedAsSuch()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException("Unauthorized", null, System.Net.HttpStatusCode.Unauthorized), whileSearching: true);

            Assert.Contains("API key", text);
            Assert.Contains("401", text);
        }

        [Fact]
        public void RateLimit_SaysToWait()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException("Too many requests", null, System.Net.HttpStatusCode.TooManyRequests), whileSearching: false);

            Assert.Contains("rate limit", text);
        }

        [Fact]
        public void MissingGamertag_IsNamedAsSuch()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException("Not found", null, System.Net.HttpStatusCode.NotFound), whileSearching: true);

            Assert.Contains("Gamertag", text);
        }

        [Fact]
        public void TlsFailure_ExplainsTls13AndTheBridge()
        {
            string text = XboxApiResults.DescribeFailure(ApiRequestPolicyTests.TlsVersionFailure(), whileSearching: true);

            Assert.Contains("TLS 1.3", text);
            Assert.Contains("local bridge", text);
            Assert.DoesNotContain("NullReferenceException", text);
            Assert.DoesNotContain("   at ", text);
        }

        [Fact]
        public void RefusedLocalProxy_IsNamedAsAProxy()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException(
                    "No connection could be made because the target machine actively refused it. (127.0.0.1:8888)",
                    new SocketException((int)SocketError.ConnectionRefused)),
                whileSearching: true);

            Assert.Contains("127.0.0.1:8888", text);
            Assert.Contains("proxy", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Proxy", text);
            Assert.DoesNotContain("antivirus", text, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void RefusedConnectionWithoutAProxy_StaysGeneric()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException("Connection refused", new SocketException((int)SocketError.ConnectionRefused)),
                whileSearching: true);

            Assert.Contains("Could not reach api.xbl.io", text);
            Assert.DoesNotContain("proxy at", text);
        }

        [Fact]
        public void NoConnectivity_IsNotBlamedOnTls()
        {
            string text = XboxApiResults.DescribeFailure(
                new HttpRequestException("Connection refused", new SocketException((int)SocketError.ConnectionRefused)),
                whileSearching: true);

            Assert.Contains("Could not reach api.xbl.io", text);
        }

        [Fact]
        public void UnknownFailure_DoesNotThrowAndDoesNotLeakAStackTrace()
        {
            string text = XboxApiResults.DescribeFailure(null, whileSearching: false);

            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.DoesNotContain("   at ", text);
        }

        [Fact]
        public void CertificateFailure_IsNotReportedAsATlsVersionProblem()
        {
            string text = XboxApiResults.DescribeFailure(
                new AuthenticationException("The remote certificate is invalid according to the validation procedure."),
                whileSearching: true);

            Assert.DoesNotContain("TLS 1.3", text);
        }
    }
}
