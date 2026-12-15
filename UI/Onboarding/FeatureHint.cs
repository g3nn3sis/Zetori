// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class FeatureHint<T> where T : struct
    {
        public static string Key(string id) => "Hint:" + id;

        public string Id { get; }
        public string SeenLine { get; }
        public Func<string> Text { get; }
        public T? Target { get; }
        public Func<bool> Ready { get; }
        public Func<bool> Retired { get; }
        public float HoldSeconds { get; }
        public bool Immediate { get; }

        public FeatureHint(string id, Func<string> text, T? target, Func<bool> ready, Func<bool> retired, float holdSeconds, bool immediate = false)
        {
            Id = id;
            SeenLine = Key(id);
            Text = text;
            Target = target;
            Ready = ready;
            Retired = retired;
            HoldSeconds = holdSeconds;
            Immediate = immediate;
        }
    }
}
