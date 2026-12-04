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

public class JigsawManager : MonoBehaviour
{
    public static JigsawManager Instance;
    public const int JigLength = 3;
    private static readonly Dictionary<JigsawType, ValueTuple<Color, int, string>> JigColor;

    static JigsawManager()
    {
        JigColor = new Dictionary<JigsawType, ValueTuple<Color, int, string>>
        {
            { (JigsawType)2, (new Color(1f, 0f, 1f, 1f), 0, "伤害") },
            { (JigsawType)3, (new Color(0f, 1f, 0f, 1f), 1, "减伤") },
            { (JigsawType)4, (new Color(0f, 1f, 1f, 1f), 2, "射速") },
            { (JigsawType)5, (new Color(1f, 0f, 0f, 1f), 3, "治疗") },
            { (JigsawType)6, (new Color(1f, 0.922f, 0.016f, 1f), 4, "替伤") },
            { (JigsawType)7, (new Color(0.5f, 0.5f, 0.5f, 1f), 5, "防压") },
        };
    }

    public JigsawClip jigsawOnMouse;
    public Action endAction;
    public List<JigsawClip> jigsawClips = new List<JigsawClip>();
    private Board board;
    public bool showJig;

    public JigsawManager()
    {
    }
    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>();
        if (board == null) board = GetComponentInChildren<Board>();
        if (board == null) board = Board.Instance;
    }
    private Vector2 GetBoxCenter(int theColumn, int theRow)
    {
        return new Vector2(Lawnf.GetBoxXFromColumn(theColumn), Lawnf.GetBoxYFromRow(theRow));
    }
    public static Color GetJigColor(JigsawType jigsawType)
    {
        return JigColor.TryGetValue(jigsawType, out var entry) ? entry.Item1 : Color.white;
    }
    public static int GetJigIndex(JigsawType jigsawType)
    {
        return JigColor.TryGetValue(jigsawType, out var entry) ? entry.Item2 : (int)jigsawType;
    }
    public static string GetJigName(JigsawType jigsawType)
    {
        return JigColor.TryGetValue(jigsawType, out var entry) ? entry.Item3 : jigsawType.ToString();
    }
    private JigsawClip GetJigsaw()
    {
        var prefab = Resources.Load<GameObject>("jigsaw/JigSawClip");
        if (prefab == null || !prefab.TryGetComponent<JigsawClip>(out var template)) return null;
        var clip = Instantiate(template, transform, false);
        clip.theColumn = -1;
        clip.theRow = -1;
        clip.jigsawType = GetRandomJigsawType();
        clip.RefreshPreview();
        return clip;
    }
    private JigsawType GetRandomJigsawType()
    {
        var values = new List<JigsawType>((JigsawType[])Enum.GetValues(typeof(JigsawType)));
        values.Remove((JigsawType)0);
        values.Remove((JigsawType)1);
        if (board != null && board.roadNum > 1)
        {
            if (UnityEngine.Random.Range(0, 5) != 0)
                values.Remove((JigsawType)6);
            if (UnityEngine.Random.Range(0, 4) != 0)
                values.Remove((JigsawType)7);
        }
        else
        {
            values.Remove((JigsawType)6);
            values.Remove((JigsawType)7);
        }
        return values.Count > 0 ? values[UnityEngine.Random.Range(0, values.Count)] : (JigsawType)2;
    }
    public void GetRandomShape()
    {
        InitCurrentJig();
    }
    private void InitCurrentJig()
    {
        var activeBoard = board != null ? board : Board.Instance;
        if (activeBoard != null && activeBoard.gridSystem != null)
        {
            bool hasGridJigs = false;
            int rows = activeBoard.roadNum;
            int cols = activeBoard.columnNum;
            for (int r = 0; r < rows && !hasGridJigs; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var g = activeBoard.gridSystem.GetGrid(c, r);
                    if (g != null && g.jigsaws != null && g.jigsaws.Count > 0)
                    {
                        hasGridJigs = true;
                        break;
                    }
                }
            }
            if (hasGridJigs)
            {
                for (int i = jigsawClips.Count - 1; i >= 0; i--)
                {
                    if (jigsawClips[i] != null)
                        Destroy(jigsawClips[i].gameObject);
                }
                jigsawClips.Clear();

                var prefab = Resources.Load<GameObject>("jigsaw/JigSawClip");
                if (prefab != null)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            var g = activeBoard.gridSystem.GetGrid(c, r);
                            if (g == null || g.jigsaws == null) continue;
                            foreach (var jt in g.jigsaws)
                            {
                                var go = Instantiate(prefab, transform, false);
                                if (go == null) continue;
                                Vector2 center = GetBoxCenter(c, r);
                                go.transform.position = new Vector3(center.x, center.y, 0f);
                                go.transform.localScale *= 0.5f;
                                if (go.TryGetComponent<JigsawClip>(out var clip))
                                {
                                    clip.theColumn = c;
                                    clip.theRow = r;
                                    clip.jigsawType = jt;
                                    clip.RefreshPreview();
                                    if (clip.r != null)
                                    {
                                        Color color = GetJigColor(jt);
                                        color.a = 0.7f;
                                        clip.r.color = color;
                                        clip.r.sortingLayerName = $"particle{r}";
                                    }
                                    Register(clip);
                                }
                            }
                        }
                    }
                }
                showJig = true;
                return;
            }
        }

        if (jigsawClips.Count == 0)
        {
            var clip = GetJigsaw();
            if (clip != null) Register(clip);
        }
        showJig = true;
    }
    private void QuitJigStatus()
    {
        CancelDrag();
        showJig = false;
        endAction?.Invoke();
    }
    public void SwitchJigs()
    {
        showJig = !showJig;
        foreach (var clip in jigsawClips)
        {
            if (clip != null) clip.RefreshPreview();
        }
    }
    private int? pointer;
    private Vector3 dragOrigin;
    private Vector2 dragOffset;
    private Camera view;
    public int? DragPointer => pointer;

    public bool BeginDrag(int id, JigsawClip clip, Vector2 world)
    {
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen || pointer.HasValue || clip == null ||
            !jigsawClips.Contains(clip) || ActiveBoard == null) return false;
        dragOrigin = clip.transform.position;
        dragOffset = (Vector2)dragOrigin - world;
        pointer = id;
        jigsawOnMouse = clip;
        clip.SetDragging(true);
        return true;
    }

    public bool Drag(int id, Vector2 world)
    {
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen || ActiveBoard == null || pointer != id || jigsawOnMouse == null)
            return false;
        Vector2 position = world + dragOffset;
        jigsawOnMouse.transform.position = new Vector3(position.x, position.y, dragOrigin.z);
        return true;
    }

    public bool EndDrag(int id, Vector2 world)
    {
        if (pointer != id) return false;
        var activeBoard = ActiveBoard;
        var layout = activeBoard != null ? activeBoard.SceneLayout : null;
        Vector2 drop = world + dragOffset;
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen || jigsawOnMouse == null || layout == null ||
            !layout.TryWorldToCell(drop, out int column, out int row) || IsCellOccupied(column, row, layout))
        {
            CancelDrag();
            return false;
        }

        var grid = activeBoard.EnsureGridSystem();
        var destination = grid.GetGrid(column, row);
        if (destination == null)
        {
            CancelDrag();
            return false;
        }
        var previous = grid.GetGrid(jigsawOnMouse.theColumn, jigsawOnMouse.theRow);
        previous?.jigsaws.Remove(jigsawOnMouse.jigsawType);
        destination.jigsaws.Add(jigsawOnMouse.jigsawType);
        activeBoard.SaveJiasawToList();

        Vector2 center = layout.CellToWorld(column, row);
        jigsawOnMouse.transform.position = new Vector3(center.x, center.y, dragOrigin.z);
        jigsawOnMouse.theColumn = column;
        jigsawOnMouse.theRow = row;
        jigsawOnMouse.SetDragging(false);
        pointer = null;
        jigsawOnMouse = null;
        return true;
    }

    public void CancelDrag()
    {
        if (pointer.HasValue && jigsawOnMouse != null)
        {
            jigsawOnMouse.transform.position = dragOrigin;
            jigsawOnMouse.SetDragging(false);
        }
        pointer = null;
        jigsawOnMouse = null;
    }

    internal void Register(JigsawClip clip)
    {
        if (!jigsawClips.Contains(clip)) jigsawClips.Add(clip);
    }

    internal void Unregister(JigsawClip clip)
    {
        if (jigsawOnMouse == clip) CancelDrag();
        jigsawClips.Remove(clip);
    }

    private Board ActiveBoard => board == Board.Instance ? board : null;

    private bool IsCellOccupied(int column, int row, GameLevel.Scene.BoardSceneLayout layout)
    {
        Vector2 center = layout.CellToWorld(column, row);
        foreach (var clip in jigsawClips)
            if (clip != null && clip != jigsawOnMouse && clip.theColumn == column && clip.theRow == row &&
                ((Vector2)clip.transform.position - center).sqrMagnitude < 0.0025f) return true;
        return false;
    }

    private void Update()
    {
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen || ActiveBoard == null) { CancelDrag(); return; }
        if (view == null) view = Camera.main;
        if (pointer.HasValue)
        {
            int id = pointer.Value;
            if (!M16WorldPointer.TryRead(id, out var screen, out var phase) || phase == TouchPhase.Canceled
                || (phase == TouchPhase.Ended && !M16WorldPointer.CanBegin(id, screen))
                || !M16WorldPointer.TryToWorld(view, screen, dragOrigin.z, out var world))
                CancelDrag();
            else if (phase == TouchPhase.Ended)
                EndDrag(id, world);
            else
                Drag(id, world);
            return;
        }

        for (int index = 0; index < M16WorldPointer.TouchCount && !pointer.HasValue; index++)
        {
            UnityEngine.Touch touch = M16WorldPointer.GetTouch(index);
            if (touch.phase == TouchPhase.Began) BeginScreenDrag(touch.fingerId, touch.position);
        }
        if (M16WorldPointer.TryGetMouseDown(out var mousePoint))
            BeginScreenDrag(M16WorldPointer.MouseId, mousePoint);
    }

    private void BeginScreenDrag(int id, Vector2 screen)
    {
        if (!M16WorldPointer.CanBegin(id, screen)) return;
        for (int index = jigsawClips.Count - 1; index >= 0; index--)
        {
            var clip = jigsawClips[index];
            if (clip == null || !clip.isActiveAndEnabled || clip.r == null ||
                !M16WorldPointer.TryToWorld(view, screen, clip.transform.position.z, out var world)) continue;
            Bounds hit = clip.r.bounds;
            if (hit.Contains(new Vector3(world.x, world.y, hit.center.z)) && BeginDrag(id, clip, world))
                return;
        }
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelDrag;

    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelDrag;
        CancelDrag();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        jigsawClips.Clear();
    }

    private void OnApplicationFocus(bool focused) { if (!focused) CancelDrag(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelDrag(); }
}
