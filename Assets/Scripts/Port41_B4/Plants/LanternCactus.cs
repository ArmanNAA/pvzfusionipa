using UnityEngine;

public class LanternCactus : Cactus
{
    private ParticleSystem lanternShine;

    protected override void Awake()
    {
        base.Awake();
        lanternShine = transform.Find("LanternShine")?.GetComponent<ParticleSystem>();
    }

    protected override void Update()
    {
        base.Update();
        if (lanternShine != null)
        {
            var emission = lanternShine.emission;
            emission.enabled = this.GetLightLevel() > 1;
        }
    }

    public override GameObject Shoot1() => FireLanternSpike(false);
    public override GameObject Shoot2() => FireLanternSpike(true);

    private GameObject FireLanternSpike(bool airborne)
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        int light = this.GetLightLevel();
        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        if (light > 1)
        {
            LaserBullet.DrawPlantBeam(board, thePlantRow, position - Vector3.right * 0.5f, 20f, 0.3f);
            int damage = attackDamage * (light > 2 ? 2 : 1) * (airborne ? 3 : 1);
            foreach (Zombie target in Lawnf.GetAllZombies(board))
            {
                if (target == null || target.theZombieRow != thePlantRow || target.isMindControlled
                    || target.beforeDying || target.IsAwaitingVisibleEntrance || target.shadow.transform.position.x < shadow.transform.position.x)
                    continue;
                if (airborne ? target.theStatus == (int)ZombieStatus.Flying : Lawnf.InPcLandStatus(target.theStatus))
                    target.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
            }
            GameAPP.PlaySound(80, 1f, 2f);
            return null;
        }
        var shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, light == 1 ? 38 : 106,
            airborne ? (int)BulletMoveWay.Fly : (int)BulletMoveWay.MoveRight, attackDamage);
        if (shot != null && shot.TryGetComponent(out Bullet bullet))
        {
            bullet.fromType = (MixData.PlantType)thePlantType;
            if (light == 1 && bullet is Bullet_pierce piercing) piercing.maxDistinctHits = 3;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }
}
