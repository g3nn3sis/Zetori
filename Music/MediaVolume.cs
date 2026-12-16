// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using System.Runtime.InteropServices;
using Zetori.Base;
using Zetori.Shared.Audio;

namespace Zetori.Music
{
    internal static class MediaVolume
    {
        internal static int Read(MediaState state, int delta)
        {
            if (state.App.Length == 0) return -1;
            try
            {
                IAudioSessionManager2 manager = AudioEndpoint.ActivateOutput<IAudioSessionManager2>();
                try
                {
                    manager.GetSessionEnumerator(out IAudioSessionEnumerator sessions);
                    try { return FindSession(sessions, state, delta); }
                    finally { Marshal.ReleaseComObject(sessions); }
                }
                finally { Marshal.ReleaseComObject(manager); }
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("media-volume", e, "Accessing Windows app volume failed");
                return -1;
            }
        }

        private static int FindSession(IAudioSessionEnumerator sessions, MediaState state, int delta)
        {
            int result = -1;
            sessions.GetCount(out int count);
            for (int i = 0; i < count; i++)
            {
                sessions.GetSession(i, out object control);
                try
                {
                    var session = (IAudioSessionControl2)control;
                    session.GetState(out int status);
                    if (status == 2) continue;
                    session.GetProcessId(out int id);
                    if (id <= 0 || ProcessName(id) is not string name) continue;
                    if (!state.Outputs.Contains(name)) state.Outputs.Add(name);
                    if (!state.Matches(name)) continue;
                    var volume = (ISimpleAudioVolume)control;
                    volume.GetMasterVolume(out float level);
                    if (delta != 0)
                    {
                        level = Math.Min(1f, Math.Max(0f, level + delta / 100f));
                        volume.SetMasterVolume(level, IntPtr.Zero);
                    }
                    if (result < 0 || status == 1) result = (int)Math.Round(level * 100f);
                }
                finally { Marshal.ReleaseComObject(control); }
            }
            state.Outputs.Sort(1, state.Outputs.Count - 1, StringComparer.OrdinalIgnoreCase);
            return result;
        }

        private static string? ProcessName(int id)
        {
            try
            {
                using Process process = Process.GetProcessById(id);
                return process.ProcessName;
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            void GetAudioSessionControl(IntPtr session, int flags, out IntPtr control);
            void GetSimpleAudioVolume(IntPtr session, int flags, out IntPtr volume);
            void GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            void GetCount(out int count);
            void GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object control);
        }

        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            void GetState(out int state);
            void GetDisplayName(out IntPtr value);
            void SetDisplayName(IntPtr value, IntPtr context);
            void GetIconPath(out IntPtr value);
            void SetIconPath(IntPtr value, IntPtr context);
            void GetGroupingParam(out Guid value);
            void SetGroupingParam(ref Guid value, IntPtr context);
            void RegisterAudioSessionNotification(IntPtr client);
            void UnregisterAudioSessionNotification(IntPtr client);
            void GetSessionIdentifier(out IntPtr value);
            void GetSessionInstanceIdentifier(out IntPtr value);
            void GetProcessId(out int id);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            void SetMasterVolume(float level, IntPtr context);
            void GetMasterVolume(out float level);
        }
    }
}
