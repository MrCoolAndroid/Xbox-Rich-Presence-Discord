using System;
using System.Collections.Generic;
using System.Linq;
using Xbox_Discord_Presence.Models;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>
    /// What to do with the device saved in settings.json, given the devices the account has online.
    /// </summary>
    internal enum DeviceChoice
    {
        /// <summary>The saved device is in the list: use it.</summary>
        UseSaved,

        /// <summary>The saved device is not in the list any more: let the user pick from what exists.</summary>
        AskUser,

        /// <summary>Nothing is online, so there is nothing to pick yet: wait for the console.</summary>
        WaitForConsole
    }

    /// <summary>
    /// The presence response only lists devices that are online right now, which is why a console that is
    /// off and a device that no longer exists on the account looked the same: both left the saved device
    /// missing from the list. They are not the same problem. An empty list is a console that is off and is
    /// waited for; a list without the saved device is a replaced console or an id from an older setup and
    /// has to be asked about once, never retried forever.
    /// </summary>
    internal static class DeviceSelection
    {
        /// <summary>
        /// How many timed waits a device that is not online gets before the app stops and says so.
        /// </summary>
        public const int MaxOfflineRetries = 6;

        public static DeviceChoice Decide(IEnumerable<string> onlineDevices, string savedDevice)
        {
            string[] devices = (onlineDevices ?? Enumerable.Empty<string>())
                .Where(device => !string.IsNullOrWhiteSpace(device))
                .ToArray();

            if (devices.Length == 0)
            {
                return DeviceChoice.WaitForConsole;
            }

            if (string.IsNullOrWhiteSpace(savedDevice))
            {
                return DeviceChoice.AskUser;
            }

            return devices.Contains(savedDevice) ? DeviceChoice.UseSaved : DeviceChoice.AskUser;
        }

        /// <summary>
        /// Shown when there is nothing to pick from, so the screen explains the wait instead of an error code.
        /// </summary>
        public static string DescribeNoOnlineConsole()
        {
            return "No device from your Xbox account is online right now, so there is no presence to show. "
                 + "Turn the console on (or start a game on it), then press Start again. "
                 + "If you use a different console now, the app asks you to pick one as soon as it is online.";
        }

        /// <summary>
        /// Stores a picked device and writes it out, so the choice is used from the next start as well.
        /// </summary>
        public static void SaveChoice(Settings settings, Action writeSettings, string device)
        {
            settings.Device = device;
            writeSettings?.Invoke();
        }
    }
}
