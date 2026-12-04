using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class SoundManager
{
    public static Dictionary<SoundType, ValueTuple<int, float>> currentSoundCount;
    public static Dictionary<MusicType, string> MusicNames;
    public Dictionary<SoundType, AudioClip> sounds = new Dictionary<SoundType, AudioClip>();
    public Dictionary<MusicType, AudioClip> musics = new Dictionary<MusicType, AudioClip>();
    public MusicUpdater musicUpdater;
    private readonly Dictionary<MusicType, MusicType> drumPairs = new Dictionary<MusicType, MusicType>();

    public SoundManager(AudioSource a1, AudioSource a2)
    {
    }
    public static float GetSoundPitch(int soundID, float defaultPitch)
    {
        if (soundID <= 2) return UnityEngine.Random.Range(1.0f, 1.7f);
        return defaultPitch > 0f ? defaultPitch : 1f;
    }
    public static float GetSoundStartTime(int soundID)
    {
        return soundID <= 2 ? 0.05f : 0f;
    }
    private void LoadMusic()
    {
        foreach (MusicType mt in Enum.GetValues(typeof(MusicType)))
        {
            var clip = GameAPP.GetMusicClip((global::MusicType)(int)mt);
            if (clip != null) musics[mt] = clip;
        }
    }
    private void LoadSound()
    {
        foreach (SoundType st in Enum.GetValues(typeof(SoundType)))
        {
            var clip = GameAPP.GetSoundClip(st);
            if (clip != null) sounds[st] = clip;
        }
    }
    public static Task<bool> PlaySound(AudioClip clip, float volume = 1, float pitch = 1, float startTime = 0)
    {
        if (clip == null) return Task.FromResult(false);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySound(clip, volume * GameAPP.gameSoundVolume);
        return Task.FromResult(true);
    }
    public bool TryGetMusicDrum(MusicType theMusicType, out AudioClip drumMusicType)
    {
        if (drumPairs.TryGetValue(theMusicType, out var dt) && musics.TryGetValue(dt, out drumMusicType) && drumMusicType != null)
            return true;
        drumMusicType = null;
        return false;
    }
}
