$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
Add-Type -AssemblyName System.Drawing
$null = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager, Windows.Media.Control, ContentType=WindowsRuntime]
$null = [Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties, Windows.Media.Control, ContentType=WindowsRuntime]
$null = [Windows.Storage.Streams.IRandomAccessStreamWithContentType, Windows.Storage.Streams, ContentType=WindowsRuntime]
$inputStreamType = [Windows.Storage.Streams.IInputStream, Windows.Storage.Streams, ContentType=WindowsRuntime]
$openStream = [System.IO.WindowsRuntimeStreamExtensions].GetMethod('AsStreamForRead', [type[]]@($inputStreamType))
$asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
} | Select-Object -First 1

function Get-MediaResult($operation, [Type]$resultType) {
    $task = $asTask.MakeGenericMethod($resultType).Invoke($null, @($operation))
    if (!$task.Wait(3000)) { throw 'Windows media request timed out.' }
    return $task.Result
}

function Get-CoverImage($reference) {
    if (!$reference) { return $null }
    $stream = $source = $image = $small = $buffer = $null
    try {
        $stream = Get-MediaResult $reference.OpenReadAsync() ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
        $source = $openStream.Invoke($null, @($stream))
        if ($source.CanSeek -and $source.Length -gt 4194304) { return $null }
        $image = [System.Drawing.Image]::FromStream($source)
        $small = [System.Drawing.Bitmap]::new($image, 160, 160)
        $buffer = [System.IO.MemoryStream]::new()
        $small.Save($buffer, [System.Drawing.Imaging.ImageFormat]::Png)
        return [Convert]::ToBase64String($buffer.ToArray())
    }
    catch { return $null }
    finally {
        foreach ($item in @($buffer, $small, $image, $source)) {
            if ($item) { $item.Dispose() }
        }
        if ($stream -and !$source) { [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($stream) }
    }
}

$manager = Get-MediaResult ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])
$previousTrack = $previousApp = ''
while ($null -ne ($command = [Console]::ReadLine())) {
    $state = @{ Active = $false }
    try {
        $session = $manager.GetCurrentSession()
        if ($session) {
            $app = $session.SourceAppUserModelId
            $accepted = $true
            if ($command -ne 'Read') {
                $accepted = $app -eq $previousApp
                if ($accepted) {
                    $operation = switch ($command) {
                        'Previous' { $session.TrySkipPreviousAsync() }
                        'Next' { $session.TrySkipNextAsync() }
                        'Play' { $session.TryPlayAsync() }
                        'Pause' { $session.TryPauseAsync() }
                        'Toggle' { $session.TryTogglePlayPauseAsync() }
                        default { throw 'Unknown control.' }
                    }
                    $accepted = Get-MediaResult $operation ([bool])
                }
            }
            $previousApp = $app
            $media = Get-MediaResult $session.TryGetMediaPropertiesAsync() ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
            $playback = $session.GetPlaybackInfo()
            $timeline = $session.GetTimelineProperties()
            $controls = $playback.Controls
            $playing = $playback.PlaybackStatus.ToString() -eq 'Playing'
            $elapsed = ($timeline.Position - $timeline.StartTime).TotalSeconds
            if ($playing -and $timeline.LastUpdatedTime.Year -gt 2000) {
                $rate = if ($null -eq $playback.PlaybackRate) { 1.0 } else { [double]$playback.PlaybackRate }
                $elapsed += $rate * [Math]::Max(0.0, ([DateTimeOffset]::UtcNow - $timeline.LastUpdatedTime).TotalSeconds)
            }
            $track = $app, $media.Title, $media.Artist, $media.AlbumTitle -join [char]31
            $state = @{
                Active = $true
                App = $app
                Accepted = $accepted
                Title = [string]$media.Title
                Artist = [string]$media.Artist
                Playing = $playing
                Position = $elapsed
                Duration = ($timeline.EndTime - $timeline.StartTime).TotalSeconds
                Previous = $controls.IsPreviousEnabled
                Next = $controls.IsNextEnabled
                Play = $controls.IsPlayEnabled
                Pause = $controls.IsPauseEnabled
                Toggle = $controls.IsPlayPauseToggleEnabled
            }
            if ($track -cne $previousTrack) {
                $state.CoverChanged = $true
                $state.Cover = Get-CoverImage $media.Thumbnail
                $previousTrack = $track
            }
        }
        else { $previousTrack = $previousApp = '' }
    }
    catch {
        $state = @{ Active = $false; Failed = $true }
        $previousTrack = $previousApp = ''
    }
    [Console]::WriteLine((ConvertTo-Json -InputObject $state -Compress))
}
