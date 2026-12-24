// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Security.Cryptography;
using System.Text;

namespace Zetori.Obs
{
    internal static class ObsAuthentication
    {
        internal static string Create(string password, string salt, string challenge) =>
            Digest(Digest(password + salt) + challenge);

        private static string Digest(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            try
            {
                using var hash = SHA256.Create();
                return Convert.ToBase64String(hash.ComputeHash(bytes));
            }
            finally { Array.Clear(bytes, 0, bytes.Length); }
        }
    }
}
