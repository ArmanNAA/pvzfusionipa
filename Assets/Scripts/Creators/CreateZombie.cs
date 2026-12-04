using UnityEngine;

public partial class CreateZombie : MonoBehaviour
{
	public static CreateZombie Instance;

	private void Awake()
	{
		Instance = this;
	}

	public GameObject SetZombie(int theX, int theRow, int theZombieType, float fX = 0f, bool isIdle = false)
	{
		return Spawn(theX, theRow, theZombieType, fX, isIdle, false, false, ignoreTerrain: false);
	}

	public GameObject SetZombie(int theX, int theRow, int theZombieType, float fX, bool isIdle, bool ignoreTerrain)
	{
		return Spawn(theX, theRow, theZombieType, fX, isIdle, false, false, ignoreTerrain: ignoreTerrain);
	}

	internal GameObject SpawnCombatZombie(int row, int zombieType, float spawnX, bool mindControlled, bool fromBlindBox = false)
	{
		return Spawn(0, row, zombieType, spawnX, idle: false, mindControlled: mindControlled, withEffect: false, explicitX: true, ignoreTerrain: false, fromBlindBox: fromBlindBox);
	}

	public GameObject SetZombieWithMindControl(int theX, int theRow, int theZombieType, float fX = 0f, bool withEffect = false)
	{
		return Spawn(theX, theRow, theZombieType, fX, false, true, withEffect, ignoreTerrain: false);
	}

	internal static bool CanSpawnOnWater(int id)
	{
		return id == 0 || id == 2 || id == 4 || id == 11 || id == 12 || id == 13
			|| id == 14 || id == 17 || id == 19 || id == 45 || id == 200
			|| TypeMgr.WaterZombie((ZombieType)id)
			|| TypeMgr.IsAirZombie((ZombieType)id)
			|| TypeConfiguration.ToWater.ContainsKey(id)
			|| TypeConfiguration.ToLand.ContainsKey(id)
			|| (id < 48 && Port41ContentBootstrap.TryGetZombieEntry(id, out var entry) && entry.isWater);
	}

	private GameObject Spawn(int x, int row, int id, float overrideX, bool idle, bool mindControlled, bool withEffect, bool explicitX = false, bool ignoreTerrain = false, bool fromBlindBox = false)
	{
		var board = GetComponent<Board>();
		if (board == null) board = Board.Instance;
		if (board == null || row < 0 || row >= board.roadNum || board.roadType == null || row >= board.roadType.Length)
		{
			Debug.LogWarning($"僵尸 {id} 无法生成在第 {row} 行，棋盘或行号无效");
			return null;
		}
		if (!ignoreTerrain)
		{
			int terrain = board.roadType[row];
			if (terrain == 1)
			{
				switch (id)
				{
				case 0: id = 11; break;
				case 2: id = 12; break;
				case 4: id = 13; break;
				default:
					if (TypeConfiguration.ToWater.TryGetValue(id, out int waterVariant) && GameAPP.zombiePrefab[waterVariant] != null)
						id = waterVariant;
					else if (!mindControlled && !board.isEveStarted && !CanSpawnOnWater(id))
						return null;
					break;
				}
			}
			else if (terrain == 5)
			{
				if (!TypeMgr.IsDriverZombie((ZombieType)id))
				{
					int duckVariant = (int)GetDuckZombie((ZombieType)id);
					if (GameAPP.zombiePrefab[duckVariant] != null) id = duckVariant;
				}
			}
			else
			{
				switch (id)
				{
				case 11: id = 0; break;
				case 12: id = 2; break;
				case 13: id = 4; break;
				default:
					if (TypeConfiguration.ToLand.TryGetValue(id, out int landVariant) && GameAPP.zombiePrefab[landVariant] != null)
						id = landVariant;
					else if (!mindControlled && !board.isEveStarted && !TypeConfiguration.ToLand.ContainsKey(id)
						&& (id == 14 || id == 17 || id == 19 || id == 200 || TypeMgr.WaterZombie((ZombieType)id)))
						return null;
					break;
				}
			}
		}
		bool defaultEntrance = !explicitX && !idle && !mindControlled && x == 0 && overrideX == 0f;
		float spawnX = explicitX || overrideX != 0f ? overrideX : (x != 0 ? x : GetDefaultEntranceX(board));
		var view = !idle && !mindControlled && IOSDisplayAdapter.UsesLetterbox ? Camera.main : null;
		bool wideEntrance = defaultEntrance && BoardViewportController.CanPan(view);
		if (defaultEntrance && view != null && view.orthographic && !wideEntrance)
		{
			float visibleRight = view.ViewportToWorldPoint(new Vector3(1f, 0.5f, view.nearClipPlane)).x;
			spawnX = Mathf.Min(spawnX, visibleRight - 0.4f);
		}
		float groundY = board.SceneLayout?.HeightAtX(row, spawnX)
			?? (2.3f - (board.roadNum == 5 ? 1.67f : 1.45f) * row);
		var position = new Vector3(spawnX, groundY + 0.1f, 1f);
		if (idle)
		{
			var preview = ZombiePreview.CreateLineup(id, board.transform);
			if (preview != null)
			{
				var foot = preview.transform.Find("Shadow");
				if (foot == null) foot = preview.transform;
				preview.transform.position += position - foot.position;
			}
			return preview;
		}
		GameObject prefab = GameAPP.zombiePrefab[id];
		if (prefab == null || !prefab.TryGetComponent<Zombie>(out var template))
		{
			Debug.LogWarning($"僵尸 {id} 缺少已登记的战斗预制体或根 Zombie 组件");
			return null;
		}
		var anchor = template.shadow == null ? prefab.transform.Find("Shadow") : template.shadow.transform;
		if (anchor == null || !anchor.IsChildOf(prefab.transform) || (mindControlled && prefab.GetComponent<Collider2D>() == null))
		{
			Debug.LogWarning($"僵尸 {id} 缺少 Shadow 定位点或魅惑碰撞体");
			return null;
		}

		var unit = Instantiate(prefab, new Vector3(11f, 0f, 0f), Quaternion.identity, board.transform);
		unit.name = prefab.name;
		// Keep optional imported placeholder parts from producing invalid bounds when the unit is rendered.
		foreach (var renderer in unit.GetComponentsInChildren<SpriteRenderer>(true))
		{
			if (renderer.sprite != null && !ZombiePreview.HasRenderableGeometry(renderer.sprite))
				renderer.sprite = null;
		}
		var zombie = unit.GetComponent<Zombie>();
		if (zombie is ZombieBoss)
			unit.AddComponent<BossAnimationCompletion>();
		if (zombie is ElephantZombie && zombie.anim != null
			&& zombie.anim.runtimeAnimatorController != null
			&& zombie.anim.runtimeAnimatorController.name == "BlackElephantZombie")
			unit.AddComponent<ElephantAttackAnimationRelay>();
		if (zombie.shadow == null) zombie.shadow = unit.transform.Find("Shadow").gameObject;
		zombie.board = board;
		zombie.theZombieType = id;
		zombie.theZombieRow = row;
		if (fromBlindBox || zombie is RandomZombie)
			Port41ContentBootstrap.InitializeBlindBoxStats(zombie);
		else
			Port41ContentBootstrap.InitializeZombieDefaults(zombie);
		if (!mindControlled) ApplySpawnStats(zombie);
		// At a 5-unit 16:9 half-height, x=9.9 can be just beyond the right
		// edge. Explicit scripted spawn positions still keep their authored X.
		zombie.AwaitVisibleEntrance = wideEntrance || (view != null && view.WorldToViewportPoint(position).x > 1f);
		var config = board.config;
		float speedMultiplier = config == null || config.zombieSpeedMultiplier == 0f ? 1f : config.zombieSpeedMultiplier;
		zombie.theOriginSpeed = mindControlled ? Random.Range(1f, 1.4f)
			: Random.Range(config?.minOriginalSpeed ?? 1f, config?.maxOriginalSpeed ?? 1.4f) * speedMultiplier;
		if (!mindControlled && (id == (int)ZombieType.UltimateImpKing || zombie.CheckExist(ZombieType.UltimateImpKing)))
			zombie.theOriginSpeed *= 1.2f;
		if (!mindControlled && zombie is BalloonZombie)
			zombie.theStatus = TypeMgr.AirborneZombieStatus;
		if (mindControlled)
		{
			zombie.isMindControlled = true;
			unit.transform.Rotate(0f, 180f, 0f);
			zombie.SetColor(unit, 2);
			unit.layer = LayerMask.NameToLayer("MindControlledZombie");
			unit.GetComponent<Collider2D>().excludeLayers = LayerMask.GetMask("MindControlledZombie");
		}
		unit.transform.position += position - zombie.shadow.transform.position;
		board.theTotalNumOfZombie++;
		if (!mindControlled) board.theCurrentNumOfZombieUncontroled++;
		SetLayer(row, unit);
		int slot = board.zombieArray.FindIndex(obj => obj == null);
		if (slot >= 0) board.zombieArray[slot] = unit;
		else board.zombieArray.Add(unit);
		if (withEffect)
		{
			GameAPP.PlaySound(62);
			GameAPP.PlaySound(63);
			GameObject effect = GameAPP.particlePrefab[20];
			if (effect != null) Instantiate(effect, (Vector2)zombie.shadow.transform.position + Vector2.up * 1.5f, Quaternion.identity, transform);
		}
		if (unit != null && GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null)
		{
			ld.ReinforceZombie(zombie);
		}
		PlayWalkAnimation(zombie);
		if (zombie != null)
		{
			TravelMgr.Instance?.ReinforceZombie(zombie);
			if (board.isTravel || board.boardTag.isTravel || board.isEndless || board.boardTag.isEndless || board.boardTag.ultimateEndless)
				ApplyTravelHealth(zombie);
		}
		if (unit != null)
		{
			Physics2D.SyncTransforms();
			EventManager.TriggerEvent(GameEvent.OnZombieSpawn, zombie);
		}
		return unit;
	}

	private static void ApplySpawnStats(Zombie zombie)
	{
		var board = zombie.board;
		var config = board.config;
		zombie.level = zombie.theZombieType is 105 or 110 or 215
			? 1 : Mathf.Max(1, board.boardData?.GetZombieLevel() ?? 1);
		float health = (config != null && config.zombieHealthMultiplier > 0f ? config.zombieHealthMultiplier : 1f) * zombie.level;
		float attack = Mathf.Max(1f, config?.zombieDamageMultiplier ?? 1f) * zombie.level;
		if (board.boardTag.isBigMap) health *= 2f;
		else if (board.boardTag.isMidMap && !board.boardTag.isChess) health *= 1.5f;
		if (Lawnf.TravelDebuff(TravelDebuff.精英部队))
		{
			health *= 2f;
			attack *= 2f;
		}
		if (board.boardTag.smallZombie) health *= 0.33f;

		if (health != 1f) Lawnf.SetZombieHealth(zombie, health);
		zombie.theAttackDamage = Lawnf.ToInt((long)(zombie.theAttackDamage * attack));
	}

	private static void ApplyTravelHealth(Zombie zombie)
	{
		if (zombie.isMindControlled || zombie.travelHealthApplied || zombie.theZombieType is 44 or 46) return;
		zombie.travelHealthApplied = true;
		var board = zombie.board;
		float bonus = board.theCurrentSurvivalRound * (Lawnf.TravelDebuff(1004) ? 0.3f : 0.2f);
		if (GameAPP.difficulty == 5) bonus *= 1.5f;
		if (board.boardTag.isEndless) bonus = board.theCurrentSurvivalRound * 0.2f;
		if (Lawnf.TravelCurse()) bonus *= 2f;
		bool leader = TypeMgr.IsLeaderZombie(zombie.theZombieType);
		if (Lawnf.TravelInvest(leader ? 7 : 6)) bonus *= 0.9f;
		Lawnf.SetZombieHealth(zombie, Mathf.Min(1f + bonus, 100f));
	}

	public static float GetDefaultEntranceX(Board board) =>
		board != null && board.SceneLayout != null ? board.SceneLayout.Bounds.xMax + 1.8f : 9.9f;

	private static void PlayWalkAnimation(Zombie component)
	{
		if (component.anim == null || component.anim.runtimeAnimatorController == null)
		{
			return;
		}
		switch (component.theZombieType)
		{
		case 0:
		case 2:
		case 4:
		case 8:
		case 105:
		case 110:
			if (component.theOriginSpeed > 1.2f)
			{
				component.anim.Play("walk2");
			}
			else
			{
				component.anim.Play("walk");
			}
			break;
		default:
			if (component.anim.HasState(0, Animator.StringToHash("walk")))
			{
				component.anim.Play("walk");
			}
			break;
		}
	}

	public void SetLayer(int theRow, GameObject theZombie)
	{
		if (theZombie == null || !theZombie.TryGetComponent<Zombie>(out var zombie)) return;
		var board = zombie.board != null ? zombie.board : Board.Instance;
		if (board == null) return;
		int num = board.theTotalNumOfZombie;
		if (num > 1000)
		{
			num %= 1000;
		}
		int baseLayer = num * 40;
		zombie.baseLayer = baseLayer;
		UnitVisualEffectBridge.GetOrAdd(theZombie).SetSortingLayerAndOrder($"zombie{board.VisualRow(theRow)}", baseLayer);
	}

	public static ZombieType GetDuckZombie(ZombieType zombieType)
	{
		return (int)zombieType switch
		{
			0 => (ZombieType)11,
			2 => (ZombieType)12,
			4 => (ZombieType)13,
			_ => TypeConfiguration.ToWater.TryGetValue((int)zombieType, out var w) ? (ZombieType)w : zombieType,
		};
	}

	public static GameObject SetZombieInAlmanac(Vector3 position, ZombieType theZombieType)
	{
		return SetZombieInAlmanac(position, (int)theZombieType);
	}

	public static GameObject SetZombieInAlmanac(Vector3 position, int theZombieType)
	{
		var go = ZombiePreview.CreateLineup(theZombieType, null);
		if (go == null) return null;
		go.transform.position = position;
		if (!go.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
			sg = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
		sg.sortingLayerName = "up1";
		sg.sortingOrder = 20001;
		if (go.TryGetComponent<Animator>(out var anim) && anim.runtimeAnimatorController != null)
		{
			anim.updateMode = AnimatorUpdateMode.UnscaledTime;
			if (go.GetComponent<ZombieInAlmanac>() == null) go.AddComponent<ZombieInAlmanac>();
			if (anim.HasState(0, Animator.StringToHash("idle")))
				anim.Play("idle");
		}
		foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
		{
			if (sr.name.IndexOf("shadow", System.StringComparison.OrdinalIgnoreCase) >= 0)
				sr.enabled = false;
		}
		return go;
	}

}
