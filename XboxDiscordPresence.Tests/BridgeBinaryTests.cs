using System;
using System.IO;
using System.Text;
using Xbox_Discord_Presence.Helpers;
using Xunit;

namespace XboxDiscordPresence.Tests
{
    /// <summary>
    /// The single-file release carries xbl-bridge.exe inside the app and unpacks it on first use. These
    /// tests pin the part that can quietly go wrong: writing it once, leaving a good copy alone,
    /// replacing a stale one, and never trusting a file that no longer matches the embedded bytes.
    /// </summary>
    public class BridgeBinaryTests : IDisposable
    {
        private readonly string directory = Path.Combine(
            Path.GetTempPath(),
            "xrp-bridge-tests-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
            catch (IOException)
            {
                // A leftover temp directory is not worth failing a test over.
            }
        }

        [Fact]
        public void ExtractsWhenMissing()
        {
            byte[] embedded = Binary("one");

            string path = BridgeBinary.EnsureExtracted(directory, embedded, out string error);

            Assert.Null(error);
            Assert.NotNull(path);
            Assert.Equal(BridgeBinary.FileName, Path.GetFileName(path));
            Assert.Equal(embedded, File.ReadAllBytes(path));
            Assert.True(BridgeBinary.IsTrustedCopy(path, embedded));
        }

        [Fact]
        public void ReusesTheCopyWhenTheBytesMatch()
        {
            byte[] embedded = Binary("one");
            string path = BridgeBinary.EnsureExtracted(directory, embedded, out _);

            DateTime earlier = DateTime.UtcNow.AddMinutes(-5);
            File.SetLastWriteTimeUtc(path, earlier);

            string again = BridgeBinary.EnsureExtracted(directory, embedded, out string error);

            Assert.Null(error);
            Assert.Equal(path, again);
            // Same timestamp: the good copy was not rewritten.
            Assert.Equal(earlier, File.GetLastWriteTimeUtc(path));
        }

        [Fact]
        public void ReplacesWhenTheEmbeddedBytesDiffer()
        {
            BridgeBinary.EnsureExtracted(directory, Binary("old"), out _);

            byte[] updated = Binary("new");
            string path = BridgeBinary.EnsureExtracted(directory, updated, out string error);

            Assert.Null(error);
            Assert.Equal(updated, File.ReadAllBytes(path));
            Assert.True(BridgeBinary.IsTrustedCopy(path, updated));
        }

        [Fact]
        public void TamperedCopyIsRefusedAndReplaced()
        {
            byte[] embedded = Binary("one");
            string path = BridgeBinary.EnsureExtracted(directory, embedded, out _);

            File.WriteAllBytes(path, Binary("tampered"));

            // The file on disk is no longer what ships in the app, so it must not be trusted or started.
            Assert.False(BridgeBinary.IsTrustedCopy(path, embedded));

            string repaired = BridgeBinary.EnsureExtracted(directory, embedded, out string error);

            Assert.Null(error);
            Assert.Equal(path, repaired);
            Assert.Equal(embedded, File.ReadAllBytes(path));
            Assert.True(BridgeBinary.IsTrustedCopy(path, embedded));
        }

        [Fact]
        public void ATruncatedCopyIsNotTrusted()
        {
            byte[] embedded = Binary("one");
            string path = BridgeBinary.EnsureExtracted(directory, embedded, out _);

            File.WriteAllBytes(path, new byte[] { (byte)'M', (byte)'Z' });

            Assert.False(BridgeBinary.IsTrustedCopy(path, embedded));
        }

        private static byte[] Binary(string marker)
        {
            // Starts like a real executable; the size makes a length check meaningful.
            return Encoding.UTF8.GetBytes("MZ" + marker + new string('x', 4096));
        }
    }
}
