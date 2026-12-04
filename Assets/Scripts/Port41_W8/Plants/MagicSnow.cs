using UnityEngine;

public class MagicSnow : Shooter
{
    public GameObject weakSign;
    public GameObject strongSign;

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (weakSign != null) weakSign.SetActive(Lawnf.TravelAdvanced(1021) || Lawnf.TravelAdvanced(1022));
        if (strongSign != null) strongSign.SetActive(Lawnf.TravelAdvanced(1022));
    }

    protected override int GetBulletType() => 97;

    protected override Bullet Shoot1()
    {
        var shot = base.Shoot1();
        if (shot == null) return null;
        bool strong = strongSign != null && strongSign.activeSelf;
        bool weak = weakSign != null && weakSign.activeSelf;
        shot.Damage = attackDamage * (strong ? 10 : weak ? 6 : 1);
        if (shot is Bullet_extremeSnowPea snow)
        {
            int chill = strong ? 8 : weak ? 6 : 4;
            snow.MagicSnowChill = strong && Lawnf.TravelAdvanced(44) ? chill * 3 : chill;
        }
        return shot;
    }
}
