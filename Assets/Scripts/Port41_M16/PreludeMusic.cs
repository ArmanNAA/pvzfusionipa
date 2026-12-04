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

public class PreludeMusic : MonoBehaviour
{
    public AudioSource audioSource;

    private Coroutine completion;
    private AudioSource playingSource;

    public PreludeMusic()
    {
    }
    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }
    public void OnActive(MusicType musicType)
    {
        if (!isActiveAndEnabled) return;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        var clip = GameAPP.GetMusicClip((global::MusicType)(int)musicType);
        if (audioSource == null || clip == null) return;

        CancelPlayback();
        clip.LoadAudioData();
        audioSource.clip = clip;
        audioSource.Play();
        playingSource = audioSource;
        completion = StartCoroutine(PreludeOver());
    }

    private IEnumerator PreludeOver()
    {
        yield return null;
        while (playingSource != null && playingSource.isPlaying)
            yield return null;

        completion = null;
        playingSource = null;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        CancelPlayback();
    }

    private void CancelPlayback()
    {
        if (completion != null) StopCoroutine(completion);
        completion = null;
        if (playingSource != null) playingSource.Stop();
        playingSource = null;
    }
}
