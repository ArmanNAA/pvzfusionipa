using UnityEngine;

public class DancePolevaulterZombie : PolevaulterZombie
{
	public override void JumpOver()
	{
		bool wasJumping = polevaulterStatus == (int)PolStatus.jump && theStatus == 3;
		base.JumpOver();
		if (!wasJumping || shadow == null || board == null || CreateZombie.Instance == null)
		{
			return;
		}

		float x = shadow.transform.position.x;
		SpawnDancer(theZombieRow, x + 1.5f);
		SpawnDancer(theZombieRow, x - 1.5f);
		if (Lawnf.EveBalaced())
		{
			return;
		}

		int column = Lawnf.GetColumnFromX(x);
		if (theZombieRow > 0 && board.GetBoxType(column, theZombieRow - 1) != BoxType.Water)
		{
			SpawnDancer(theZombieRow - 1, x);
		}
		if (theZombieRow < board.roadNum - 1 && board.GetBoxType(column, theZombieRow + 1) != BoxType.Water)
		{
			SpawnDancer(theZombieRow + 1, x);
		}
	}

	private void SpawnDancer(int row, float x) => SetZombie(row, 7, x);

	protected virtual void SetZombie(int row, int zombieType, float x)
	{
		if (board.isTowerDefense)
		{
			row = theZombieRow;
			x = shadow.transform.position.x;
		}

		GameObject dancer = CreateZombie.Instance.SpawnCombatZombie(row, zombieType, x, isMindControlled);
		if (dancer == null || !dancer.TryGetComponent<Zombie>(out var recruit))
		{
			return;
		}

		if (!isMindControlled && theZombieType == 217)
		{
			board.SetHealthInTravel(recruit);
		}
		Vector2 position = recruit.Position + Vector2.up * 0.5f;
		if (ParticleManager.Instance != null)
		{
			ParticleManager.Instance.SetParticle(11, position, row);
		}
		else if (GameAPP.particlePrefab[11] != null)
		{
			Instantiate(GameAPP.particlePrefab[11], position, Quaternion.identity, board.transform);
		}
	}

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null) return;
        if (arm.TryGetComponent<Renderer>(out var rend)) rend.enabled = false;
        if (arm.transform.childCount > 0) arm.transform.GetChild(0).gameObject.SetActive(true);
    }
}
