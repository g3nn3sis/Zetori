// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal sealed class RefereeDictation : ObjectComponent
    {
        internal static Dictation Line { get; } = new Dictation(() => AutoRefController.Enabled);

        internal static void Say()
        {
            RefereeVoice.Call(Line.Draft.Trim());
            Line.ClearProblem();
        }

        internal void Update() => Line.Tick();

        protected override void OnDestroy()
        {
            Line.Abandon();
            base.OnDestroy();
        }
    }
}
