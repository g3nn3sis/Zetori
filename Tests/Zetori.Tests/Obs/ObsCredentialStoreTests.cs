// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsCredentialStoreTests : IDisposable
    {
        private const string Password = "correct horse battery staple \u2713";

        private readonly string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        private readonly string path;
        private readonly ObsCredentialStore store;

        public ObsCredentialStoreTests()
        {
            path = Path.Combine(folder, "Obs", "credential.bin");
            store = new ObsCredentialStore(path);
        }

        public void Dispose()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Fact]
        public void RestoresTheSavedPasswordWithoutStoringItInTheClear()
        {
            store.Save("first");
            store.Save(Password);

            Assert.True(store.TryLoad(out string loaded));
            Assert.Equal(Password, loaded);
            byte[] stored = File.ReadAllBytes(path);
            Assert.False(Contains(stored, Encoding.UTF8.GetBytes("correct horse")));
            Assert.False(Contains(stored, Encoding.Unicode.GetBytes("correct horse")));
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(path)!));
        }

        [Fact]
        public void RejectsADamagedFile()
        {
            store.Save(Password);
            byte[] stored = File.ReadAllBytes(path);
            stored[stored.Length - 1] ^= 0xFF;
            File.WriteAllBytes(path, stored);
            Assert.False(store.TryLoad(out string tampered));
            Assert.Empty(tampered);

            File.WriteAllBytes(path, stored.Take(stored.Length / 2).ToArray());
            Assert.False(store.TryLoad(out _));

            File.WriteAllBytes(path, Array.Empty<byte>());
            Assert.False(store.TryLoad(out _));
        }

        [Fact]
        public void RejectsAFileItDidNotWrite()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, Password);
            Assert.False(store.TryLoad(out _));

            File.WriteAllBytes(path, ObsDataProtection.Protect(Encoding.UTF8.GetBytes(Password), new byte[] { 1, 2, 3 }));
            Assert.False(store.TryLoad(out _));
        }

        [Fact]
        public void ClearRemovesThePassword()
        {
            store.Clear();
            Assert.False(store.TryLoad(out _));
            store.Save(Password);

            store.Clear();

            Assert.False(File.Exists(path));
            Assert.False(store.TryLoad(out _));
        }

        [Fact]
        public void SavingAnEmptyPasswordClearsIt()
        {
            store.Save(Password);

            store.Save(string.Empty);

            Assert.False(File.Exists(path));
        }

        [Fact]
        public void FailedSavesDoNotNameThePassword()
        {
            Directory.CreateDirectory(path);

            Exception error = Assert.ThrowsAny<Exception>(() => store.Save(Password));

            Assert.DoesNotContain("correct horse", error.ToString());
        }

        private static bool Contains(byte[] content, byte[] value) =>
            Enumerable.Range(0, Math.Max(0, content.Length - value.Length + 1))
                .Any(start => content.Skip(start).Take(value.Length).SequenceEqual(value));
    }
}
