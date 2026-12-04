using UnityEngine;

public class Blover : Plant
{
    private bool _blown;

    protected override void Start()
    {
        base.Start();
        if (anim != null)
        {
            anim.SetTrigger("blow");
        }
        Invoke("AnimBlow", 0.9f);
    }

    public virtual void AnimBlow()
    {
        if (_blown)
        {
            return;
        }
        _blown = true;
        GameAPP.PlaySound((int)SoundType.Blover, 0.5f, 1f);
        BlowZombie();
        Invoke("DelayDie", 1.1f);
    }

    public void DelayDie()
    {
        Die();
    }

    public static void BlowAllAirborne()
    {
        BlowAirborne(Board.Instance);
    }

    private static void BlowAirborne(Board sourceBoard)
    {
        if (sourceBoard == null) return;

        foreach (var zombie in Lawnf.GetAllZombies(sourceBoard))
        {
            if (zombie.theStatus != (int)ZombieStatus.Dying && !zombie.isMindControlled
                && zombie.theZombieType != (int)ZombieType.IronBalloonZombie
                && Port41ContentBootstrap.IsAirborneZombie(zombie))
            {
                zombie.TakeDamage((int)DamageType.Explode, 9999);
            }
        }
    }

    protected virtual void BlowZombie()
    {
        BlowAirborne(board);
    }
}
