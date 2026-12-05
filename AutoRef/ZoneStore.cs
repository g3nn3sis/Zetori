// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Rules;
using Zetori.Base.Config;
using Zetori.Player;

namespace Zetori.AutoRef
{
    internal static class ZoneStore
    {
        private static Dictionary<string, MapZones> maps = new Dictionary<string, MapZones>(StringComparer.Ordinal);
        private static string? loadedText;

        internal static string? CurrentMap
        {
            get
            {
                ZoneManagement? zones = ZoneManagement.instance;
                if (zones == null || zones.activeZones == null || zones.activeZones.Count == 0) return null;
                return zones.activeZones[0].ToString();
            }
        }

        internal static MapZones Current => CurrentStored ?? new MapZones();

        private static Dictionary<string, MapZones> Maps
        {
            get
            {
                string text = CasterConfig.AutoRefZones.Value;
                if (!string.Equals(text, loadedText, StringComparison.Ordinal))
                {
                    maps = ZoneFormat.Read(text);
                    loadedText = text;
                }
                return maps;
            }
        }

        private static MapZones? CurrentStored
        {
            get
            {
                string? map = CurrentMap;
                return map != null && Maps.TryGetValue(map, out MapZones zones) ? zones : null;
            }
        }

        internal static void SetTaggerHere() => SetHere(CasterConfig.AutoRefTaggerRadius.Value, (zones, shape) => zones.Tagger = shape);

        internal static void SetRunnerHere() => SetHere(CasterConfig.AutoRefRunnerRadius.Value, (zones, shape) => zones.Runner = shape);

        internal static void ResizeTagger(float radius)
        {
            MapZones? zones = CurrentStored;
            if (zones?.Tagger is not ZoneShape shape) return;
            zones.Tagger = shape.WithRadius(radius);
            Save();
        }

        internal static void ResizeRunner(float radius)
        {
            MapZones? zones = CurrentStored;
            if (zones?.Runner is not ZoneShape shape) return;
            zones.Runner = shape.WithRadius(radius);
            Save();
        }

        private static void SetHere(float radius, Action<MapZones, ZoneShape> assign)
        {
            string? map = CurrentMap;
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            if (map == null || rig == null) return;
            Vector3 position = rig.transform.position;
            assign(StoredZones(map), new ZoneShape(position.x, position.y, position.z, radius));
            Save();
        }

        private static MapZones StoredZones(string map)
        {
            Dictionary<string, MapZones> stored = Maps;
            if (stored.TryGetValue(map, out MapZones zones)) return zones;
            zones = new MapZones();
            stored[map] = zones;
            return zones;
        }

        private static void Save()
        {
            string text = ZoneFormat.Write(maps);
            loadedText = text;
            CasterConfig.AutoRefZones.Value = text;
        }
    }
}
