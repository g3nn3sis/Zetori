// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed class KeyCapture
    {
        private KeyCode previous;
        private string display = "None";

        public bool Listening { get; private set; }

        public void Cancel() => Listening = false;

        public KeyCode Draw(string label, KeyCode value)
        {
            Event current = Event.current;
            if (Listening && current.type == EventType.KeyDown && current.keyCode != KeyCode.None)
            {
                if (current.keyCode != KeyCode.Escape)
                    value = current.keyCode == KeyCode.Backspace ? KeyCode.None : current.keyCode;
                current.Use();
                Cancel();
            }
            if (previous != value)
            {
                display = value.ToString();
                previous = value;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(label);
            if (GUILayout.Button(Listening ? "Press a key or Esc" : display))
            {
                GUI.FocusControl(null);
                Listening = !Listening;
            }
            GUILayout.EndHorizontal();
            return value;
        }
    }
}
