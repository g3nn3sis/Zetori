// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Replay;
using Zetori.Sky;

namespace Zetori.World
{
    internal static class TimeManager
    {
        private const double SecondsPerHour = 3600.0;
        private const double SecondsPerMinute = 60.0;
        private const double ClockStepSeconds = 15 * SecondsPerMinute;
        private const int MorningIndex = 1;
        private const int DayIndex = 3;
        private const int EveningIndex = 7;
        private const int NightIndex = 0;

        private static readonly AccessTools.FieldRef<BetterDayNightManager, double>? CurrentTime = FieldAccessor("currentTime");
        private static readonly AccessTools.FieldRef<BetterDayNightManager, double>? BaseSeconds = FieldAccessor("baseSeconds");
        private static readonly AccessTools.FieldRef<BetterDayNightManager, long>? DayNumber = DayNumberAccessor();
        private static readonly Action<BetterDayNightManager, int, int>? ChangeMaps = ChangeMapsAccessor();

        private static bool holding;
        private static double heldClock;
        private static bool heldRain;

        internal static void SetDay() => SetSlot(DayIndex);
        internal static void SetNight() => SetSlot(NightIndex);
        internal static void SetMorning() => SetSlot(MorningIndex);
        internal static void SetEvening() => SetSlot(EveningIndex);
        internal static void Show(SkyMoment moment) => SetSlot(SlotOf(moment));

        internal static void ShowSlot(float slot)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null) return;
            double[] range = manager.timeOfDayRange;
            int index = Math.Max(0, Math.Min(range.Length - 1, (int)slot));
            SetClock(SlotStart(manager, index) + (slot - index) * range[index] * SecondsPerHour);
        }

        internal static void StartRain() => SetRain(true);
        internal static void StopRain() => SetRain(false);
        internal static void StepForward() => StepClock(1);
        internal static void StepBack() => StepClock(-1);

        internal sealed class Snapshot
        {
            internal int TimeIndex;
            internal TimeSettings Setting;
            internal bool WeatherOverridden;
            internal BetterDayNightManager.WeatherType OverriddenWeather;
        }

        internal static bool TryReadEnvironment(out int timeIndex, out bool raining)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            timeIndex = 0;
            raining = false;
            if (manager == null) return false;
            timeIndex = manager.currentTimeIndex;
            raining = IsRaining(manager);
            return true;
        }

        internal static bool TryReadClock(out double clock, out bool raining)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            clock = 0;
            raining = false;
            if (manager == null || CurrentTime == null) return false;
            clock = holding ? heldClock : CurrentTime(manager);
            raining = holding ? heldRain : IsRaining(manager);
            return true;
        }

        internal static bool TryReadDay(out float slot, out int slotCount, out long day)
        {
            slot = 0f;
            slotCount = 0;
            day = 0;
            if (!TryReadClock(out double clock, out _)) return false;
            BetterDayNightManager manager = BetterDayNightManager.instance;
            double[] range = manager.timeOfDayRange;
            if (range.Length == 0) return false;
            int index = SlotAt(manager, clock);
            double length = Math.Max(1.0, range[index] * SecondsPerHour);
            slotCount = range.Length;
            slot = index + (float)Math.Min(0.9999, Math.Max(0.0, (clock - SlotStart(manager, index)) / length));
            day = DayNumber != null ? DayNumber(manager) : 0;
            return true;
        }

        internal static int SlotOf(SkyMoment moment) => moment switch
        {
            SkyMoment.Morning => MorningIndex,
            SkyMoment.Day => DayIndex,
            SkyMoment.Evening => EveningIndex,
            _ => NightIndex
        };

        internal static bool TryReadLight(float slot, out string from, out string to, out float blend)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            from = to = string.Empty;
            blend = 0f;
            if (manager == null || manager.dayNightLightmapNames is not { Length: > 0 } names) return false;
            int index = Math.Max(0, Math.Min(names.Length - 1, (int)slot));
            from = names[index];
            to = names[(index + 1) % names.Length];
            blend = Math.Max(0f, Math.Min(1f, slot - index));
            return true;
        }

        internal static string Describe()
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null || CurrentTime == null) return "Time: not loaded";
            double clock = holding ? heldClock : CurrentTime(manager);
            int index = SlotAt(manager, clock);
            int minutes = (int)((clock - SlotStart(manager, index)) / SecondsPerMinute);
            string name = index < manager.dayNightLightmapNames.Length ? manager.dayNightLightmapNames[index] : index.ToString();
            string weather = (holding ? heldRain : IsRaining(manager)) ? "Raining" : "Clear";
            return $"Time: {name} +{minutes}m, {weather}";
        }

        internal static void ApplyClock(double clock, bool raining)
        {
            SetClock(clock);
            SetRain(raining);
        }

        internal static Snapshot? Capture()
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null) return null;
            return new Snapshot
            {
                TimeIndex = manager.currentTimeIndex,
                Setting = manager.currentSetting,
                WeatherOverridden = manager.overrideWeather,
                OverriddenWeather = manager.overrideWeatherType,
            };
        }

        internal static void Apply(int timeIndex, bool raining)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null) return;
            SetTime(timeIndex);
            manager.SetFixedWeather(WeatherFor(raining), true);
        }

        internal static void Restore(Snapshot snapshot)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null) return;
            if (snapshot.Setting == TimeSettings.Normal) manager.ClearTimeOfDay(true);
            else SetTime(snapshot.TimeIndex);
            if (snapshot.WeatherOverridden) manager.SetFixedWeather(snapshot.OverriddenWeather, true);
            else manager.ClearFixedWeather(true);
        }

        internal static void Maintain()
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null || CurrentTime == null) return;
            if (ReplaySession.IsReplaying) return;
            if (CasterConfig.StickTime.Value) Hold(manager);
            else if (holding) Release(manager);
        }

        internal static void LetGo()
        {
            if (!holding) return;
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager != null) Release(manager);
            else holding = false;
        }

        private static void Hold(BetterDayNightManager manager)
        {
            if (!holding)
            {
                heldClock = CurrentTime!(manager);
                heldRain = IsRaining(manager);
                holding = true;
            }
            if (manager.currentSetting != TimeSettings.Static || CurrentTime!(manager) != heldClock)
            {
                CurrentTime!(manager) = heldClock;
                manager.currentSetting = TimeSettings.Static;
                manager.UpdateTimeOfDay(true);
            }
            BetterDayNightManager.WeatherType weather = WeatherFor(heldRain);
            if (!manager.overrideWeather || manager.overrideWeatherType != weather) manager.SetFixedWeather(weather, true);
        }

        private static void Release(BetterDayNightManager manager)
        {
            holding = false;
            AlignNormalClock(manager, heldClock);
            manager.ClearTimeOfDay(true);
            manager.ClearFixedWeather(true);
            SetCurrentCycleWeather(manager, heldRain);
        }

        private static void StepClock(int direction)
        {
            if (!TryReadClock(out double clock, out _)) return;
            SetClock(clock + direction * ClockStepSeconds);
        }

        private static void SetSlot(int index)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null)
            {
                Log.Warning("The day/night manager is not loaded yet.");
                return;
            }
            if (CurrentTime == null)
            {
                SetTime(index);
                return;
            }
            SetClock(SlotStart(manager, index));
        }

        private static void SetClock(double clock)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null || CurrentTime == null)
            {
                Log.Warning("The day/night manager is not loaded yet.");
                return;
            }
            double wrapped = Wrap(clock, DayLength(manager));
            if (holding) heldClock = wrapped;
            if (holding || manager.currentSetting == TimeSettings.Static) CurrentTime(manager) = wrapped;
            else if (BaseSeconds == null)
            {
                SetTime(SlotAt(manager, wrapped));
                return;
            }
            else AlignNormalClock(manager, wrapped);
            manager.UpdateTimeOfDay(true);
        }

        private static void SetRain(bool raining)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null || manager.weatherCycle == null)
            {
                Log.Warning("The day/night manager is not loaded yet.");
                return;
            }
            if (holding) heldRain = raining;
            if (holding || manager.currentSetting == TimeSettings.Static || manager.overrideWeather)
            {
                manager.SetFixedWeather(WeatherFor(raining), true);
                return;
            }
            SetCurrentCycleWeather(manager, raining);
        }

        private static void SetCurrentCycleWeather(BetterDayNightManager manager, bool raining)
        {
            BetterDayNightManager.WeatherType[]? cycle = manager.weatherCycle;
            int index = manager.currentWeatherIndex;
            if (cycle == null || index < 0 || index >= cycle.Length) return;
            cycle[index] = WeatherFor(raining);
            RefreshSky(manager);
        }

        private static void RefreshSky(BetterDayNightManager manager)
        {
            if (ChangeMaps == null) return;
            int slots = manager.timeOfDayRange.Length;
            try { ChangeMaps(manager, manager.currentTimeIndex, (manager.currentTimeIndex + 1) % slots); }
            catch (Exception e) { Log.ExceptionOnce("time-refresh-sky", e, "Refreshing the sky failed"); }
        }

        private static void AlignNormalClock(BetterDayNightManager manager, double clock)
        {
            if (BaseSeconds == null) return;
            double dayLength = DayLength(manager);
            double running = UnityEngine.Time.realtimeSinceStartup * manager.timeMultiplier;
            BaseSeconds(manager) = Wrap(clock - running, dayLength);
        }

        private static bool IsRaining(BetterDayNightManager manager)
        {
            try { return manager.CurrentWeather() == BetterDayNightManager.WeatherType.Raining; }
            catch (Exception e)
            {
                Log.ExceptionOnce("time-read-weather", e, "Reading the weather failed");
                return false;
            }
        }

        private static BetterDayNightManager.WeatherType WeatherFor(bool raining) =>
            raining ? BetterDayNightManager.WeatherType.Raining : BetterDayNightManager.WeatherType.None;

        private static double DayLength(BetterDayNightManager manager) => manager.timeOfDayRange.Sum() * SecondsPerHour;

        private static double SlotStart(BetterDayNightManager manager, int index)
        {
            double[] range = manager.timeOfDayRange;
            double start = 0;
            for (int i = 0; i < index && i < range.Length; i++) start += range[i] * SecondsPerHour;
            return start;
        }

        private static int SlotAt(BetterDayNightManager manager, double clock)
        {
            double[] range = manager.timeOfDayRange;
            double end = 0;
            for (int i = 0; i < range.Length; i++)
            {
                end += range[i] * SecondsPerHour;
                if (end > clock) return i;
            }
            return Math.Max(0, range.Length - 1);
        }

        private static double Wrap(double value, double length) => length <= 0 ? 0 : (value % length + length) % length;

        private static void SetTime(int index)
        {
            BetterDayNightManager? manager = BetterDayNightManager.instance;
            if (manager == null)
            {
                Log.Warning("The day/night manager is not loaded yet.");
                return;
            }
            if (manager.currentTimeIndex != index) manager.SetTimeOfDay(index);
        }

        private static AccessTools.FieldRef<BetterDayNightManager, double>? FieldAccessor(string name)
        {
            if (AccessTools.Field(typeof(BetterDayNightManager), name) == null)
            {
                Log.Warning($"The day/night clock cannot be read in this game version; fine time steps are off ({name}).");
                return null;
            }
            return AccessTools.FieldRefAccess<BetterDayNightManager, double>(name);
        }

        private static AccessTools.FieldRef<BetterDayNightManager, long>? DayNumberAccessor()
        {
            const string name = "gameEpochDay";
            if (AccessTools.Field(typeof(BetterDayNightManager), name) != null) return AccessTools.FieldRefAccess<BetterDayNightManager, long>(name);
            Log.Warning($"The number of the day cannot be read in this game version; every night has the same stars ({name}).");
            return null;
        }

        private static Action<BetterDayNightManager, int, int>? ChangeMapsAccessor()
        {
            System.Reflection.MethodInfo? method = AccessTools.Method(typeof(BetterDayNightManager), "ChangeMaps", new[] { typeof(int), typeof(int) });
            if (method == null)
            {
                Log.Warning("The sky cannot be refreshed in this game version; rain shows from the next hour.");
                return null;
            }
            return AccessTools.MethodDelegate<Action<BetterDayNightManager, int, int>>(method);
        }
    }
}
