using UnityEngine;

public class LanternFume : Shooter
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
        if (lanternShine == null) return;
        var emission = lanternShine.emission;
        emission.enabled = this.GetLightLevel() > 1;
    }

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        Vector2 muzzle = shoot != null ? shoot.position : transform.position;
        LaserBullet.DrawPlantBeam(board, thePlantRow, muzzle, 20f, .3f);
        int light = this.GetLightLevel();
        float falloff = light > 2 ? 10f : 5f;
        foreach (var target in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (!SearchUniqueZombie(target) || !Lawnf.InPcLandStatus(target.theStatus)
                || target.shadow.transform.position.x <= shadow.transform.position.x) continue;
            float rangeBonus = 8f * Mathf.Clamp01(1f - (target.Column - thePlantColumn) / falloff);
            int damage = (int)((1f + rangeBonus) * attackDamage + light * attackDamage / 2);
            target.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
        }
        GameAPP.PlaySound(80, 1f, 2f);
        return null;
    }
}
