using PlantType = MixData.PlantType;
using System.Collections.Generic;
using UnityEngine;

public class Present : Plant
{
	public bool buff;

	public int minCost;

	public bool ulti;
	private readonly int basePlantNum = 19;

	private bool opened;

	protected override void Start()
	{
		base.Start();
		anim.Play("idle");
	}

	public void AnimEvent()
	{
		var owner = board;
		if (opened || owner == null || thePlantHealth <= 0)
			return;

		opened = true;
		Vector3 position = shadow != null ? shadow.transform.position : transform.position;
		ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position + Vector3.up * 0.5f, owner.VisualRow(thePlantRow));
		Die();
		ResolvePresent(owner, position);
	}

	protected virtual void ResolvePresent(Board owner, Vector3 position)
	{
		if (owner.isEveStarted)
		{
			owner.SetEvePlants(thePlantColumn, thePlantRow);
		}
		else
		{
			RandomPlant(owner, position);
		}
	}

	private void RandomPlant(Board owner, Vector3 position)
	{
		var factory = owner.createPlant;
		if (factory == null)
			return;

		var candidates = new List<int>(basePlantNum);
		for (int seed = 0; seed < basePlantNum; seed++)
		{
			if (GameAPP.plantPrefab[seed] != null && !factory.IsWaterPlant(seed))
				candidates.Add(seed);
		}

		bool hasMainPlant = false;
		foreach (GameObject unit in owner.plantArray)
		{
			if (unit == null || !unit.TryGetComponent<Plant>(out var occupant)
				|| occupant.thePlantRow != thePlantRow || occupant.thePlantColumn != thePlantColumn
				|| occupant.isLily || occupant.isPot || occupant.isPumpkin || occupant.isFly)
				continue;

			hasMainPlant = true;
			candidates.RemoveAll(seed => !MixData.TryGetMix(occupant.thePlantType, seed, out _));
		}
		if (!hasMainPlant)
		{
			if (LuckyBlover.TryConsumeLuck(owner) && DropLuckyCard(owner, position))
				return;

			if (GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 39)
			{
				SuperRandomPlant();
				return;
			}
		}

		if (candidates.Count > 0)
		{
			int seed = candidates[Random.Range(0, candidates.Count)];
			if (seed == 6)
			{
				factory.SetPlant(thePlantColumn, thePlantRow, seed);
				factory.SetPlant(thePlantColumn, thePlantRow, seed);
			}
			if (factory.SetPlant(thePlantColumn, thePlantRow, seed) != null)
				return;
		}
		Lawnf.SetDroppedCard(position, PlantType.Present);
	}

	private bool DropLuckyCard(Board owner, Vector3 position)
	{
		bool ultimate = owner.boardTag.isSuperRandom;
		var candidates = GameAPP.plantPrefab.GetRegisteredIds();
		candidates.RemoveAll(id => !(ultimate ? Lawnf.IsUltiPlant(id) : Lawnf.IsSuperPlant(id))
			|| GameAPP.plantPrefab[id] == null);
		if (candidates.Count == 0)
			return false;

		int seed = candidates[Random.Range(0, candidates.Count)];
		return Lawnf.SetDroppedCard(position, (PlantType)seed) != null;
	}

	public void SuperRandomPlant()
	{
		List<int> candidates = GameAPP.plantPrefab.GetRegisteredIds();
		int theSeedType = -1;
		while (candidates.Count > 0)
		{
			int index = Random.Range(0, candidates.Count);
			int id = candidates[index];
			if (!CreatePlant.Instance.IsWaterPlant(id) && GameAPP.plantPrefab[id] != null)
			{
				theSeedType = id;
				break;
			}
			candidates.RemoveAt(index);
		}
		if (theSeedType < 0)
		{
			for (int i = 0; i < 4; i++)
			{
				CreateCoin.Instance.SetCoin(0, 0, 0, 0, base.transform.position);
			}
			return;
		}
		if (CreatePlant.Instance.IsPuff(theSeedType))
		{
			CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, theSeedType);
			CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, theSeedType);
		}
		if (CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, theSeedType, null, default(Vector2), isFreeSet: true) == null)
		{
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, base.transform.position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, base.transform.position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, base.transform.position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, base.transform.position);
		}
	}

    private List<PlantType> GetPlants()
    {
        var all = Lawnf.GetAllPlantTypes();
        all.RemoveAll(pt => (int)pt < 0 || TypeMgr.IsWaterPlant(pt));
        return all;
    }

    public static List<PlantType> GetPlantTypes()
    {
        var result = new List<PlantType>();
        if (GameAPP.plantPrefab != null)
        {
            foreach (int id in GameAPP.plantPrefab.GetRegisteredIds())
                result.Add((PlantType)id);
        }
        result.RemoveAll(pt => (int)pt < 0);
        return result;
    }

    private Plant HappyRandomPlant()
    {
        if (board == null || CreatePlant.Instance == null) return null;
        var candidates = GetPlants();
        if (candidates.Count == 0) return null;
        PlantType picked = candidates[Random.Range(0, candidates.Count)];
        int level = Random.Range(0, 3);
        var box = board.gridSystem != null ? board.gridSystem.GetBoxType(thePlantColumn, thePlantRow) : BoxType.Grass;
        if (box == BoxType.Water && board.gridSystem != null && !board.gridSystem.HasLily(thePlantColumn, thePlantRow))
            CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, 12);
        GameObject go = CreatePlant.Instance.SetPlant(thePlantColumn, thePlantRow, (int)picked);
        if (go == null)
        {
            Lawnf.SetDroppedCard(transform.position, picked);
            return null;
        }
        Plant planted = go.GetComponent<Plant>();
        if (planted != null) SetLevelPlant(thePlantColumn, thePlantRow, picked, level);
        if (InGameText.Instance != null) InGameText.Instance.EnableText(picked.ToString(), 2f);
        return planted;
    }

    private bool SetLevelPlant(int theColumn, int theRow, PlantType theSeedType, int level)
    {
        if (CreatePlant.Instance == null) return false;
        GameObject go = CreatePlant.Instance.SetPlant(theColumn, theRow, (int)theSeedType);
        if (go == null) return false;
        if (go.TryGetComponent<Plant>(out var p))
        {
            p.Upgrade(level, true);
            return true;
        }
        return false;
    }
}
