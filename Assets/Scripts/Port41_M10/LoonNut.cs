using UnityEngine;
using UnityEngine.Rendering;

public class LoonNut : MonoBehaviour, IDamageMaker
{
    public enum LoonDirection
    {
        Right = 0,
        Up = 1,
        Down = 2
    }

    private Board board;
    private Animator animator;
    private bool spent;
    private bool hitInRow;
    private int hitCount;
    private float damageMultiplier = 1f;

    public int thePlantType;
    public int currentRow;
    public int damage = 1800;
    public SortingGroup sortingGroup;
    public LoonDirection direction;

    public Team Team { get; set; } = Team.Player;
    public bool CanAttack(IDamageable target) => target != null && target.Team != Team;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        sortingGroup = GetComponent<SortingGroup>();
        if (TryGetComponent<Rigidbody2D>(out var body)) body.useFullKinematicContacts = true;
        direction = LoonDirection.Right;
        if (damage <= 0) damage = 1800;
        if (AdvantureData.GetResult(4, 1)) damageMultiplier += 1f;
    }

    internal void Initialize(Board owner, int row, MixData.PlantType plantType, int rollDamage)
    {
        board = owner;
        thePlantType = (int)plantType;
        damage = rollDamage;
        SetRow(row);
    }

    private void Start()
    {
        if (board == null) board = GetComponentInParent<Board>();
        GameAPP.PlaySound(SoundType.Bowling);
        SetRow(currentRow);
    }

    private void SetSortingRow(int row)
    {
        if (sortingGroup != null)
            sortingGroup.sortingLayerName = $"bullet{board?.VisualRow(row) ?? Mathf.Clamp(row, 0, 5)}";
    }

    private void SetRow(int row)
    {
        if (currentRow != row) hitInRow = false;
        currentRow = row;
        SetSortingRow(row);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (spent || hitInRow || board == null || GameAPP.theGameStatus != 0 || collision == null) return;
        var zombie = collision.GetComponentInParent<Zombie>();
        if (zombie == null || zombie.board != board || zombie.theZombieRow != currentRow
            || zombie.IsAwaitingVisibleEntrance || zombie.Team == Team || !Lawnf.InPcLandStatus(zombie.theStatus)) return;

        hitInRow = true;
        HitEffect(zombie);
        hitCount++;
        GameAPP.PlaySound(Random.Range((int)SoundType.BowlingImpact, (int)SoundType.BowlingImpact2 + 1));
        ScreenShake.TriggerShake(0.02f);
        GetDirection(currentRow);
    }

    private void HitEffect(Zombie zombie)
    {
        var variant = (MixData.PlantType)thePlantType;
        var impact = zombie.shadow != null ? zombie.shadow.transform.position : zombie.transform.position;
        int hitDamage = (int)(damage * damageMultiplier);
        int hitNumber = hitCount + 1;

        switch (variant)
        {
            case MixData.PlantType.CherryNut:
                var blast = board.boardAction.CreateConfiguredCherryBlast(transform.position + Vector3.up * 0.5f,
                    currentRow, CherryBombType.Normal, (int)(1800f * damageMultiplier), (MixData.PlantType)(-1));
                if (blast != null) blast.Detonate();
                Spend();
                return;
            case MixData.PlantType.DoomNut:
                board.boardAction.CreateDoomProjectileBlast(zombie.GetColumn(), currentRow, (int)(900f * damageMultiplier),
                    (MixData.PlantType)(-1), showParticle: true);
                Spend();
                return;
            case MixData.PlantType.FireNut:
                zombie.TakeSourcedDamage(DamageType.NormalAll, hitDamage, (MixData.PlantType)(-1));
                zombie.JalaedExplode();
                if (hitNumber == 4)
                    board.boardAction.CreateFireLine(currentRow, (int)(1800f * damageMultiplier), shake: true);
                return;
            case MixData.PlantType.HypnoNut:
                zombie.TakeSourcedDamage(DamageType.NormalAll, hitDamage, (MixData.PlantType)(-1));
                if (GameAPP.zombiePrefab[zombie.theZombieType] != null)
                {
                    var copy = CreateZombie.Instance?.SetZombieWithMindControl(0, currentRow, zombie.theZombieType, impact.x);
                    if (copy != null && copy.TryGetComponent<Zombie>(out var ally))
                        Lawnf.SetZombieHealth(ally, 0.5f);
                }
                return;
            case MixData.PlantType.IceNut:
                zombie.TakeSourcedDamage(DamageType.Normal, hitDamage, (MixData.PlantType)(-1));
                zombie.SetFreeze(3f * hitCount + 4f);
                if (hitNumber == 4) board.boardAction.CreateFreeze(transform.position, 4f);
                return;
            case MixData.PlantType.PortalNut:
                zombie.TakeSourcedDamage(DamageType.Normal, hitDamage, (MixData.PlantType)(-1));
                ParticleManager.Instance?.SetParticle(11, impact + Vector3.up * 0.5f, currentRow);
                float exitX = RightBoundary + 0.5f;
                zombie.AdjustPosition(new Vector3(exitX, LaneY(currentRow, exitX), 0f));
                return;
            case MixData.PlantType.SquashNut:
                zombie.TakeSourcedDamage(DamageType.Normal, hitDamage, (MixData.PlantType)(-1));
                for (int i = 0; i < hitNumber; i++)
                {
                    Vector3 origin = transform.position + Vector3.up * 0.5f;
                    Port41BulletHelper.SpawnBullet(origin.x, origin.y, currentRow, (int)CreateBullet.BulletType.Squash,
                        0, (int)(100f * damageMultiplier));
                }
                GameAPP.PlaySound(Random.Range(72, 74));
                if (hitNumber == 4)
                    CreatePlant.Instance?.SetPlant(zombie.GetColumn(), currentRow, 13, isFreeSet: true);
                return;
            case MixData.PlantType.NutChomper when hitNumber == 2:
                GameAPP.PlaySound(49);
                zombie.Die(2);
                return;
            case MixData.PlantType.NutChomper:
                zombie.TakeSourcedDamage(DamageType.Normal, hitDamage, (MixData.PlantType)(-1));
                return;
            case MixData.PlantType.CaltropNut when !(zombie is DriverZombie):
                zombie.TakeSourcedDamage(DamageType.NormalAll, hitDamage, (MixData.PlantType)(-1));
                return;
            case MixData.PlantType.CaltropNut when zombie is DriverZombie driver:
                driver.KillByCaltrop();
                GameAPP.PlaySound(77);
                return;
            case MixData.PlantType.ObsidianWallNut:
                zombie.TakeSourcedDamage(DamageType.NormalAll, hitDamage, variant);
                if (zombie is DriverZombie obsidianTarget) obsidianTarget.KillByCaltrop();
                return;
            case MixData.PlantType.SunNut:
                for (int i = 0; i < hitNumber; i++)
                    CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, transform.position);
                break;
        }

        zombie.TakeSourcedDamage(DamageType.Normal, hitDamage, variant);
    }

    private void Spend()
    {
        spent = true;
        if (TryGetComponent<Collider2D>(out var hitbox)) hitbox.enabled = false;
        Destroy(gameObject);
    }

    private float RightBoundary
    {
        get
        {
            int lastColumn = board.columnNum - 1;
            float lastX = board.SceneLayout?.WorldX(lastColumn) ?? (-4.8f + lastColumn * 1.35f);
            return lastX + 2.35f;
        }
    }

    private float LaneY(int row, float x) =>
        board.SceneLayout?.HeightAtX(row, x) ?? 2.3f - row * (board.roadNum == 6 ? 1.45f : 1.67f);

    private void GetDirection(int row)
    {
        if (board.roadNum <= 1) direction = LoonDirection.Right;
        else if (row == 0) direction = LoonDirection.Down;
        else if (row == board.roadNum - 1) direction = LoonDirection.Up;
        else if (direction == LoonDirection.Right)
            direction = (LoonDirection)Random.Range(1, 3);
        else
            direction = direction == LoonDirection.Up ? LoonDirection.Down : LoonDirection.Up;

        SetSortingRow(direction == LoonDirection.Up ? row - 1 : row);
    }

    private void OnAnimatorMove()
    {
        if (spent || board == null || animator == null || GameAPP.theGameStatus != 0) return;
        var position = transform.position;
        if (position.x > RightBoundary)
        {
            Spend();
            return;
        }

        float delta = animator.deltaPosition.x;
        float previousX = position.x;
        position.x += delta;
        if (direction == LoonDirection.Up)
        {
            if (currentRow == 0) direction = LoonDirection.Down;
            else
            {
                position.x += delta;
                position.y += delta;
            }
        }
        else if (direction == LoonDirection.Down)
        {
            if (currentRow == board.roadNum - 1) direction = LoonDirection.Up;
            else
            {
                position.x += delta;
                position.y -= delta;
            }
        }

        position.y += LaneY(currentRow, position.x) - LaneY(currentRow, previousX);
        transform.position = position;
        float tolerance = 0.1f * Mathf.Max(1f, Time.timeScale);
        for (int row = 0; row < board.roadNum; row++)
        {
            if (Mathf.Abs(LaneY(row, position.x) - position.y) >= tolerance) continue;
            SetRow(row);
            break;
        }
    }
}
