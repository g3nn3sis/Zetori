// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Zetori.Base.Config.Keys
{
    internal sealed class KeyBindingManager
    {
        private readonly HashSet<object> typists = new HashSet<object>();
        private readonly ListeningBind listening = new ListeningBind();
        private Action<Key>? assign;
        private int capturedFrame = -1;

        private bool Rebinding => listening.Active || Time.frameCount <= capturedFrame;

        public bool Capturing => Rebinding || typists.Count > 0;

        public bool CanNavigate(object panel) => !Rebinding && (typists.Count == 0 || typists.Count == 1 && typists.Contains(panel));

        public void BeginTyping(object typist) => typists.Add(typist);

        public void EndTyping(object typist) => typists.Remove(typist);

        public bool KeepListening(string id) => listening.Keep(id, Time.frameCount);

        public void ToggleListening(string id, Action<Key> onKey)
        {
            if (listening.Is(id))
            {
                StopListening();
                return;
            }
            listening.Start(id, Time.frameCount);
            assign = onKey;
        }

        public bool Pressed(Key key) =>
            !Capturing && key != Key.None && Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;

        public void Tick()
        {
            if (listening.Abandoned(Time.frameCount)) StopListening();
            if (assign == null) return;
            Keyboard? keyboard = Keyboard.current;
            if (keyboard == null) return;
            foreach (KeyControl control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame) continue;
                Action<Key> callback = assign;
                StopListening();
                capturedFrame = Time.frameCount;
                callback(control.keyCode);
                return;
            }
        }

        public void StopListening()
        {
            listening.Stop();
            assign = null;
        }
    }
}
