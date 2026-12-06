using System;
using System.Threading.Tasks;
using Xbox_Discord_Presence.Helpers;
using Xunit;

namespace XboxDiscordPresence.Tests
{
    /// <summary>
    /// Starts the real helper binary. The forwarding itself (method, headers, body, streaming, TLS 1.3) is
    /// covered by the Go tests next to the helper; this checks the part the app depends on: a loopback
    /// address comes back, and the process goes away when the app stops it.
    /// </summary>
    public class LocalBridgeProcessTests
    {
        [Fact]
        public async Task BridgeReportsALoopbackPortAndStops()
        {
            Assert.True(LocalBridgeProcess.IsAvailable,
                LocalBridgeProcess.ExecutableName + " was not found next to the test binaries; build the bridge first.");

            LocalBridgeProcess bridge = new(_ => { });
            try
            {
                string error = await bridge.TryStartAsync();

                Assert.Null(error);
                Assert.NotNull(bridge.BaseAddress);
                Assert.StartsWith("http://127.0.0.1:", bridge.BaseAddress);

                Uri address = new(bridge.BaseAddress);
                Assert.True(address.IsLoopback);
                Assert.True(address.Port > 0);
                Assert.True(bridge.IsRunning);
            }
            finally
            {
                bridge.Stop();
            }

            Assert.False(bridge.IsRunning);
            Assert.Null(bridge.BaseAddress);
        }

        [Fact]
        public void ClientReadsTheForceSwitchFromTheEnvironmentOnlyWhenSet()
        {
            string original = Environment.GetEnvironmentVariable(ApiRequestPolicy.BridgeModeVariable);
            try
            {
                Environment.SetEnvironmentVariable(ApiRequestPolicy.BridgeModeVariable, "force");
                using (XboxApiClient forced = new(() => true, _ => { }))
                {
                    Assert.True(forced.IsForced);
                }

                Environment.SetEnvironmentVariable(ApiRequestPolicy.BridgeModeVariable, null);
                using (XboxApiClient normal = new(() => true, _ => { }))
                {
                    // Unset: the direct connection is still tried first, so a working direct path never touches the bridge.
                    Assert.False(normal.IsForced);
                    Assert.False(normal.IsBridged);
                    Assert.Equal(ApiRoute.Direct, ApiRequestPolicy.RouteFor(bridgeEnabled: true, bridgeAvailable: true, alreadyBridged: false));
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(ApiRequestPolicy.BridgeModeVariable, original);
            }
        }

        [Fact]
        public void ApiClientStartsWithNoBridge()
        {
            using XboxApiClient client = new(() => true, _ => { });

            Assert.False(client.IsBridged);
            Assert.Null(client.BridgeAddress);
            Assert.False(client.TakeBridgeNotice());
        }
    }
}
