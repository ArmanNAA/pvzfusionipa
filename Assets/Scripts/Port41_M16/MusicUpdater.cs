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

public class MusicUpdater
{
    public float musicVolume;
    public float drumVolume;
    private readonly AudioSource music;
    private readonly AudioSource musicDrum;
    private bool needPlayDrum;
    private float keepDrumingTime;

    public MusicUpdater(AudioSource a, AudioSource b)
    {
        this.music = a;
        this.musicDrum = b;
        this.musicVolume = GameAPP.currentMusicVolume;
        this.drumVolume = GameAPP.currentDrumVolume;
    }
    private void DayMusicUpdate()
    {
        if (music == null || musicDrum == null) return;
        if (needPlayDrum && !musicDrum.isPlaying && music.clip != null)
        {
            musicDrum.time = Mathf.Clamp(music.time, 0f, Mathf.Max(0f, music.clip.length - 0.1f));
            musicDrum.Play();
        }
        if (keepDrumingTime > 0f)
        {
            keepDrumingTime -= Time.unscaledDeltaTime;
            if (keepDrumingTime <= 0f) StopDrum();
        }
    }
    public void MusicUpdate()
    {
        DayMusicUpdate();
        NightMusicUpdate();
        if (music != null)
            music.volume = Mathf.MoveTowards(music.volume, musicVolume, Time.unscaledDeltaTime * 2f);
        if (musicDrum != null)
            musicDrum.volume = Mathf.MoveTowards(musicDrum.volume, needPlayDrum ? drumVolume : 0f, Time.unscaledDeltaTime * 2f);
    }
                    private void NightMusicUpdate()
    {
        if (musicDrum == null) return;
        if (needPlayDrum && !musicDrum.isPlaying && music != null && music.clip != null)
        {
            musicDrum.time = Mathf.Clamp(music.time, 0f, Mathf.Max(0f, music.clip.length - 0.1f));
            musicDrum.Play();
        }
        else if (!needPlayDrum && musicDrum.isPlaying)
        {
            musicDrum.Stop();
        }
        if (keepDrumingTime > 0f)
        {
            keepDrumingTime -= Time.unscaledDeltaTime;
            if (keepDrumingTime <= 0f) StopDrum();
        }
    }
    public void StopDrum()
    {
        needPlayDrum = false;
        keepDrumingTime = 0f;
        if (musicDrum != null && musicDrum.isPlaying) musicDrum.Stop();
    }
}
