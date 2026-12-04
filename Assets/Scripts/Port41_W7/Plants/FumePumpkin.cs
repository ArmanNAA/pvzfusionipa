using UnityEngine;

public class FumePumpkin : Pumpkin
{

    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()) PlantShootUpdate();
    }

    protected override GameObject SearchZombie()
    {
        foreach (Zombie target in Lawnf.GetAllZombies(board))
            if (IsFumeTarget(target)) return target.gameObject;
        return null;
    }

    private bool IsFumeTarget(Zombie target) => target != null && target.Column == thePlantColumn
        && Mathf.Abs(target.theZombieRow - thePlantRow) <= 3 && SearchUniqueZombie(target);

    public void AnimPreShoot()
    {
        GameAPP.PlaySound(58);
        if (ParticleManager.Instance == null) return;
        foreach (Transform muzzle in new[] { shoot, shoot2 })
        {
            if (muzzle == null) continue;
            var particle = ParticleManager.Instance.SetParticle(130, muzzle.position);
            if (particle != null) particle.transform.rotation = Quaternion.Euler(0f, 0f, muzzle == shoot ? 90f : -90f);
        }
    }

    public void AnimShoot()
    {
        bool hit = false;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (!IsFumeTarget(target)) continue;
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3));
    }
}
