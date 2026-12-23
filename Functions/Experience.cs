// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.Functions
{
    internal sealed class Experience
    {
        private readonly bool[] loads = new bool[(int)FunctionId.Count];

        internal Experience(string name, IconGlyph icon, string description, params FunctionId[] functions)
        {
            Name = name;
            Icon = icon;
            Description = description;
            foreach (FunctionId function in functions) loads[(int)function] = true;
        }

        internal string Name { get; }

        internal IconGlyph Icon { get; }

        internal string Description { get; }

        internal bool Loads(FunctionId function) => loads[(int)function];

        internal bool Matches(Func<FunctionId, bool> loaded)
        {
            for (int i = 0; i < loads.Length; i++)
                if (loads[i] != loaded((FunctionId)i)) return false;
            return true;
        }
    }
}
