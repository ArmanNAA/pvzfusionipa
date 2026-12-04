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
using BallType = ZumaBall.BallType;

public class Zuma : MonoBehaviour
{
    public struct BackSegment
    {
    public int segment;
    public float speed;
    public int combo;
    
    }

    public static Zuma Instance;
    public int nextLayer;
    public float maxSpeed;
    public float headSpeed;
    private readonly int maxBallCount = 300;
    private int summonBallCount;
    private BallType lastType;
    public bool gameOver;
    public List<GameObject> ballPrefab = new List<GameObject>();
    public List<ZumaBall> ballSegmentList = new List<ZumaBall>();
    [SerializeField]
    private List<BackSegment> backSegmentList = new List<BackSegment>();
    private const float BackSpeed = 15f;
    private readonly List<ZumaBall> searchDestoryList = new List<ZumaBall>();
    private readonly List<ZumaBall> fallBackList = new List<ZumaBall>();
    private MapConfig map;
    // ZumaBall and both path samplers expose normalized progress. Convert PC sample units at that boundary.
    private float BallSpacingProgress => 1f / Mathf.Max(1, PathPointCount - 1);
    private int PathPointCount => map != null && map.pathPointList?.Count > 1
        ? map.pathPointList.Count : BezierPathController.Instance?.ballPointList.Count ?? 0;

    public Zuma()
    {
    }
    private void Awake()
    {
        Instance = this;
        map = GetComponent<MapConfig>();
        headSpeed = maxSpeed = 15f;
    }
    internal void RemoveBallFromChain(ZumaBall ball)
    {
        if (ball == null) return;
        int idx = ballSegmentList.IndexOf(ball);
        if (idx >= 0)
        {
            if (ball.Next != null) ballSegmentList[idx] = ball.Next;
            else RemoveSegmentAt(idx);
        }
    }
    private void BackSegments()
    {
        for (int i = backSegmentList.Count - 1; i >= 0; i--)
        {
            var segment = backSegmentList[i];
            if (segment.segment < 0 || segment.segment + 1 >= ballSegmentList.Count)
                backSegmentList.RemoveAt(i);
            else
                SegmentBack(segment);
        }
        CheckFallbackBall();
    }
    private void BallSegmentConnect()
    {
        for (int i = ballSegmentList.Count - 1; i > 0; i--)
        {
            var prevSegTail = ballSegmentList[i - 1]?.Tail;
            var curHead = ballSegmentList[i];
            if (prevSegTail != null && curHead != null && Mathf.Abs(prevSegTail.progress - curHead.progress) <= BallSpacingProgress * 1.2f)
            {
                prevSegTail.Next = curHead;
                curHead.Pre = prevSegTail;
                backSegmentList.RemoveAll(segment => segment.segment == i - 1);
                RemoveSegmentAt(i);
                if (!searchDestoryList.Contains(curHead)) searchDestoryList.Add(curHead);
            }
        }
    }
    private void CheckFallbackBall()
    {
        for (int i = fallBackList.Count - 1; i >= 0; i--)
        {
            var b = fallBackList[i];
            if (b == null || b.fallbackTarget == null) { fallBackList.RemoveAt(i); continue; }
            if (Mathf.Abs(b.progress - b.fallbackTarget.progress) <= BallSpacingProgress * 1.15f)
            {
                if (!searchDestoryList.Contains(b)) searchDestoryList.Add(b);
                fallBackList.RemoveAt(i);
            }
        }
    }
    private void CheckGameFail()
    {
        for (int i = 0; i < ballSegmentList.Count; i++)
        {
            var cur = ballSegmentList[i];
            int g = 0;
            while (cur != null && g++ < 512)
            {
                if (cur.progress >= 1f)
                {
                    gameOver = true;
                    GameAPP.PlaySound(40);
                    UIMgr.EnterLoseMenu("祖玛球进入了终点！");
                    return;
                }
                cur = cur.Next;
            }
        }
    }
    private void CheckVictory()
    {
        if (!gameOver && summonBallCount >= maxBallCount && ballSegmentList.Count == 0)
            Victory();
    }
    public ZumaBall CreateBall(Vector2 position, Quaternion quaternion, BallType ballType)
    {
        int index = (int)ballType;
        ZumaBall instance;
        if (ballPrefab != null && index >= 0 && index < ballPrefab.Count && ballPrefab[index] != null
            && ballPrefab[index].TryGetComponent<ZumaBall>(out var ball))
        {
            instance = Instantiate(ball, position, quaternion, transform);
            instance.name = ball.name;
            if (instance.TryGetComponent<SortingGroup>(out var sorting))
            {
                sorting.sortingOrder = ++nextLayer;
                sorting.sortingLayerName = "plant0";
            }
        }
        else
        {
            var go = new GameObject($"ZumaBall_{ballType}", typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(ZumaBall));
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.rotation = quaternion;
            instance = go.GetComponent<ZumaBall>();
            if (instance.rb != null) instance.rb.gravityScale = 0f;
        }

        instance.theBallType = ballType;
        return instance;
    }
    private void FirstSegmentMove()
    {
        if (ballSegmentList.Count == 0)
        {
            if (summonBallCount < maxBallCount)
                ballSegmentList.Add(SpawnRoadBall(0f));
            return;
        }
        var head = ballSegmentList[0];
        if (head == null) { RemoveSegmentAt(0); return; }
        head.progress = Mathf.Min(1f, head.progress + headSpeed * BallSpacingProgress * Time.deltaTime);
        UpdateBallProgress(head);
        var cur = head;
        int g = 0;
        while (cur.Next != null && g++ < 512)
        {
            float targetP = Mathf.Max(0f, cur.progress - BallSpacingProgress);
            cur.Next.progress = Mathf.Max(cur.Next.progress, targetP);
            UpdateBallProgress(cur.Next);
            cur = cur.Next;
        }
        var tail = ballSegmentList[ballSegmentList.Count - 1]?.Tail;
        while (summonBallCount < maxBallCount && tail != null && tail.progress >= BallSpacingProgress)
        {
            var added = SpawnRoadBall(Mathf.Max(0f, tail.progress - BallSpacingProgress));
            tail.Next = added;
            added.Pre = tail;
            tail = added;
        }
    }

    private ZumaBall SpawnRoadBall(float progress)
    {
        var ball = CreateBall(GetPathPosition(progress), Quaternion.identity, GetRoadBallType());
        ball.theBallStatus = ZumaBall.BallStatus.OnRoad;
        ball.progress = progress;
        summonBallCount++;
        return ball;
    }

    private BallType GetRoadBallType()
    {
        var next = (BallType)UnityEngine.Random.Range(0, (int)BallType.ExplodeBall);
        if (UnityEngine.Random.Range(0, 5) != 0) lastType = next;
        return lastType;
    }
    public static BallType GetShootBallType()
    {
        if (UnityEngine.Random.Range(0, 10) == 0) return BallType.ExplodeBall;
        return (BallType)UnityEngine.Random.Range(0, (int)BallType.ExplodeBall);
    }
    private void SearchDestory()
    {
        if (searchDestoryList.Count == 0) return;
        for (int i = searchDestoryList.Count - 1; i >= 0; i--)
        {
            var anchor = searchDestoryList[i];
            searchDestoryList.RemoveAt(i);
            if (anchor == null || anchor.deleteFlag) continue;
            if (anchor.SameColorCount(out var matched) >= 3)
            {
                ClearRun(matched);
            }
        }
    }
    private void ClearRun(List<ZumaBall> run)
    {
        int segment = run[0].SegmentIndex;
        var before = run[0].Pre;
        var after = run[run.Count - 1].Next;
        if (before != null) before.Next = null;
        if (after != null) after.Pre = null;

        if (before == null)
        {
            if (after == null) RemoveSegmentAt(segment);
            else ballSegmentList[segment] = after;
        }
        else if (after != null)
        {
            int trailingIndex = segment + 1;
            ballSegmentList.Insert(trailingIndex, after);
            ShiftBackSegments(trailingIndex, 1);
            StartBack(segment, BackSpeed);
        }

        foreach (var ball in run)
        {
            ball.deleteFlag = true;
            ball.Pre = null;
            ball.Next = null;
            ball.gameObject.SetActive(false);
            Destroy(ball.gameObject);
        }
        GameAPP.PlaySound(55);
        if (Board.Instance != null) Board.Instance.theSun += run.Count * 25;
    }

    private void RemoveSegmentAt(int index)
    {
        ballSegmentList.RemoveAt(index);
        ShiftBackSegments(index, -1);
    }

    private void ShiftBackSegments(int index, int shift)
    {
        for (int i = backSegmentList.Count - 1; i >= 0; i--)
        {
            var segment = backSegmentList[i];
            if (segment.segment == index && shift < 0)
                backSegmentList.RemoveAt(i);
            else if (segment.segment >= index)
            {
                segment.segment += shift;
                backSegmentList[i] = segment;
            }
        }
    }

    private void SegmentBack(BackSegment segment)
    {
        float distance = segment.speed * BallSpacingProgress * Time.deltaTime;
        for (var ball = ballSegmentList[segment.segment]; ball != null; ball = ball.Next)
        {
            ball.progress = Mathf.Max(0f, ball.progress - distance);
            UpdateBallProgress(ball);
        }
    }
    private void ShootBallInsert()
    {
        if (ZumaShooter.Instance == null || ZumaShooter.Instance.shootBallList == null) return;
        var shots = ZumaShooter.Instance.shootBallList;
        for (int s = shots.Count - 1; s >= 0; s--)
        {
            var shot = shots[s];
            if (shot == null || shot.theBallStatus != ZumaBall.BallStatus.Moving) continue;
            bool inserted = false;
            for (int seg = 0; seg < ballSegmentList.Count && !inserted; seg++)
            {
                var cur = ballSegmentList[seg];
                int g = 0;
                while (cur != null && g++ < 512)
                {
                    if (cur.IsCross(shot.transform.position, 0.55f))
                    {
                        shots.RemoveAt(s);
                        if (shot.theBallType == BallType.ExplodeBall)
                        {
                            var blast = new List<ZumaBall> { cur };
                            for (var previous = cur.Pre; previous != null && blast.Count < 3; previous = previous.Pre)
                                blast.Insert(0, previous);
                            int count = blast.Count;
                            for (var next = cur.Next; next != null && blast.Count < count + 2; next = next.Next)
                                blast.Add(next);
                            shot.Die();
                            ClearRun(blast);
                            inserted = true;
                            break;
                        }
                        if (shot.rb != null) shot.rb.velocity = Vector2.zero;
                        shot.theBallStatus = ZumaBall.BallStatus.OnRoad;
                        shot.progress = cur.progress + BallSpacingProgress * 0.5f;
                        var prev = cur.Pre;
                        shot.Pre = prev;
                        shot.Next = cur;
                        cur.Pre = shot;
                        if (prev != null) prev.Next = shot;
                        else ballSegmentList[seg] = shot;
                        UpdateBallProgress(shot);
                        searchDestoryList.Add(shot);
                        GameAPP.PlaySound(54);
                        inserted = true;
                        break;
                    }
                    cur = cur.Next;
                }
            }
        }
    }
    private IEnumerator Start()
    {
        if (ballSegmentList.Count == 0 && !gameOver)
            ballSegmentList.Add(SpawnRoadBall(0f));
        yield return new WaitForSeconds(2f);
        headSpeed = maxSpeed = 1.5f;
    }
    private void StartBack(int segment, float speed, int combo = 1)
    {
        if (segment >= 0 && !backSegmentList.Exists(entry => entry.segment == segment))
            backSegmentList.Add(new BackSegment { segment = segment, speed = speed, combo = combo });
    }
    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || Time.timeScale <= 0f || gameOver) return;
        FirstSegmentMove();
        ShootBallInsert();
        BackSegments();
        BallSegmentConnect();
        SearchDestory();
        CheckVictory();
        CheckGameFail();
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void UpdateBallProgress(ZumaBall ball)
    {
        if (ball != null && PathPointCount > 1)
            ball.transform.position = GetPathPosition(ball.progress);
    }

    private Vector3 GetPathPosition(float progress)
    {
        if (map != null && map.pathPointList?.Count > 1)
            return map.GetPosition(progress);
        var path = BezierPathController.Instance;
        return path != null ? path.GetPosition(progress) : transform.position;
    }
    private void Victory()
    {
        if (gameOver) return;
        gameOver = true;
        GameAPP.PlaySound(14);
        var b = Board.Instance;
        if (b != null)
        {
            if (!b.droppedAwardOrOver) BoardVictory.Win(b);
            return;
        }

        if (GameAPP.board == null || GameAPP.board.GetComponentInChildren<Zuma>() != this) return;
        var prize = Resources.Load<GameObject>("board/award/TrophyZuma");
        if (prize == null) return;
        var cannon = ZumaShooter.Instance != null ? ZumaShooter.Instance.cannonPos : null;
        Vector3 position = cannon != null ? cannon.position : transform.position;
        position.z = 0f;
        Instantiate(prize, position, Quaternion.identity, transform);
    }
}
