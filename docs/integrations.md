# Read Zetori state from a BepInEx plugin

Reference the installed Zetori DLL containing `Zetori.Integrations.ClientSnapshotV1` in a net48 project. Set Copy Local to false. Add `[BepInDependency("com.gennesis.zetori")]` to the plugin class and require a Zetori build with this API. The GUID alone does not check API availability.

Call `TryRead` from the Unity main thread during gameplay. Zetori finishes asset loading and creates its components after plugin startup. A false result means no snapshot is available. Retry on a later frame. Avoid reading during teardown.

To react when a replay recording starts or stops, import `Zetori.Integrations` and add these members to your plugin.

```csharp
private bool wasRecording;

private void Update()
{
    if (!ClientSnapshotV1.TryRead(out var state) || wasRecording == state.Recording) return;
    wasRecording = state.Recording;
    Logger.LogInfo(wasRecording ? "Recording started" : "Recording stopped");
}
```

A successful read copies values without exposing player names, IDs, room codes or file paths. The snapshot has no commands or callbacks.

- V1 retains the session and lifetime properties for compatibility after My Profile's removal. `ProfileAvailable` always returns false and the others always return 0.
- `FrameTimeMs` averages the latest completed second. `OnePercentLowFps` and `FrameSpikes` cover up to ten recent samples of about one second each. A spike takes at least twice the median frame time. Timing values are null during warmup.
- V1 retains four properties for compatibility after Training's removal. `TrainingActive` and `RouteRunning` always return false. `RouteElapsedSeconds` and `RouteBestSeconds` always return null.
- A null `ReplayCursorSeconds` means no replay is open. A non-null cursor with `ReplayPlaying` false means playback is paused.
