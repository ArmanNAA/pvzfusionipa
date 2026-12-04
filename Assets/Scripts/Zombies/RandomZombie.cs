using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public class RandomZombie : ConeZombie
{
	private static readonly int[] EvePool =
	{
		0, 1, 2, 4, 3, 8, 5, 15, 9, 109, 100, 101, 103, 106, 111, 21, 24, 30,
		58, 59, 17, 61, 20, 14, 16, 18, 27, 33, 32, 35, 36, 38, 39, 40, 31,
		121, 68, 66, 72
	};

	public bool buff;
	private bool hasRolledReplacement;

	protected override int FirstArmorTakeDamage(int damage)
	{
		base.FirstArmorTakeDamage(damage);
		return 0;
	}

	protected override void BodyTakeDamage(int damage)
	{
		// Head loss opens an intact box even when the hit bypassed its helmet.
		if (!hasRolledReplacement && theStatus != 1 && theHealth - damage < theMaxHealth / 3)
		{
			FirstArmorFall();
			return;
		}
		base.BodyTakeDamage(damage);
	}

	protected override void FirstArmorFall()
	{
		if (hasRolledReplacement || theStatus == 1 || board == null)
			return;

		hasRolledReplacement = true;
		Vector3 position = shadow != null ? shadow.transform.position : transform.position;
		if (!TryAwardBuff())
		{
			var replacement = SetRandomZombie(position);
			if (replacement != null && replacement.TryGetComponent<Zombie>(out var zombie))
			{
				if (!zombie.isMindControlled)
					board.boardEntity?.AddWaveZombie(board.theWave, zombie);
				RandomEvent(zombie);
			}
		}
		ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position + Vector3.up, board.VisualRow(theZombieRow));
		Die(2);
	}

	private bool TryAwardBuff()
	{
		if (!board.boardTag.isSuperRandom || (!buff && (Random.Range(0, 50) != 0
			|| board.lastRandomBuffTime != 0f || board.isIZ || board.boardTag.isIZ || isMindControlled)))
			return false;

		var travel = TravelMgr.Instance;
		if (travel == null) return false;
		var pool = new List<object>();
		foreach (var advanced in travel.GetAdvancedBuffPool()) pool.Add(advanced);
		foreach (UltiBuff ultimate in System.Enum.GetValues(typeof(UltiBuff)).Cast<UltiBuff>().Distinct())
			if (!travel.HasUltiBuff((int)ultimate)) pool.Add(ultimate);
		if (pool.Count == 0) return false;

		var selected = pool[Random.Range(0, pool.Count)];
		if (selected is UltiBuff ulti) travel.GetUltiBuff(ulti);
		else travel.GetNormalBuff((AdvBuff)selected);
		InGameText.Instance?.EnableText(travel.GetText(selected), 10f);
		board.lastRandomBuffTime = board.boardTag.isUltimateSuperRandom ? 10f : 30f;
		return true;
	}

	protected virtual GameObject SetRandomZombie(Vector3 pos)
	{
		if (board.isEveStarted)
			return GetEveZombie(pos);

		int id = RollReplacementType();
		if (id < 0 || board.createZombie == null) return null;
		return board.createZombie.SpawnCombatZombie(theZombieRow, id, pos.x, isMindControlled, fromBlindBox: true);
	}

	protected virtual GameObject GetEveZombie(Vector3 pos)
	{
		int id = PickReadyType(new List<int>(EvePool), matchTerrain: false);
		if (id < 0 || board.createZombie == null) return null;
		var unit = board.createZombie.SpawnCombatZombie(theZombieRow, id, pos.x, isMindControlled, fromBlindBox: true);
		if (id == 68 && unit != null && unit.TryGetComponent<Zombie>(out var z))
		{
			z.theMaxHealth /= 2;
			z.theHealth = (int)z.theHealth / 2;
		}
		return unit;
	}

	protected virtual int RollReplacementType()
	{
		if (board.isEveStarted)
			return PickReadyType(new List<int>(EvePool), matchTerrain: false);

		List<int> candidates;
		if (GameAPP.theBoardType == (int)LevelType.StarAdvanture &&
			AdvantureConfig.TryGetRandomZombieTypes((AdvantureLevel)GameAPP.theBoardLevel, out var adventureTypes))
		{
			candidates = adventureTypes.ConvertAll(type => (int)type);
		}
		else
		{
			candidates = GameAPP.zombiePrefab.GetRegisteredIds();
			candidates.RemoveAll(id => TypeMgr.BannedInRandomZombies((ZombieType)id)
				|| TypeMgr.UltimateZombie((ZombieType)id)
				|| (isMindControlled && TypeMgr.UselessHypnoZombie((ZombieType)id)));
		}
		int rolled = PickReadyType(candidates, matchTerrain: true);
		return rolled < 0 && GameAPP.zombiePrefab[0] != null ? 0 : rolled;
	}

	protected int PickReadyType(List<int> candidates, bool matchTerrain)
	{
		bool water = matchTerrain && board.GetBoxType(Column, theZombieRow) == BoxType.Water;
		candidates.RemoveAll(id => (matchTerrain && water != TypeMgr.WaterZombie((ZombieType)id))
			|| GameAPP.zombiePrefab[id] == null);
		return candidates.Count == 0 ? -1 : candidates[Random.Range(0, candidates.Count)];
	}

	protected virtual void RandomEvent(Zombie zombie)
	{
		int roll = Random.Range(1, 7);
		if (board.isEveStarted) roll = Random.Range(1, 6);
		Lawnf.SetZombieHealth(zombie, roll / 5f);
	}

	protected override void FirstArmorBroken()
	{
		if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
		{
			theFirstArmorBroken = 1;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[12];
		}
		if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
		{
			theFirstArmorBroken = 2;
			theFirstArmor.GetComponent<SpriteRenderer>().sprite = GameAPP.spritePrefab[13];
		}
	}
}
