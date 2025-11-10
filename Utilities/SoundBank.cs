using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using DragonDen.Hitmarker.Enums;
using UnityEngine;
using UnityEngine.Networking;

namespace DragonDen.Hitmarker.Utilities;

internal static class SoundBank
{
    private static AudioSource source;
    private static Dictionary<EHitMarkerType, KeyValuePair<string, AudioClip>> clips;

    private static void Ensure()
    {
        if (source != null) return;
        var gameObject = new GameObject("DragonDen.Hitmarker.Audio");
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = Settings.MasterVolume.Value;
        Task.Run(LoadClips);
    }

    public static void Reload()
    {
        if (source == null)
        {
            Ensure();
            return;
        }

        Task.Run(LoadClips);
    }

    private static async Task LoadClips()
    {
        var fileNormalHit= Settings.HitSoundFile.Value.Trim();
        var fileHeadshotHit = Settings.HeadshotSoundFile.Value.Trim();
        var fileNormalKill = Settings.KillSoundFile.Value.Trim();
        
        await ClipSetNewPath(EHitMarkerType.ChestHit,  fileNormalHit);
        await ClipSetNewPath(EHitMarkerType.HeadHit, fileHeadshotHit);
        await ClipSetNewPath(EHitMarkerType.ChestKill, fileNormalKill);
    }

    private static async Task ClipSetNewPath(EHitMarkerType markerType, string newFilename)
    {
        if (newFilename.IsNullOrEmpty())
        {
            return;
        }
        
        var filePath = Path.Combine(Plugin.SoundsPath, newFilename);
        
        if (!File.Exists(filePath))
        {
            Plugin.Logger.LogError($"Clip file {newFilename} not found");
            return;
        }
        
        if (!clips.TryGetValue(markerType, out var clipInfo))
        {
            clips.Add(markerType, new KeyValuePair<string, AudioClip>());
        }

        if (clipInfo.Key == filePath)
        {
            return;
        }

        if (!await TryLoadAudio(Path.Combine(Plugin.SoundsPath, newFilename), out AudioClip clip))
        {
            Plugin.Logger.LogError($"Failed to set new path for clip {markerType} to {newFilename}.");
            return;
        }
        
        clips[markerType] = new KeyValuePair<string, AudioClip>(newFilename, clip);
        Plugin.Logger.LogMessage($"Updated {markerType} to use file {filePath}.");
    }

    public static void PlayHit(EHitMarkerType markerType)
    {
        Ensure();
        if (!clips.TryGetValue(markerType, out var clipInfo))
        {
            return;
        }
        source.volume =  Settings.MasterVolume.Value * Settings.HitSoundVolume.Value;
        source.PlayOneShot(clipInfo.Value);
    }
    
    private static Task<bool> TryLoadAudio(string path, out AudioClip clip)
    {
        if (path.IsNullOrEmpty())
        {
            clip = null;
            return Task.FromResult(false);
        }

        using var audioRequest = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.UNKNOWN);
        audioRequest.SendWebRequest();
        try
        {
            while (!audioRequest.isDone) Task.Delay(5);
            if (audioRequest.result != UnityWebRequest.Result.Success)
            {
                Plugin.Logger.LogError(
                    $"Failed to load audio on path {path}, with error {audioRequest.error} ({audioRequest.result})");
                clip = null;
                return Task.FromResult(false);
            }

            clip = DownloadHandlerAudioClip.GetContent(audioRequest);
            return Task.FromResult(clip != null);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Failed to load audio on path {path}, with unexpected error {e.Message}");
#if DEBUG
            Plugin.Logger.LogError(e.ToString());
#endif
            clip = null;
            return Task.FromResult(false);
        }
    }
}