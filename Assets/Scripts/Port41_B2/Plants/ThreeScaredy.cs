using System.Collections.Generic;
using UnityEngine;

public class ThreeScaredy : ThreePeater
{
    public float SpeedPerShot = .05f;
    public float MaxSpeedBonus = 1.5f;
    public int BurstVolleyCount = 20;
    public float BurstInterval = .04f;

    private readonly HashSet<Zombie> nearby = new HashSet<Zombie>();
    private int scaredHeadCount;
    private int volleysLeft;
    private float burstTimer;
    private float speedBonus;
    private Vector3 burstOrigin;
    public bool IsScared => scaredHeadCount > 0;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override void OnFixedUpdate()
    {
        int count = CountNearZombies();
        anim.SetBool("LowerScared", count >= 1);
        anim.SetBool("UpperScared", count >= 2);
        anim.SetBool("NearZombie", count >= 3);
        if (count == 3 && scaredHeadCount < 3)
        {
            speedBonus = 0f;
            this.ModifySpeed((PlantSpeedAdder)4, 0f);
            anim.ResetTrigger("shoot");
            burstOrigin = transform.InverseTransformPoint(shoot.position);
            volleysLeft = BurstVolleyCount;
            burstTimer = 0f;
        }
        scaredHeadCount = count;
        if (volleysLeft <= 0) return;
        burstTimer -= Time.fixedDeltaTime;
        if (burstTimer > 0f) return;
        Vector3 origin = transform.TransformPoint(burstOrigin);
        CreatePea(origin, thePlantRow);
        CreatePea(origin, Mathf.Max(0, thePlantRow - 1));
        CreatePea(origin, Mathf.Min(board.roadNum - 1, thePlantRow + 1));
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        volleysLeft--;
        burstTimer += BurstInterval;
    }

    private int CountNearZombies()
    {
        if (board == null || shadow == null) return 0;
        foreach (var p in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (p.thePlantType == 1200) return 0;
        nearby.Clear();
        foreach (var collider in Physics2D.OverlapBoxAll((Vector2)shadow.transform.position + Vector2.up * .5f,
                     new Vector2(2.5f, 2.5f), 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var z) || z.isMindControlled || z.beforeDying
                || z.IsAwaitingVisibleEntrance || z.theHealth <= 0) continue;
            nearby.Add(z);
            if (nearby.Count == 3) break;
        }
        return nearby.Count;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        foreach (var unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var z) || !SearchUniqueZombie(z)) continue;
            int offset = z.theZombieRow - thePlantRow;
            if (offset != 0 && !(offset == 1 && scaredHeadCount < 1) && !(offset == -1 && scaredHeadCount < 2)) continue;
            float x = z.shadow.transform.position.x;
            if (x > shadow.transform.position.x && x < CreateZombie.GetDefaultEntranceX(board)) return unit;
        }
        return null;
    }

    protected override bool Shootable() => scaredHeadCount < 3 && volleysLeft == 0 && base.Shootable();

    protected override void PlantShootUpdate()
    {
        if (anim == null || anim.IsInTransition(0) || !anim.GetCurrentAnimatorStateInfo(0).IsName("idle")) return;
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown >= 0f || !Shootable()) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
        anim.SetFloat("ShootSpeed", Mathf.Max(.01f, thePlantSpeed));
        anim.SetTrigger("shoot");
    }

    protected override Bullet Shoot1()
    {
        if (!this.IsPlantActive() || scaredHeadCount >= 3 || volleysLeft > 0) return null;
        speedBonus = Mathf.Min(MaxSpeedBonus, speedBonus + SpeedPerShot);
        this.ModifySpeed((PlantSpeedAdder)4, speedBonus);
        var center = CreatePea(shoot.position, thePlantRow);
        if (scaredHeadCount < 1) CreatePea(shoot.position, Mathf.Min(thePlantRow + 1, board.roadNum - 1));
        if (scaredHeadCount < 2) CreatePea(shoot.position, Mathf.Max(thePlantRow - 1, 0));
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return center;
    }

    private Bullet CreatePea(Vector3 origin, int row)
    {
        var go = CreateBullet.Instance.SetBullet(origin.x + .1f, origin.y, row, GetBulletType(), row == thePlantRow ? 0 : row < thePlantRow ? 4 : 5);
        if (go == null || !go.TryGetComponent<Bullet>(out var shot)) return null;
        shot.Damage = attackDamage;
        shot.fromType = (MixData.PlantType)thePlantType;
        shot.parentPlant = gameObject;
        return shot;
    }
}
