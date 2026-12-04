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
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class AdvantureMission
{
    public Board board;
    public string description;
    public string complete1;
    public string complete2;
    public float timer;
    public bool end;
    public bool complete;
    public bool single;
    public MissionResult result;
    public MissionResult endResult;
    private MissionResult startEndResult;
    private bool submitting;
    private LinkedList<(float Time, long Total)> burstSamples;
    internal Func<MissionResult> finishTarget;
    public Func<MissionResult> target;
    public Action onLook;
    public Func<ValueTuple<MissionResult, int>> onSubmit;
    public int needSubmitCount;
    public int submitCount;
    [SerializeField]
    private int count;
    public AdvantureLevel level;

    public int Count { get => count; set => count = value; }

    public AdvantureMission()
    {
    }

    public void LookProgress()
    {
        if (onLook == null)
        {
            InGameText.Instance?.ShowText("暂无", 3f);
            return;
        }
        onLook.Invoke();
    }

    private void MissionComplete()
    {
        complete = true;
        string awardDesc = result == MissionResult.First ? complete1 : complete2;
        if (!string.IsNullOrEmpty(awardDesc))
        {
            InGameText.Instance?.ShowText("任务完成：从<color=red>下一关</color>开始，" + awardDesc, 10f, true);
            GameAPP.PlaySound(125, 0.5f, 1f);
        }
    }

    public void OnStart()
    {
        if (!string.IsNullOrEmpty(description))
            InGameText.Instance?.ShowText(description, 30f);
        if (endResult != MissionResult.Nothing)
            startEndResult = endResult;
    }

    public void OnUpdate()
    {
        if (complete) return;
        if (startEndResult != MissionResult.Nothing && endResult == MissionResult.Nothing)
        {
            InGameText.Instance?.ShowText(startEndResult == MissionResult.First ? "【任务一】已失败" : "【任务二】已失败", 3f);
            startEndResult = MissionResult.Nothing;
        }
        if (result == MissionResult.Nothing)
            result = end ? endResult : target?.Invoke() ?? MissionResult.Nothing;
        if (result != MissionResult.Nothing)
            MissionComplete();
    }

    internal void Finish()
    {
        if (end)
        {
            OnUpdate();
            return;
        }
        OnUpdate();
        end = true;
        if (!complete && finishTarget != null)
            endResult = finishTarget.Invoke();
        OnUpdate();
    }

    internal bool HasOneSecondGain(long total, long threshold)
    {
        burstSamples ??= new LinkedList<(float Time, long Total)>();
        float now = Time.time;
        while (burstSamples.First != null && now - burstSamples.First.Value.Time > 1f)
            burstSamples.RemoveFirst();

        if (burstSamples.First != null && total - burstSamples.First.Value.Total >= threshold)
            return true;

        // A newer, lower total is a better baseline for every subsequent sample.
        while (burstSamples.Last != null && total <= burstSamples.Last.Value.Total)
            burstSamples.RemoveLast();
        burstSamples.AddLast((now, total));
        return false;
    }

    public void Show(float time)
    {
        if (!string.IsNullOrEmpty(description))
            InGameText.Instance?.ShowText(description, time);
    }

    public void Submit()
    {
        if (end)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            InGameText.Instance?.ShowText("关卡已结束", 3f);
            return;
        }
        if (submitting) return;
        if (complete || result != MissionResult.Nothing)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            InGameText.Instance?.ShowText("任务已经结束", 3f);
            return;
        }
        if (onSubmit == null)
        {
            GameAPP.PlaySound(26, 0.5f, 1f);
            InGameText.Instance?.ShowText("没有需要提交的任务", 3f);
            return;
        }
        submitting = true;
        try
        {
            var res = onSubmit.Invoke();
            submitCount += res.Item2;
            if (submitCount < needSubmitCount)
            {
                InGameText.Instance?.ShowText(string.Format("还差{0}个", needSubmitCount - submitCount), 3f);
                return;
            }
            result = res.Item1;
        }
        finally
        {
            submitting = false;
        }
    }

    public static void TryAddCount(AdvantureLevel level) => TryAddCount(level, 1);

    public static void TryAddCount(AdvantureLevel level, int value)
    {
        var manager = AdvantureManager.Instance;
        if (manager == null || manager.board == null || manager.board != Board.Instance) return;
        var mission = manager.mission;
        if (mission != null && !mission.end && mission.level == level)
            mission.count += value;
    }
}
