using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Xbox_Discord_Presence.Models
{
    public class Settings
    {
        [JsonProperty("Gamertag", NullValueHandling = NullValueHandling.Ignore)]
        public string Gamertag { get; set; }

        [JsonProperty("OXBL_API", NullValueHandling = NullValueHandling.Ignore)]
        public string OXBLAPI { get; set; }
        [JsonProperty("OfflineLookup", NullValueHandling = NullValueHandling.Ignore)]
        public bool OfflineLookup { get; set; }

        [JsonProperty("RateLimit", NullValueHandling = NullValueHandling.Ignore)]
        public bool RateLimit { get; set; }

        [JsonProperty("Language", NullValueHandling = NullValueHandling.Ignore)]
        public string Language { get; set; }

        [JsonProperty("Device", NullValueHandling = NullValueHandling.Ignore)]
        public string? Device { get; set; }

        [JsonProperty("IconMethod", NullValueHandling = NullValueHandling.Ignore)]
        public long? IconMethod { get; set; }

        [JsonProperty("SGDB_API", NullValueHandling = NullValueHandling.Ignore)]
        public string SGDBAPI { get; set; }

        [JsonProperty("QuietMode", NullValueHandling = NullValueHandling.Ignore)]
        public bool QuietMode { get; set; }

        // On by default: it only ever runs after a TLS 1.3 failure, and Windows 10 needs it to reach the API at all.
        [JsonProperty("TlsBridge", NullValueHandling = NullValueHandling.Ignore)]
        public bool TlsBridge { get; set; } = true;

        // Optional: an explicit helper to run instead of the copy the app unpacks to %LOCALAPPDATA%.
        [JsonProperty("TlsBridgePath", NullValueHandling = NullValueHandling.Ignore)]
        public string TlsBridgePath { get; set; }
    }
}
