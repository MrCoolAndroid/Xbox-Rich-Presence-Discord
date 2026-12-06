using System;
using System.ComponentModel;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using Xbox_Discord_Presence.Helpers;
using Xunit;

namespace XboxDiscordPresence.Tests
{
    /// <summary>
    /// The bridge is a narrow fallback: it must only ever be used for "this Windows cannot speak the TLS
    /// version the API requires", and only once. Every other failure has to stay on the direct connection.
    /// </summary>
    public class ApiRequestPolicyTests
    {
        [Fact]
        public void DirectConnection_IsUsedWhileNothingHasFailed()
        {
            Assert.Equal(ApiRoute.Direct, ApiRequestPolicy.RouteFor(bridgeEnabled: true, bridgeAvailable: true, alreadyBridged: false));
        }

        [Fact]
        public void Bridge_IsUsedForLaterCallsOnceItIsActive()
        {
            Assert.Equal(ApiRoute.LocalBridge, ApiRequestPolicy.RouteFor(bridgeEnabled: true, bridgeAvailable: true, alreadyBridged: true));
        }

        [Fact]
        public void Bridge_IsNotUsedWhenTheSettingIsOff()
        {
            Assert.Equal(ApiRoute.Direct, ApiRequestPolicy.RouteFor(bridgeEnabled: false, bridgeAvailable: true, alreadyBridged: true));
        }

        [Fact]
        public void Bridge_IsNotUsedWhenTheHelperIsMissing()
        {
            Assert.Equal(ApiRoute.Direct, ApiRequestPolicy.RouteFor(bridgeEnabled: true, bridgeAvailable: false, alreadyBridged: true));
        }

        [Fact]
        public void TlsVersionAlert_RetriesThroughTheBridge()
        {
            Exception failure = TlsVersionFailure();

            Assert.True(ApiRequestPolicy.IsTlsVersionFailure(failure));
            Assert.True(ApiRequestPolicy.ShouldRetryThroughBridge(true, true, false, failure));
        }

        [Fact]
        public void TlsVersionAlert_IsNotRetriedWhenTheBridgeIsSwitchedOff()
        {
            Assert.False(ApiRequestPolicy.ShouldRetryThroughBridge(false, true, false, TlsVersionFailure()));
        }

        [Fact]
        public void TlsVersionAlert_IsNotRetriedWhenTheHelperIsMissing()
        {
            Assert.False(ApiRequestPolicy.ShouldRetryThroughBridge(true, false, false, TlsVersionFailure()));
        }

        [Fact]
        public void TlsVersionAlert_IsNotRetriedTwice()
        {
            Assert.False(ApiRequestPolicy.ShouldRetryThroughBridge(true, true, true, TlsVersionFailure()));
        }

        [Fact]
        public void OtherFailures_NeverUseTheBridge()
        {
            Exception[] failures =
            {
                new HttpRequestException("Unauthorized", null, System.Net.HttpStatusCode.Unauthorized),
                new HttpRequestException("Too many requests", null, System.Net.HttpStatusCode.TooManyRequests),
                new HttpRequestException("Not found", null, System.Net.HttpStatusCode.NotFound),
                new AuthenticationException("The remote certificate is invalid according to the validation procedure."),
                new SocketException((int)SocketError.HostNotFound),
                new TimeoutException("The operation has timed out."),
                new InvalidOperationException("something else")
            };

            foreach (Exception failure in failures)
            {
                Assert.False(ApiRequestPolicy.IsTlsVersionFailure(failure), failure.Message);
                Assert.False(ApiRequestPolicy.ShouldRetryThroughBridge(true, true, false, failure), failure.Message);
            }
        }

        internal static Exception TlsVersionFailure()
        {
            // The exception chain the app gets on Windows 10, as reported in issue #167.
            return new HttpRequestException(
                "The SSL connection could not be established, see inner exception.",
                new AuthenticationException(
                    "Authentication failed because the remote party sent a TLS alert: 'ProtocolVersion'.",
                    new Win32Exception(unchecked((int)0x80090326))));
        }
    }
}
