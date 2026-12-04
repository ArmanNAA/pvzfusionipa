using System.Collections.Generic;
using UnityEngine;

public class PuffChomper : Plant
{
    public bool startJump;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (startJump || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        foreach (var hit in HitsAhead(1.5f))
        {
            if (!IsTarget(hit, out _)) continue;
            startJump = true;
            RemoveFromList();
            anim.Play("jump");
            return;
        }
    }

    private Collider2D[] HitsAhead(float distance)
    {
        Vector2 center = (Vector2)shadow.transform.position + new Vector2(distance * 0.5f, 0.5f);
        return Physics2D.OverlapBoxAll(center, new Vector2(distance, 2f), 0f, zombieLayer);
    }

    private bool IsTarget(Collider2D hit, out Zombie target) =>
        BulletHitFilter.TryResolveZombie(hit, out target) && target.theZombieRow == thePlantRow
        && !target.isMindControlled && !target.IsAwaitingVisibleEntrance && Lawnf.InPcLandStatus(target.theStatus);

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || this.GetPlantStatus() != PlantStatus.Raised) return;
        transform.position += Vector3.right * Time.deltaTime;
        Vector3 foot = shadow.transform.position;
        var layout = board.SceneLayout;
        float y = layout != null ? layout.HeightAtX(thePlantRow, foot.x) : Mouse.Instance.GetLandY(foot.x, thePlantRow);
        transform.position += Vector3.up * (y - foot.y);
        thePlantColumn = layout?.NearestColumn(foot.x) ?? Lawnf.GetColumnFromX(foot.x);
        if (layout != null && foot.x > layout.WorldX(layout.Columns) + layout.ColumnWidth * 0.5f)
            Die();
    }

    public void JumpStart() => this.SetPlantStatus(PlantStatus.Raised);

    public void JumpEnd()
    {
        this.SetPlantStatus(PlantStatus.Default);
        if (board == null) return;
        if (board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water)
        {
            ParticleManager.Instance?.SetParticle(32, shadow.transform.position, thePlantRow);
            GameAPP.PlaySound(75);
            Die();
            return;
        }
        GameAPP.PlaySound(49);
        var hitTargets = new HashSet<Zombie>();
        foreach (var hit in HitsAhead(1f))
        {
            if (!IsTarget(hit, out var target) || !hitTargets.Add(target)) continue;
            long current = (long)target.theHealth + target.theFirstArmorHealth;
            long maximum = (long)target.theMaxHealth + target.theFirstArmorMaxHealth;
            if ((current < maximum / 3 || target is ImpZombie) && !TypeMgr.IsGargantuar(target.theZombieType))
                target.Die(2);
            else
                target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
        }
    }

    public override void TakeDamage(int damage)
    {
        if (!startJump) base.TakeDamage(damage);
    }

    public override void Crashed() => TravelRoguePlant.HasCrushProtection(this);
}
