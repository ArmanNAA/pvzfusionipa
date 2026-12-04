using System.Collections.Generic;
using UnityEngine;

public class ChomperScaredy : ScaredyShroom
{
    public GameObject stomach;

    protected override void Update()
    {
        base.Update();
        if (this.GetPlantStatus() == PlantStatus.Raised && attributeCountdown <= 0f)
        {
            this.SetPlantStatus(PlantStatus.Default);
            if (stomach != null) stomach.SetActive(false);
            anim.SetBool("NearZombie", false);
        }
    }

    public void AnimScared()
    {
        if (board == null || this.GetPlantStatus() != PlantStatus.Default) return;
        Vector2 center = shadow.transform.position + Vector3.up * 0.5f;
        var swallowed = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || !Lawnf.InPcLandStatus(target.theStatus)
                || target.IsAwaitingVisibleEntrance || TypeMgr.IsGargantuar(target.theZombieType)
                || !swallowed.Add(target))
                continue;
            ParticleManager.Instance?.SetParticle(156, hit.bounds.center, target.theZombieRow);
            target.Die(2);
            if (swallowed.Count == 3) break;
        }
        GameAPP.PlaySound(49);
        attributeCountdown = 40f;
        this.SetPlantStatus(PlantStatus.Raised);
        if (stomach != null) stomach.SetActive(true);
    }

    protected override Bullet Shoot1()
    {
        if (this.GetPlantStatus() == PlantStatus.Default) return base.Shoot1();
        if (board == null || CreateBullet.Instance == null) return null;
        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        var shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.ZombieBlock1, 1);
        if (shot == null || !shot.TryGetComponent(out Bullet bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(57);
        return bullet;
    }
}
