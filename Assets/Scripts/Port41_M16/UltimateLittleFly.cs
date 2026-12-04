using System.Collections.Generic;
using UnityEngine;

public class UltimateLittleFly : LittleFly
{
    private LayerMask layerMask;
    private readonly HashSet<Zombie> rayTargets = new HashSet<Zombie>();
    public bool small;

    protected override void AnimShoot()
    {
        Vector3 origin = shoot != null ? shoot.transform.position : transform.position;
        int lane = CheckZombie(target) ? target.theZombieRow : -1;
        rayTargets.Clear();
        Physics2D.SyncTransforms();
        var hits = Physics2D.RaycastAll(origin, new Vector2(.9f, -.4f), Mathf.Infinity, layerMask);
        foreach (var h in hits)
        {
            if (!BulletHitFilter.TryResolveZombie(h.collider, out var zombie) || !CheckZombie(zombie)
                || (lane >= 0 && zombie.theZombieRow != lane) || !rayTargets.Add(zombie))
                continue;
            if (!small || TypeMgr.IsAirborneZombie(zombie)) AttackZombie(zombie);
        }
        if (rayTargets.Count > 0) GameAPP.PlaySound(30);
        rayTargets.Clear();
    }
    private void AttackZombie(Zombie zombie)
    {
        if (!CheckZombie(zombie)) return;
        int damage = parentPlant != null ? parentPlant.attackDamage : 200;
        zombie.TakeSourcedDamage(DamageType.NormalAll, damage, fromType);
        if (zombie.Alive && Lawnf.TravelUltimate(UltiBuff.镭射激光))
            zombie.ModifyArmor(ArmorBonus.UlimatePumpkin, -200f);
    }
    protected override void Awake()
    {
        base.Awake();
        layerMask = LayerMask.GetMask("Zombie");
    }
    protected bool CheckZombie(Zombie zombie)
    {
        return zombie != null && zombie.Alive && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance &&
            (parentPlant == null || zombie.board == parentPlant.board) &&
            (TypeMgr.IsAirborneZombie(zombie) || Lawnf.InPcLandStatus(zombie.theStatus));
    }
    private Zombie GetFlyingZombie()
    {
        Zombie best = null;
        float bestDist = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(parentPlant != null ? parentPlant.board : Board.Instance))
        {
            if (!CheckZombie(z) || !TypeMgr.IsAirborneZombie(z)) continue;
            float d = (z.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = z; }
        }
        return best;
    }
    protected override Zombie GetZombie()
    {
        var flying = GetFlyingZombie();
        if (flying != null) return flying;
        Zombie best = null;
        float bestDist = float.MaxValue;
        foreach (var z in Lawnf.GetAllZombies(parentPlant != null ? parentPlant.board : Board.Instance))
        {
            if (!CheckZombie(z)) continue;
            float d = (z.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = z; }
        }
        return best ?? base.GetZombie();
    }
    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0) return;

        if (target != null)
        {
            if (target.TryGetComponent<Collider2D>(out var col) && CheckZombie(target))
            {
                FollowingTarget(new Vector3(col.bounds.center.x - col.bounds.extents.y, col.bounds.center.y, 0f));
                if (shoot != null)
                    shoot.transform.SetPositionAndRotation(new Vector3(transform.position.x, transform.position.y - 0.15f, 0f), Quaternion.identity);
                if (onTarget) ShootUpdate();
                return;
            }
            target = null;
        }

        target = GetZombie();
        onTarget = false;
        if (target == null && parentPlant != null)
        {
            float guardX = parentPlant.thePlantColumn * 1.35f - 1.5f;
            if (transform.position.x > guardX)
            {
                Vector3 anchor = parentPlant.shadow != null ? parentPlant.shadow.transform.position : parentPlant.transform.position;
                Vector3 dest = new Vector3(anchor.x + positionOffset - 0.5f, anchor.y + 0.85f, transform.position.z);
                float spd = moveSpeed > 0f ? moveSpeed : 5f;
                float rotSpd = rotationSpeed > 0f ? rotationSpeed : 6f;
                Vector3 nextPos = Vector3.MoveTowards(transform.position, dest, spd * Time.deltaTime);
                Quaternion nextRot = Quaternion.Slerp(transform.rotation, Quaternion.identity, rotSpd * Time.deltaTime);
                transform.SetPositionAndRotation(nextPos, nextRot);
            }
        }
        if (shoot != null)
            shoot.transform.SetPositionAndRotation(new Vector3(transform.position.x, transform.position.y - 0.15f, 0f), Quaternion.identity);
        if (onTarget) ShootUpdate();
    }
}
