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

public abstract class BaseBuff<T> : IBuff<T>
{
    private readonly List<Action> listenerRemovals = new List<Action>();
    private CancellationTokenSource runtimeCancellation;

    public virtual T BuffType => default(T);
    public virtual string Description => "";
    public virtual PlantType ShowType => (PlantType)(-1);

    public void BeginRuntime()
    {
        ReleaseRuntime();
    }
    public virtual void EndRuntime()
    {
        ReleaseRuntime();
    }
    protected CancellationToken GetRuntimeToken(Board board)
    {
        if (runtimeCancellation == null)
        {
            runtimeCancellation = board != null
                ? CancellationTokenSource.CreateLinkedTokenSource(board.GetCancellationTokenOnDestroy())
                : new CancellationTokenSource();
        }
        return runtimeCancellation.Token;
    }
    protected void Listen(GameEvent eventName, Action listener)
    {
        if (listener == null) return;
        EventManager.AddListener(eventName, listener);
        listenerRemovals.Add(() => EventManager.RemoveListener(eventName, listener));
    }
    protected void ListenOnZombieTakeDamage(Action<DamageInfo> listener)
    {
        if (listener == null) return;
        EventManager.AddListenerOnZombieTakeDamage(listener);
        listenerRemovals.Add(() => EventManager.RemoveListenerOnZombieTakeDamage(listener));
    }
    protected void ListenWithData(GameEvent eventName, Action<object> listener)
    {
        if (listener == null) return;
        EventManager.AddListener_obj(eventName, listener);
        listenerRemovals.Add(() => EventManager.RemoveListener(eventName, listener));
    }
    public virtual void OnBoardEnd(Board board)
    {
    }
    public virtual void OnBoardLateStart(Board board)
    {
    }
    public virtual void OnBoardStart(Board board)
    {
    }
    public virtual void OnRemoved(Board board)
    {
        ReleaseRuntime();
    }
    public virtual void OnSelect(Board board)
    {
    }
    public virtual void ReinforcePlant(Board board, Plant plant)
    {
    }
    public virtual void ReinforceZombie(Zombie zombie)
    {
    }
    private void ReleaseRuntime()
    {
        if (listenerRemovals != null)
        {
            for (int i = 0; i < listenerRemovals.Count; i++)
                listenerRemovals[i]?.Invoke();
            listenerRemovals.Clear();
        }
        if (runtimeCancellation != null)
        {
            try { runtimeCancellation.Cancel(); } catch { }
            try { runtimeCancellation.Dispose(); } catch { }
            runtimeCancellation = null;
        }
    }
}
