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
using UI;

public class MiniPet : MonoBehaviour, IDamageMaker
{
    private static readonly Dictionary<PetType, PetOriginalData> PetOriginalDataDic;
    [Header("参数")]
    public int thePetColumn;
    public int thePetRow;
    public int level;
    public float damage;
    public float attackRange;
    public float attackSpeed;
    public float attributeSpeed;
    public float attackInterval;
    public PetData data;
    public PetOriginalData originalData;
    [Header("倒计时")]
    public float attackTimer;
    public float attributeTimer;
    public float holdTimer;
    [Header("手动引用")]
    public Transform shoot;
    public GameObject lily;
    public GameObject levelIcon;
    public GameObject levelIcon2;
    [Header("引用")]
    public Mouse mouse;
    public Board board;
    public SortingGroup sortingGroup;
    public Animator anim;
    public Rigidbody2D rb;
    [Header("碰撞检测层级")]
    public LayerMask plantLayer;
    public LayerMask zombieLayer;
    [Header("运动属性")]
    public Vector2Int targetGrid;
    public Vector2 targetPosition;
    public bool moving;
    public bool player;
    public bool holdOn;
    public float moveSpeed;

    public virtual float Damage { get; set; }
    public virtual Team Team { get; set; }

    static MiniPet()
    {
        PetOriginalDataDic = new Dictionary<PetType, PetOriginalData>
        {
            { PetType.PetGargantuar, new PetOriginalData { attackDamage = 200f, attackRange = 1.5f, attackInterval = 1.8f } },
            { PetType.PetFootball, new PetOriginalData { attackDamage = 120f, attackRange = 3.0f, attackInterval = 1.2f } },
            { PetType.PetSnowBoss, new PetOriginalData { attackDamage = 150f, attackRange = 8.0f, attackInterval = 2.0f } },
            { PetType.PetJackbox, new PetOriginalData { attackDamage = 300f, attackRange = 2.0f, attackInterval = 2.5f } },
            { PetType.PetDrown, new PetOriginalData { attackDamage = 160f, attackRange = 6.0f, attackInterval = 1.5f } },
            { PetType.PetHorse, new PetOriginalData { attackDamage = 80f, attackRange = 6.0f, attackInterval = 1.4f } },
            { PetType.PetImp, new PetOriginalData { attackDamage = 100f, attackRange = 2.5f, attackInterval = 1.6f } },
            { PetType.PetKirov, new PetOriginalData { attackDamage = 140f, attackRange = 8.0f, attackInterval = 1.5f } },
            { PetType.PetPaper, new PetOriginalData { attackDamage = 110f, attackRange = 5.0f, attackInterval = 1.1f } },
        };
    }
    protected virtual void AnimAttack()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, thePetRow, Mathf.Max(1.5f, attackRange));
        if (nz != null && CheckZombie(nz))
        {
            nz.TakeDamage(0, Mathf.Max(20, Mathf.RoundToInt(damage)));
            GetExperience(10);
        }
    }
    protected virtual void AttackReady(bool moveOver)
    {
        if (moveOver) AnimAttack();
    }
    private void AttackUpdate()
    {
        attackTimer += Time.deltaTime * Mathf.Max(0.1f, attackSpeed > 0f ? attackSpeed : 1f);
        float iv = attackInterval > 0f ? attackInterval : 1.5f;
        if (attackTimer >= iv)
        {
            attackTimer = 0f;
            AttackReady(true);
        }
    }
    protected virtual void AttributeEvent()
    {
        if (player) PlayerPositionUpdate();
    }
    private void AttributeUpdate()
    {
        attributeTimer += Time.deltaTime * Mathf.Max(0.1f, attributeSpeed > 0f ? attributeSpeed : 1f);
        if (attributeTimer >= 1f)
        {
            attributeTimer = 0f;
            AttributeEvent();
        }
    }
    protected virtual void Awake()
    {
        board = Board.Instance;
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        sortingGroup = GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (moveSpeed <= 0f) moveSpeed = 3f;
        if (attackInterval <= 0f) attackInterval = 1.5f;
        if (damage <= 0f) damage = 20f;
        Team = Team.Player;
    }
    public virtual bool CanAttack(IDamageable target)
    {
        return target != null;
    }
    protected virtual bool CheckZombie(Zombie zombie)
    {
        return zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled;
    }
    protected virtual bool CheckZombie(Zombie zombie, int row)
    {
        return CheckZombie(zombie) && zombie.theZombieRow == row;
    }
    protected virtual bool CheckZombie_Search(Zombie zombie)
    {
        return CheckZombie(zombie);
    }
    public void GetExperience(int value)
    {
        if (value <= 0) return;
        int prevLevel = level;
        level = Mathf.Clamp(level + (value >= 25 ? 1 : 0), 1, 3);
        damage += value * 0.5f;
        NumberPopManager.Instance?.SetPopUp(board != null ? board : Board.Instance, transform.position, $"+{value} EXP", Color.yellow);
        if (levelIcon != null) levelIcon.SetActive(level >= 2);
        if (levelIcon2 != null) levelIcon2.SetActive(level >= 3);
        if (level > prevLevel) GameAPP.PlaySound(30);
    }
    protected int GetZombieMaxHealthRow()
    {
        int bestRow = Mathf.Clamp(thePetRow, 0, 4);
        long bestHp = -1;
        int rows = board != null ? Mathf.Max(1, board.roadNum) : 5;
        for (int r = 0; r < rows; r++)
        {
            long sum = 0;
            foreach (var z in Lawnf.GetZombiesByRow(r))
                if (z != null && z.theStatus != 1 && !z.isMindControlled) sum += z.CurrentAllHealth;
            if (sum > bestHp) { bestHp = sum; bestRow = r; }
        }
        return bestRow;
    }
    protected void LayerUpdate()
    {
        thePetColumn = Lawnf.GetColumnFromX(transform.position.x);
        thePetRow = Lawnf.GetRowFromY(transform.position.y);
        if (sortingGroup != null)
            sortingGroup.sortingLayerName = $"zombie{Mathf.Clamp(thePetRow, 0, 5)}";
    }
    protected virtual void PetUpdate()
    {
        if (moving)
        {
            transform.position = Vector2.MoveTowards(transform.position, targetPosition, Mathf.Max(1f, moveSpeed) * Time.deltaTime);
            if (((Vector2)transform.position - targetPosition).sqrMagnitude < 0.01f) moving = false;
        }
    }
    protected virtual void PlayerPositionUpdate()
    {
        LayerUpdate();
        Vector2 dir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.position += (Vector3)(dir.normalized * Mathf.Max(1f, moveSpeed) * Time.deltaTime);
            if (Mathf.Abs(dir.x) > 0.05f)
                transform.rotation = Quaternion.Euler(0f, dir.x < 0f ? 180f : 0f, 0f);
        }
    }
    protected virtual void PositionUpdate()
    {
        LayerUpdate();
        if (player) PlayerPositionUpdate();
        else PetUpdate();
    }
    public static MiniPet SetPet(Board board, Vector2 position, PetType petType)
    {
        GameObject prefab = null;
        if (GameAPP.resourcesManager != null && GameAPP.resourcesManager.petPrefabs.TryGetValue(petType, out var pf))
            prefab = pf;
        if (prefab == null)
            prefab = Resources.Load<GameObject>($"minipet/prefabs/{petType}")
                ?? Resources.Load<GameObject>($"MiniPet/{petType}") ?? Resources.Load<GameObject>($"Pets/{petType}");
        var go = prefab != null
            ? Instantiate(prefab, position, Quaternion.identity, board != null ? board.transform : null)
            : new GameObject(petType.ToString(), typeof(MiniPet));
        if (prefab == null)
        {
            if (board != null) go.transform.SetParent(board.transform, false);
            go.transform.position = position;
        }
        if (!go.TryGetComponent<MiniPet>(out var pet))
            pet = go.AddComponent<MiniPet>();
        pet.board = board;
        pet.targetPosition = position;
        if (PetOriginalDataDic != null && PetOriginalDataDic.TryGetValue(petType, out var orig) && orig != null)
        {
            pet.originalData = orig;
            orig.FirstLoad(pet);
        }
        return pet;
    }
    protected virtual void SetTarget()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, -1, 10f);
        if (nz != null)
        {
            targetPosition = nz.transform.position;
            moving = true;
        }
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (mouse == null) mouse = Mouse.Instance;
        LayerUpdate();
    }
    private void Update()
    {
        if (board == null || board != Board.Instance || GameAPP.theGameStatus != 0) return;
        PositionUpdate();
        AttackUpdate();
        AttributeUpdate();
    }
}
