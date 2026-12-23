// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Unity.Cinemachine;
using UnityEngine;

namespace Zetori.GameCamera
{
    internal sealed class CameraWrapper
    {
        private const string ShoulderCameraName = "Shoulder Camera";
        private const string ShoulderCameraPath = "Player Objects/Third Person Camera/" + ShoulderCameraName;

        internal GameObject Object { get; }
        internal Camera Camera { get; }
        internal AudioListener Listener { get; }
        internal Transform Transform => Object.transform;
        internal bool IsAlive => Object != null && Camera != null;

        private readonly CinemachineBrain? brain;
        private readonly float originalFieldOfView;
        private readonly float originalNearClipPlane;
        private readonly bool originalListening;

        private CameraWrapper(GameObject obj, Camera camera, AudioListener listener, CinemachineBrain? brain, bool listening)
        {
            Object = obj;
            Camera = camera;
            Listener = listener;
            this.brain = brain;
            originalFieldOfView = camera.fieldOfView;
            originalNearClipPlane = camera.nearClipPlane;
            originalListening = listening;
            if (brain != null) brain.enabled = false;
        }

        internal static CameraWrapper? TryCreate()
        {
            GameObject? obj = GameObject.Find(ShoulderCameraPath);
            Camera? camera = obj != null ? obj.GetComponent<Camera>() : null;
            if (obj == null || camera == null) return null;
            AudioListener? listener = obj.GetComponent<AudioListener>();
            bool listening = listener != null && listener.enabled;
            if (listener == null) listener = obj.AddComponent<AudioListener>();
            return new CameraWrapper(obj, camera, listener, obj.GetComponent<CinemachineBrain>(), listening);
        }

        internal static bool IsShoulderCamera(Camera camera) => camera.name == ShoulderCameraName;

        internal void HandBack()
        {
            if (Camera != null)
            {
                Camera.fieldOfView = originalFieldOfView;
                Camera.nearClipPlane = originalNearClipPlane;
            }
            if (Listener != null) Listener.enabled = originalListening;
            if (brain != null) brain.enabled = true;
        }

        internal void Apply(float fieldOfView, float nearClipPlane, bool listenerEnabled)
        {
            Camera.fieldOfView = fieldOfView;
            Camera.nearClipPlane = nearClipPlane;
            if (Listener != null && Listener.enabled != listenerEnabled) Listener.enabled = listenerEnabled;
        }

        internal void SetPose(Vector3 position, Quaternion rotation) => Transform.SetPositionAndRotation(position, rotation);
    }
}
