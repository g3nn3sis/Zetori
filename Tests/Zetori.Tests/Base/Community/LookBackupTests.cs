// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Community;

namespace Zetori.Tests.Base.Community
{
    public sealed class LookBackupTests : IDisposable
    {
        private const string Original = "ZetoriLook1:FA1234:0000";
        private const string Replacement = "ZetoriLook1:123456:1111";
        private readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        [Fact]
        public void ReplacementRequiresConfirmation()
        {
            Assert.True(LookBackup.Write(path, Original, false));
            Assert.False(LookBackup.Write(path, Replacement, false));
            Assert.Equal(Original, LookBackup.Read(path).Encode());
            Assert.True(LookBackup.Write(path, Replacement, true));
            Assert.Equal(Replacement, LookBackup.Read(path).Encode());
        }

        [Fact]
        public void RejectsCorruptBackupAndOversizedInput()
        {
            File.WriteAllText(path, "invalid");
            Assert.Throws<InvalidDataException>(() => LookBackup.Read(path));
            File.WriteAllText(path, Original.PadRight(256));
            Assert.Throws<InvalidDataException>(() => LookBackup.Read(path));
        }

        [Fact]
        public void InvalidSavePreservesPreviousLook()
        {
            Assert.True(LookBackup.Write(path, Original, false));
            Assert.Throws<InvalidDataException>(() => LookBackup.Write(path, "invalid", true));
            Assert.Equal(Original, LookBackup.Read(path).Encode());
        }

        public void Dispose() => File.Delete(path);
    }
}
