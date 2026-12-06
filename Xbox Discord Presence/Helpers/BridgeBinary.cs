using System;
using System.IO;
using System.Reflection;

namespace Xbox_Discord_Presence.Helpers
{
    /// <summary>
    /// Finds and prepares xbl-bridge.exe. In the single-file release the helper is embedded in the app, so
    /// it is written to %LOCALAPPDATA% on first use and compared against the embedded bytes before it is
    /// ever started, so a modified copy is not run.
    /// </summary>
    internal static class BridgeBinary
    {
        public const string FileName = "xbl-bridge.exe";

        public const string ResourceName = "Xbox_Discord_Presence.xbl-bridge.exe";

        /// <summary>Where the embedded helper is unpacked: %LOCALAPPDATA%\XboxDiscordPresence\bridge.</summary>
        public static string DefaultDirectory =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "XboxDiscordPresence",
                "bridge");

        /// <summary>The helper shipped inside this assembly, or null for a build that has no helper embedded.</summary>
        public static byte[] ReadEmbedded()
        {
            Assembly assembly = Assembly.GetEntryAssembly() ?? typeof(BridgeBinary).Assembly;

            using Stream stream = assembly.GetManifestResourceStream(ResourceName);
            if (stream is null)
            {
                return null;
            }

            using MemoryStream copy = new();
            stream.CopyTo(copy);
            return copy.Length == 0 ? null : copy.ToArray();
        }

        /// <summary>
        /// Returns the path of the extracted helper, writing it when it is missing or differs from the
        /// embedded bytes. Returns null and sets <paramref name="error"/> when no trusted copy can be made.
        /// </summary>
        public static string EnsureExtracted(string directory, byte[] embedded, out string error)
        {
            error = null;

            if (embedded is null || embedded.Length == 0)
            {
                error = "no helper is embedded in the app";
                return null;
            }

            try
            {
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, FileName);

                if (!Matches(path, embedded))
                {
                    File.WriteAllBytes(path, embedded);
                }

                if (!IsTrustedCopy(path, embedded))
                {
                    error = "the extracted helper does not match the embedded copy";
                    return null;
                }

                return path;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        /// <summary>
        /// True when the file on disk is byte for byte the helper shipped in the app. A file that was
        /// replaced or edited after extraction fails this check and is not started.
        /// </summary>
        public static bool IsTrustedCopy(string path, byte[] embedded)
        {
            // A build without an embedded helper (no Go at build time) has nothing to compare against.
            return embedded is null || Matches(path, embedded);
        }

        private static bool Matches(string path, byte[] embedded)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return false;
                }

                FileInfo file = new(path);
                if (file.Length != embedded.Length)
                {
                    return false;
                }

                return File.ReadAllBytes(path).AsSpan().SequenceEqual(embedded);
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
