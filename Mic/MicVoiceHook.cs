// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice.Unity;
using UnityEngine;

namespace Zetori.Mic
{
    internal sealed class MicVoiceHook : MonoBehaviour
    {
        internal void PhotonVoiceCreated(PhotonVoiceCreatedParams created)
        {
            if (TryGetComponent(out Recorder recorder)) MicOutput.Attach(recorder, created.Voice);
        }
    }
}
