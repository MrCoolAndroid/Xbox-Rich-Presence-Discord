using System;
using Xbox_Discord_Presence.Helpers;
using Xbox_Discord_Presence.Models;
using Xunit;

namespace XboxDiscordPresence.Tests
{
    /// <summary>
    /// The saved device in settings.json was only checked against the devices the account has online, and a
    /// saved one that is not there (a replaced console, an id from an older setup) fell into the same branch
    /// as a console that is switched off: wait and retry, forever. These tests pin the outcomes that replaced
    /// that loop.
    /// </summary>
    public class DeviceSelectionTests
    {
        [Fact]
        public void SavedDeviceOnline_IsUsed()
        {
            Assert.Equal(DeviceChoice.UseSaved, DeviceSelection.Decide(new[] { "Scarlett", "XboxOne" }, "XboxOne"));
        }

        [Fact]
        public void SavedDeviceOffline_WaitsForIt()
        {
            // The presence response only lists online devices, so a console that is off leaves an empty list.
            Assert.Equal(DeviceChoice.WaitForConsole, DeviceSelection.Decide(Array.Empty<string>(), "XboxOne"));
            Assert.Equal(DeviceChoice.WaitForConsole, DeviceSelection.Decide(new[] { "", null }, "XboxOne"));
        }

        [Fact]
        public void SavedDeviceMissing_AsksTheUser()
        {
            Assert.Equal(DeviceChoice.AskUser, DeviceSelection.Decide(new[] { "Scarlett" }, "XboxOne"));
            Assert.Equal(DeviceChoice.AskUser, DeviceSelection.Decide(new[] { "Scarlett" }, null));
            Assert.Equal(DeviceChoice.AskUser, DeviceSelection.Decide(new[] { "Scarlett" }, ""));
        }

        [Fact]
        public void NoDevicesAtAll_WaitsOnlySoLong()
        {
            Assert.Equal(DeviceChoice.WaitForConsole, DeviceSelection.Decide(null, "XboxOne"));

            // The wait has an end, so the screen cannot stay on the retrying line forever.
            Assert.InRange(DeviceSelection.MaxOfflineRetries, 1, 60);
            Assert.Contains("Turn the console on", DeviceSelection.DescribeNoOnlineConsole());
        }

        [Fact]
        public void ChoosingADevice_PersistsIt()
        {
            Settings settings = new() { Device = "XboxOne" };
            int writes = 0;

            DeviceSelection.SaveChoice(settings, () => writes++, "Scarlett");

            Assert.Equal("Scarlett", settings.Device);
            Assert.Equal(1, writes);

            // settings.json is the serialized Settings object, so the choice has to survive that.
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(settings);
            Assert.Equal("Scarlett", Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(json).Device);
        }
    }
}
