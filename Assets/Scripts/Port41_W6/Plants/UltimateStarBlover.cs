using System.Collections.Generic;

public class UltimateStarBlover : StarBlover
{
    public float accTimer = 1.5f;
    private readonly HashSet<int> starTypes = new HashSet<int>();

    protected override float AccelerateTime => accTimer;
    protected override float ReleaseSpeedMultiplier => 2f;
    protected override void OnStarReleased() { }

    protected override void SetAccelerateTime()
    {
        maxBullets = (this.GetShootingLevel() + 2) * 30;
        if (Lawnf.TravelUltimate(8)) maxBullets *= 2;
        if (HasStarPumpkin()) maxBullets *= 4;
    }

    protected override void AddDamage(Bullet_star star)
    {
        float multiplier = Lawnf.TravelUltimate(9) ? 2f : 1.5f;
        float bonus = 0f;
        starTypes.Clear();
        foreach (Bullet_star captured in starBullets)
            if (captured != null && starTypes.Add(captured.theBulletType))
                bonus += captured.theBulletType == 199 ? 0.4f : 0.1f;
        accTimer = 1.5f / (1f + bonus);
        star.Damage = (int)(star.Damage * (multiplier + bonus));
    }
}
