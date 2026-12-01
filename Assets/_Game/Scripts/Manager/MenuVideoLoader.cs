using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Video;

// Gets the menu's background video playing while the loading cover is still up. When it cannot
// start in time the menu shows its still picture instead. One video is loaded at a time.
public sealed class MenuVideoLoader
{
    // Empty between loads.
    private VideoPlayer video;
    private bool firstFrameReady;

    public bool Failed { get; private set; }

    public void Begin(VideoPlayer source)
    {
        video = source;
        firstFrameReady = false;
        Failed = false;
        video.errorReceived += OnVideoError;
        video.frameReady += OnFrameReady;
        video.sendFrameReadyEvents = true;
        video.Stop();
        video.Prepare();
    }

    public void Play()
    {
        video.Play();
    }

    // Waits until the video is prepared, or has drawn its first frame, calling onWaiting on
    // every frame spent waiting. Running past the timeout counts as a failure.
    public IEnumerator Wait(bool forFrame, float timeout, Action onWaiting)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!IsReady(forFrame) && !Failed && Time.realtimeSinceStartup < deadline)
        {
            onWaiting();
            yield return null;
        }
        if (!IsReady(forFrame)) Failed = true;
    }

    // Ends the load by showing either the video or the still picture.
    public void Finish(Mainmenu menu)
    {
        Unsubscribe();
        if (Failed)
        {
            video.Stop();
            menu.ShowBackgroundFallback();
            GameDiagnostics.LogWarning("Menu video could not start; showing the static background.", menu);
        }
        else
        {
            menu.ShowVideoBackground();
        }
        video = null;
    }

    // Lets go of a load that is abandoned halfway. Between loads there is nothing to release.
    public void Release()
    {
        if (video == null) return;
        Unsubscribe();
        video = null;
    }

    private bool IsReady(bool forFrame)
    {
        return forFrame ? firstFrameReady : video.isPrepared;
    }

    private void Unsubscribe()
    {
        video.errorReceived -= OnVideoError;
        video.frameReady -= OnFrameReady;
        video.sendFrameReadyEvents = false;
    }

    private void OnFrameReady(VideoPlayer source, long frame) => firstFrameReady = true;

    private void OnVideoError(VideoPlayer source, string message)
    {
        Failed = true;
        GameDiagnostics.LogWarning($"Menu video: {message}", source);
    }
}
