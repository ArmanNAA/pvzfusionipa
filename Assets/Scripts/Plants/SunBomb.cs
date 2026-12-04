public class SunBomb : Plant
{
	private bool detonated;

	protected override void Start()
	{
		base.Start();
		anim.Play("Bomb");
	}

	public void Bomb()
	{
		if (detonated || board == null) return;
		detonated = true;
		CherryBomb.Detonate(this, CherryBombType.Sun);
		Die();
	}

	public override void Crashed()
	{
		if (!uncrashable) OnCrash();
	}

	public void PlaySoundStart()
	{
		GameAPP.PlaySound(39);
	}

	public override bool OnCrash()
	{
		if (board == null) return false;
		Bomb();
		return true;
	}
}
