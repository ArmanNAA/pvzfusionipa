using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PlaceRule;
using PlantType = MixData.PlantType;

public partial class CreatePlant : MonoBehaviour
{
	private Board board;

	public static CreatePlant Instance;

	public static readonly HashSet<int> ExtraWaterPlantIds = new HashSet<int>();

	private void Awake()
	{
		board = GetComponent<Board>();
		Instance = this;
	}

	public static GameObject SetPlantInAlmamac(Vector3 position, int theSeedType)
	{
		// Evolution previews are display assets and do not run a unit's combat scripts.
		GameObject source = GameAPP.resourcesManager?.GetEquippedPrefab((PlantType)theSeedType, preview: true);
		if (source == null && Port41ContentBootstrap.TryGetPlantEntry(theSeedType, out _))
		{
			source = GameAPP.prePlantPrefab[theSeedType];
		}
		if (source == null)
		{
			source = GameAPP.plantPrefab[theSeedType];
			if (source != null && source.GetComponent<Plant>() != null && source.transform.Find("Shadow") == null)
			{
				source = GameAPP.prePlantPrefab[theSeedType];
			}
		}
		if (source == null)
		{
			return null;
		}

		UnitVisualEffectBridge.BindImportedSpineAtlasText(source);
		GameObject view = Object.Instantiate(source, position, Quaternion.identity);
		foreach (Collider2D collider in view.GetComponentsInChildren<Collider2D>(true))
		{
			collider.enabled = false;
		}
		foreach (Collider collider in view.GetComponentsInChildren<Collider>(true))
		{
			collider.enabled = false;
		}
		if (view.TryGetComponent(out Plant plant))
		{
			if (plant.shadow != null)
			{
				view.transform.position += position - plant.shadow.transform.position;
			}
			plant.startPos = view.transform.position;
			plant.enabled = false;
			Object.Destroy(plant);
		}
		return view;
	}

	// Resource prefabs have not run Awake; the manifest also declares any
	// transient layer flags a new instance will receive.
	internal static (bool isPot, bool isLily, bool isPumpkin, bool isFly) GetLayerFlags(int seedType, Plant prefab)
	{
		Port41ContentBootstrap.TryGetPlantEntry(seedType, out var entry);
		var layer = PlaceManager.GetLayer(seedType);
		return (prefab.isPot || entry?.isPot == true || layer == Layer.Pot, prefab.isLily || layer == Layer.Lily,
			prefab.isPumpkin || entry?.isPumpkin == true || layer == Layer.Pumpkin,
			prefab.isFly || entry?.isFly == true || layer == Layer.Fly);
	}

	public GameObject SetPlant(int theColumn, int theRow, int theSeedType, GameObject glovePlant = null, Vector2 puffV = default(Vector2), bool isFreeSet = false, float customX = 0f, bool allowSpecialSeed = false)
	{
		GameObject prefab = GameAPP.resourcesManager?.GetEquippedPrefab((PlantType)theSeedType) ?? GameAPP.plantPrefab[theSeedType];
		if (prefab == null || !prefab.TryGetComponent<Plant>(out var incoming))
		{
			Debug.LogError("不存在该类型的植物");
			if (InGameText.Instance != null)
			{
				InGameText.Instance.EnableText("错误：尝试生成不存在的植物！", 3f);
			}
			return null;
		}
		if (theColumn < 0 || theColumn >= board.boxType.GetLength(0) || theRow < 0 || theRow >= board.roadNum)
			return null;
		if (!isFreeSet && glovePlant == null && theSeedType is (int)PlantType.Caltrop or (int)PlantType.WallNut)
		{
			var card = Mouse.Instance?.theCardOnMouse;
			var materialData = TravelRogueManager.IsLevel && card != null && (int)card.thePlantType == theSeedType
				? card.travelRogueCard?.Snapshot() : null;
			if (LongDoomCaltrop.TrySwitch(this, board, theColumn, theRow, (PlantType)theSeedType, materialData, out Plant switched))
				return switched != null ? switched.gameObject : null;
		}

		var layers = GetLayerFlags(theSeedType, incoming);
		if (!isFreeSet && !layers.isFly && board.IsPlantingBlocked(theColumn, theRow, theSeedType))
		{
			return null;
		}
		float x = board.SceneLayout?.WorldX(theColumn) ?? Mouse.Instance.GetBoxXFromColumn(theColumn);
		if (customX != 0f)
		{
			x = customX;
		}
		float num = board.SceneLayout?.HeightAtX(theRow, x) ?? Mouse.Instance.GetBoxYFromRow(theRow);
		if (!layers.isPot && !layers.isFly && GetPot(theColumn, theRow))
		{
			num += 0.25f;
		}
		Vector2 vector = new Vector2(x, num);
		if (puffV != default(Vector2))
		{
			vector = puffV;
			vector = new Vector2(vector.x, vector.y - 0.3f);
		}
		if (isFreeSet || CheckBox(theColumn, theRow, theSeedType, glovePlant, allowSpecialSeed))
		{
			if (!board.isIZ)
			{
				if (theSeedType == 252)
				{
					GameAPP.PlaySound(Random.Range(81, 83));
				}
				else if (board.boxType[theColumn, theRow] == 1)
				{
					GameAPP.PlaySound(71);
				}
				else
				{
					GameAPP.PlaySound(Random.Range(22, 24));
				}
			}
			GameObject gameObject;
			if (glovePlant == null)
			{
				if (theSeedType == (int)PlantType.BigDoomNut && incoming is BigDoomNut doomNut
					&& doomNut.bowlingPrefab != null && !Lawnf.TravelAdvanced(AdvBuff.越滚越大))
					prefab = doomNut.bowlingPrefab.gameObject;
				UnitVisualEffectBridge.BindImportedSpineAtlasText(prefab);
				gameObject = Object.Instantiate(prefab, new Vector3(-10f, 0f, 0f), Quaternion.identity);
				gameObject.name = prefab.name;
				if (gameObject.TryGetComponent<Blover>(out var blover) && blover.GetType() == typeof(Blover))
					gameObject.AddComponent<EvolutionFogBlowRelay>();
			}
			else
			{
				gameObject = glovePlant;
			}
			Plant component = gameObject.GetComponent<Plant>();
			int originalColumn = component.thePlantColumn, originalRow = component.thePlantRow;
			component.isPot |= layers.isPot;
			component.isLily |= layers.isLily;
			component.isPumpkin |= layers.isPumpkin;
			component.isFly |= layers.isFly;
			component.thePlantType = theSeedType;
			component.thePlantColumn = theColumn;
			component.thePlantRow = theRow;
			component.board = board;
			component.adjustPosByLily = false;
			if (glovePlant == null)
			{
				Port41ContentBootstrap.FillPlantDefaults(component);
				if (PlantDataManager.TryGetActiveOverride((PlantType)theSeedType, out var stats))
				{
					component.thePlantHealth = component.thePlantMaxHealth = Mathf.Max(1, Mathf.RoundToInt(stats.plantHealth));
					component.thePlantAttackInterval = stats.attackInterval;
					component.thePlantProduceInterval = stats.produceInterval;
				}
				component.HasInitializedStats = true;
			}
			vector = new Vector2(vector.x, vector.y + 0.3f);
			if (theSeedType != 12)
			{
				SetLayer(theColumn, theRow, gameObject);
			}
			SetTransform(gameObject, vector);
			SetPlantAttributes(component);
			var adventure = GameAPP.theBoardType == (int)LevelType.StarAdvanture ? board.GetComponent<AdvantureManager>() : null;
			if (glovePlant == null)
			{
				if (GameLevel.LevelManager.TryGetLevelData(out var ld)) ld?.ReinforcePlant(component);
				adventure?.ReinforcePlant(component);
			}
			if (TravelRogueManager.IsLevel) TravelRogueManager.Instance?.ApplyCardToSpawnedPlant(component);
			if (component is BigDoomNutBall roller)
			{
				board.boardEntity?.TrackDetachedPlant(roller);
				roller.TriggerRound();
			}
			else if (theSeedType != 255 && theSeedType != 251 && glovePlant == null)
			{
				Board.TrackInstance(ref board.plantArray, gameObject);
				if (board.boardEntity != null && !board.boardEntity.plantHead.Contains(component))
				{
					board.boardEntity.plantHead.Add(component);
					board.boardEntity.plantArray.Add(component);
					board.boardEntity.ForgetDetachedPlant(component);
				}
			}
			board.EnsureGridSystem();
			if (glovePlant == null)
				component.OnCreate(theColumn, theRow);
			else if (originalColumn != theColumn || originalRow != theRow)
				component.OnMove(originalColumn, originalRow, theColumn, theRow);
			if (!component.isFly && !component.isPot)
			{
				var cell = board.gridSystem.GetGrid(theColumn, theRow);
				if (cell != null)
					foreach (Plant plant in cell.plants)
						if (plant is SuperCaltropPot support && support.thePlantHealth > 0)
							support.UniqueEffect(theColumn, theRow);
			}
			if (glovePlant == null && !board.isIZ)
			{
				UniqueEvent(theSeedType, gameObject, theRow);
			}
			if (!board.isIZ)
			{
				GameObject gameObject2 = ((board.boxType[theColumn, theRow] != 1) ? GameAPP.particlePrefab[1] : GameAPP.particlePrefab[32]);
				if (gameObject2 != null)
				{
					var anchor = gameObject.transform.Find("Shadow");
					var effect = Object.Instantiate(gameObject2, anchor != null ? anchor.position : gameObject.transform.position, Quaternion.identity, transform);
					effect.name = gameObject2.name;
				}
			}
			if (glovePlant == null) adventure?.award?.FirstPlant(component);
			EventManager.TriggerEvent(GameEvent.OnPlantCreate, component);
			// As on PC: every plant put on the lawn (fusions included) is recorded as met, which is
			// what reveals it in the Almanac.
			if (component != null) GameAPP.config?.meetPlant_runTime?.Add((PlantType)component.thePlantType);
			return gameObject;
		}
		GameObject gameObject3 = CheckMix(theColumn, theRow, theSeedType, glovePlant);
		if (gameObject3 != null)
		{
			EventManager.TriggerEvent(GameEvent.PutPlantOnPlant, GetComponent<Mouse>());
			if (glovePlant != null)
			{
				GetComponent<Mouse>().thePlantOnGlove = null;
				glovePlant.GetComponent<Plant>().Die((int)DieReason.ByMix);
			}
			return gameObject3;
		}
		return null;
	}

	public bool CheckBox(int theBoxColumn, int theBoxRow, int theSeedType, bool allowSpecialSeed = false)
	{
		var prefab = GameAPP.plantPrefab[theSeedType];
		return prefab != null && prefab.GetComponent<Plant>() != null
			&& CheckBox(theBoxColumn, theBoxRow, theSeedType, Mouse.Instance?.thePlantOnGlove, allowSpecialSeed);
	}

	private bool CheckBox(int column, int row, int seedType, GameObject glovePlant, bool allowSpecialSeed)
	{
		if (SpecialPlant(seedType) && glovePlant == null && !allowSpecialSeed)
			return false;
		if (!PlaceManager.CanPlace(board, column, row, seedType, glovePlant != null || allowSpecialSeed))
			return false;

		var grid = board.gridSystem.GetGrid(column, row);
		if (grid.boxType == BoxType.Lava && PlaceManager.GetLayer(seedType) != Layer.Fly)
			return false;
		if (seedType == (int)PlantType.UltimatePresentKelp && grid.boxType == BoxType.Dirt)
			return false;

		foreach (var plant in grid.plants)
			if (plant != null && plant.gameObject != glovePlant && TryResolveMix(column, row, plant, seedType, out _))
				return false;
		return true;
	}

	public bool IsWaterPlant(int theSeedType) => PlaceManager.IsWaterPlantCompat(theSeedType);

	public bool OnHardLand(int theSeedType)
	{
		if (TypeMgr.IsCaltrop(theSeedType))
		{
			return true;
		}
		if (TypeMgr.IsPotatoMine(theSeedType))
		{
			return true;
		}
		return false;
	}

	public bool SpecialPlant(int theSeedType)
	{
		switch (theSeedType)
		{
		case 1027:
		case 1060:
		case 1067:
		case 1070:
			return true;
		default:
			return false;
		}
	}

	private bool TryResolveMix(int column, int row, Plant target, int seedType, out int result)
	{
		if (MixData.TryGetMix(target.thePlantType, seedType, out result))
			return true;

		int opposite;
		if (seedType == (int)MixData.PlantType.Swordshroom)
			opposite = (int)MixData.PlantType.Shieldshroom;
		else if (seedType == (int)MixData.PlantType.Shieldshroom)
			opposite = (int)MixData.PlantType.Swordshroom;
		else
			return false;

		if (!Lawnf.GetPlants(MixData.PlantType.SwordShieldshroom, board).Any(plant =>
			Mathf.Abs(plant.thePlantColumn - column) <= 1 && Mathf.Abs(plant.thePlantRow - row) <= 1)
			|| !MixData.TryGetParents(target.thePlantType, out int first, out int second))
			return false;

		if (first == opposite)
			return MixData.TryGetMix(second, seedType, out result);
		return second == opposite && MixData.TryGetMix(first, seedType, out result);
	}

	internal bool CanMixAt(int column, int row, int seedType, GameObject glovePlant)
	{
		var grid = board.EnsureGridSystem().GetGrid(column, row);
		if (grid == null || board.IsPlantingBlocked(column, row, seedType)) return false;
		foreach (var plant in grid.plants)
		{
			if (plant != null && plant.gameObject != glovePlant
				&& TryResolveMix(column, row, plant, seedType, out int result)
				&& !MixFail(column, row, (PlantType)result, showMessage: false))
				return true;
		}
		return false;
	}

	private GameObject CheckMix(int theBoxColumn, int theBoxRow, int theSeedType, GameObject glovePlant)
	{
		board.EnsureGridSystem();
		bool randomMix = board.boardTag.isRandomMix2;
		List<Plant> list = new List<Plant>();
		GameObject[] plantArray = board.plantArray;
		foreach (GameObject gameObject in plantArray)
		{
			if (gameObject == null || gameObject == glovePlant || !gameObject.TryGetComponent<Plant>(out var component))
				continue;
			if (component.thePlantColumn == theBoxColumn && component.thePlantRow == theBoxRow)
			{
				list.Add(component);
			}
		}
		foreach (Plant item in list.OrderBy(GetMixLayerPriority))
		{
			int thePlantType = item.thePlantType;
			if (!TryResolveMix(theBoxColumn, theBoxRow, item, theSeedType, out int num))
			{
				continue;
			}
			if (MixFail(theBoxColumn, theBoxRow, (PlantType)num))
			{
				if (randomMix)
					continue;
				return null;
			}
			if (randomMix && MixData.TryGetRandomMix(thePlantType, theSeedType, out int randomResult))
			{
				var randomPrefab = GameAPP.plantPrefab[randomResult];
				if (randomPrefab != null && randomPrefab.TryGetComponent<Plant>(out _))
					num = randomResult;
			}
			Plant[] materials = null;
			if (theSeedType == (int)MixData.PlantType.CobCannon || theSeedType == (int)MixData.PlantType.SpruceBallista)
			{
				materials = PlaceRule.DoubleBoxPlacement.FindMaterials(board, theBoxColumn, theBoxRow, thePlantType, num);
				if (materials == null || materials[0] == null || materials[1] == null
					|| materials[0].gameObject == glovePlant || materials[1].gameObject == glovePlant)
					return null;
			}
			float attributeCountdown = 15f;
			if (item.TryGetComponent<PotatoMine>(out var component2))
			{
				attributeCountdown = component2.gameObject.GetComponent<Plant>().attributeCountdown;
			}
			if (thePlantType == 6 && !randomMix)
			{
				return MixPuffEvent(theBoxColumn, theBoxRow, theSeedType, num, glovePlant);
			}
			Vector3 sourcePosition = randomMix ? item.transform.position : default;
			if (materials == null)
				item.Die((int)DieReason.ByMix);
			else
			{
				foreach (Plant material in materials)
					material.Die((int)DieReason.ByMix);
			}
			GameObject gameObject2 = SetPlant(theBoxColumn, theBoxRow, num, isFreeSet: !randomMix);
			if (gameObject2 != null)
			{
				int extraMaterialType = num switch { 914 => 952, 942 => 1152, 943 => 1203, _ => -1 };
				if (extraMaterialType >= 0)
				{
					foreach (Plant material in list)
						if (material != null && material != item && material.thePlantType == extraMaterialType
							&& (materials == null || !materials.Contains(material)))
							material.Die((int)DieReason.ByMix);
				}
				if (num == 4)
					BombPotato(theBoxColumn, theBoxRow);
				Plant component3 = gameObject2.GetComponent<Plant>();
                if (component3 is ChomperPumpkin digestivePumpkin)
                    digestivePumpkin.supplyTimer = 5f;
				component3.firstFusionParent = thePlantType;
				component3.secondFusionParent = theSeedType;
				if (component3.thePlantType != 1002 && component3.thePlantType != 1040)
				{
					MixEvent(theSeedType, gameObject2, theBoxRow);
				}
				if (TypeMgr.IsPotatoMine(component3.thePlantType) && component3.thePlantType != 1015)
				{
					component3.attributeCountdown = attributeCountdown;
				}
				if (TravelRogueManager.IsLevel) TravelRogueManager.Instance?.OnPlantMixed(component3, item, theSeedType, glovePlant);
				EventManager.TriggerEvent(GameEvent.OnPlantMix, component3);
				return gameObject2;
			}
			if (randomMix)
				Lawnf.SetDroppedCard(sourcePosition, num);
		}
		return null;
	}

	private void BombPotato(int theBoxColumn, int theBoxRow)
	{
		SetPlant(theBoxColumn + 1, theBoxRow - 1, 4);
		SetPlant(theBoxColumn + 1, theBoxRow, 4);
		SetPlant(theBoxColumn + 1, theBoxRow + 1, 4);
		SetPlant(theBoxColumn - 1, theBoxRow - 1, 4);
		SetPlant(theBoxColumn - 1, theBoxRow, 4);
		SetPlant(theBoxColumn - 1, theBoxRow + 1, 4);
		SetPlant(theBoxColumn, theBoxRow + 1, 4);
		SetPlant(theBoxColumn, theBoxRow - 1, 4);
	}

	private GameObject MixPuffEvent(int column, int row, int theSeedType, int resultType, GameObject glovePlant)
	{
		int num = 0;
		List<Plant> list = new List<Plant>();
		GameObject gameObject = null;
		bool flag = false;
		GameObject[] plantArray = board.plantArray;
		foreach (GameObject gameObject2 in plantArray)
		{
			if (gameObject2 == null || gameObject2 == glovePlant)
			{
				continue;
			}
			Plant component = gameObject2.GetComponent<Plant>();
			if (component.thePlantRow != row || component.thePlantColumn != column)
			{
				continue;
			}
			if (component.thePlantType == 6)
			{
				num++;
				list.Add(component);
			}
			else if (!component.isLily && !component.isPot && !component.isPumpkin && !component.isFly)
			{
				flag = true;
				if (theSeedType == 7 || theSeedType == 9)
				{
					return null;
				}
			}
		}
		foreach (Plant item in list)
		{
			if (item != null)
			{
				item.Die((int)DieReason.ByMix);
			}
		}
		if (theSeedType == 7 && !flag)
		{
			return PuffToFume(column, row, num);
		}
		if (theSeedType == 9 && !flag)
		{
			return PuffToScaredy(column, row, num);
		}
		for (int j = 0; j < num; j++)
		{
			GameObject gameObject3 = SetPlant(column, row, resultType);
			if (gameObject3 != null)
			{
				if (gameObject3.TryGetComponent<Plant>(out var result))
				{
					result.firstFusionParent = (int)MixData.PlantType.SmallPuff;
					result.secondFusionParent = theSeedType;
				}
				gameObject = gameObject3;
			}
		}
		if (gameObject != null)
		{
			MixEvent(theSeedType, gameObject, row);
		}
		return gameObject;
	}

	private GameObject PuffToScaredy(int column, int row, int puffNum)
	{
		GameObject result = SetPlant(column, row, 9, null, default(Vector2), isFreeSet: true);
		switch (puffNum)
		{
		case 1:
			SetPlant(column + 1, row, 6);
			break;
		case 2:
			SetPlant(column + 1, row, 6);
			SetPlant(column, row + 1, 6);
			SetPlant(column, row - 1, 6);
			break;
		case 3:
			SetPlant(column + 1, row, 6);
			SetPlant(column + 1, row, 6);
			SetPlant(column, row + 1, 6);
			SetPlant(column, row - 1, 6);
			SetPlant(column, row + 1, 6);
			SetPlant(column, row - 1, 6);
			break;
		}
		return result;
	}

	private GameObject PuffToFume(int column, int row, int puffNum)
	{
		GameObject result = SetPlant(column, row, 7, null, default(Vector2), isFreeSet: true);
		switch (puffNum)
		{
		case 1:
			SetPlant(column + 1, row, 6);
			break;
		case 2:
			SetPlant(column + 1, row, 6);
			SetPlant(column + 1, row, 6);
			SetPlant(column + 2, row, 6);
			break;
		case 3:
			SetPlant(column + 1, row, 6);
			SetPlant(column + 1, row, 6);
			SetPlant(column + 1, row, 6);
			SetPlant(column + 2, row, 6);
			SetPlant(column + 2, row, 6);
			SetPlant(column + 3, row, 6);
			break;
		}
		return result;
	}

	public bool GetPot(int column, int row)
	{
		foreach (GameObject entry in board.plantArray)
		{
			if (entry != null && entry.TryGetComponent<Plant>(out var plant)
				&& plant.isPot && plant.thePlantColumn == column && plant.thePlantRow == row)
				return true;
		}
		return false;
	}

	// Each column owns 3000 sorting orders. Keep the legacy main-plant baseline and
	// reserve distinct ranges so planting a main unit after a shell or flyer stays behind it.
	private static int LayerOffset(Plant plant)
	{
		if (plant.isFly) return 600;
		if (plant.isPumpkin) return 300;
		if (plant.isPot) return -300;
		return 0;
	}

	private void SetLayer(int column, int row, GameObject instance)
	{
		Plant plant = instance.GetComponent<Plant>();
		int band = LayerOffset(plant);
		int highest = int.MinValue;
		foreach (GameObject entry in board.plantArray)
		{
			if (entry != null && entry != instance && entry.TryGetComponent<Plant>(out var other)
				&& other.thePlantColumn == column && other.thePlantRow == row && LayerOffset(other) == band)
				highest = Mathf.Max(highest, other.baseLayer);
		}
		int lastColumn = board.SceneLayout == null ? 9 : board.SceneLayout.Columns - 1;
		int columnOrder = Mathf.Min(3000, 27000 / Mathf.Max(lastColumn, 1));
		int targetOrder = highest == int.MinValue ? (lastColumn - column) * columnOrder + band : highest + 30;
		int delta = targetOrder - plant.baseLayer;
		plant.baseLayer = targetOrder;
		string layerName = $"plant{board.VisualRow(row)}";
		UnitVisualEffectBridge.GetOrAdd(instance).SetSortingLayerAndOrder(layerName, delta);
		SetParticleLayer(instance.transform, layerName, delta);
	}

	private static void SetParticleLayer(Transform node, string layerName, int orderOffset)
	{
		if (node.name == "Shadow")
		{
			return;
		}
		if (node.TryGetComponent<ParticleSystemRenderer>(out var renderer))
		{
			renderer.sortingOrder += orderOffset;
			renderer.sortingLayerName = layerName;
		}
		for (int i = 0; i < node.childCount; i++)
		{
			SetParticleLayer(node.GetChild(i), layerName, orderOffset);
		}
	}

	private void SetPlantAttributes(Plant plant)
	{
		plant.thePlantSpeed = Random.Range(0.9f, 1.1f);
		if (EvolutionSnowSystem.IsSnowEnvironmentActive)
			plant.SpeedBeforeSnow = plant.thePlantSpeed;
		if (plant.thePlantAttackInterval != 0f)
		{
			plant.thePlantAttackCountDown = Random.Range(0.5f, 1.5f);
		}
		if (plant.thePlantProduceInterval != 0f)
		{
			plant.thePlantProduceCountDown = Random.Range(4f, 7f);
		}
	}

	private void SetTransform(GameObject plant, Vector3 position)
	{
		foreach (Transform item in plant.transform)
		{
			if (item.name == "Shadow")
			{
				Vector3 position2 = item.position;
				Vector3 vector = position - position2;
				plant.transform.position += vector;
				plant.GetComponent<Plant>().startPos = plant.transform.position;
			}
		}
		SetPuffTransform(plant);
		plant.transform.SetParent(board.transform);
	}

	public void SetPuffTransform(GameObject plant)
	{
		Plant component = plant.GetComponent<Plant>();
		if (!IsPuff(component.thePlantType))
		{
			return;
		}
		bool[] array = new bool[3];
		Vector3 position = plant.transform.position;
		GameObject[] plantArray = board.plantArray;
		foreach (GameObject gameObject in plantArray)
		{
			if (gameObject != null)
			{
				Plant component2 = gameObject.GetComponent<Plant>();
				if (IsPuff(component2.thePlantType) && InTheSameBox(component, component2))
				{
					array[component2.place] = true;
				}
			}
		}
		for (int j = 0; j < array.Length; j++)
		{
			if (!array[j])
			{
				component.place = j;
				break;
			}
		}
		switch (component.place)
		{
		case 0:
			component.transform.position = new Vector3(position.x, position.y + 0.4f);
			SetPuffLayer(component.gameObject, isLower: true, component.thePlantRow);
			break;
		case 1:
			component.transform.position = new Vector3(position.x + 0.3f, position.y - 0.1f);
			SetPuffLayer(component.gameObject, isLower: false, component.thePlantRow);
			break;
		case 2:
			component.transform.position = new Vector3(position.x - 0.3f, position.y - 0.1f);
			SetPuffLayer(component.gameObject, isLower: false, component.thePlantRow);
			break;
		}
	}

	public void SetPuffLayer(GameObject plant, bool isLower, int theRow)
	{
		int visualRow = board != null ? board.VisualRow(theRow) : theRow;
		string lowerLayer = $"plantlow{visualRow}";
		UnitVisualEffectBridge.GetOrAdd(plant).SetSortingLayerAndOrder(isLower ? lowerLayer : $"plant{visualRow}", 0);
		SetPuffShadowLayer(plant.transform, lowerLayer);
	}

	private static void SetPuffShadowLayer(Transform node, string layerName)
	{
		if (node.name == "Shadow")
		{
			if (node.TryGetComponent<SpriteRenderer>(out var shadowRenderer))
			{
				shadowRenderer.sortingLayerName = layerName;
			}
			return;
		}
		for (int i = 0; i < node.childCount; i++)
		{
			SetPuffShadowLayer(node.GetChild(i), layerName);
		}
	}

	private bool Lim(int theSeedType)
	{
		switch (theSeedType)
		{
		case 1005:
			if (GameAPP.theBoardType == 1)
			{
				int theBoardLevel = GameAPP.theBoardLevel;
				if ((uint)(theBoardLevel - 7) <= 2u)
				{
					return false;
				}
			}
			if (!GameAPP.clgLevelCompleted[7] || !GameAPP.clgLevelCompleted[8] || !GameAPP.clgLevelCompleted[9])
			{
				return true;
			}
			break;
		case 1013:
			if (GameAPP.theBoardType == 1)
			{
				int theBoardLevel = GameAPP.theBoardLevel;
				if ((uint)(theBoardLevel - 10) <= 2u)
				{
					return false;
				}
			}
			if (!GameAPP.clgLevelCompleted[10] || !GameAPP.clgLevelCompleted[11] || !GameAPP.clgLevelCompleted[12])
			{
				return true;
			}
			break;
		case 1026:
			if (GameAPP.theBoardType == 1)
			{
				int theBoardLevel = GameAPP.theBoardLevel;
				if ((uint)(theBoardLevel - 19) <= 2u)
				{
					return false;
				}
			}
			if (!GameAPP.clgLevelCompleted[19] || !GameAPP.clgLevelCompleted[20] || !GameAPP.clgLevelCompleted[21])
			{
				return true;
			}
			break;
		case 1046:
			if (GameAPP.theBoardType == 1)
			{
				int theBoardLevel = GameAPP.theBoardLevel;
				if ((uint)(theBoardLevel - 22) <= 2u)
				{
					return false;
				}
			}
			if (!GameAPP.clgLevelCompleted[22] || !GameAPP.clgLevelCompleted[23] || !GameAPP.clgLevelCompleted[24])
			{
				return true;
			}
			break;
		case 1052:
			if (GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 31)
			{
				return false;
			}
			if (!GameAPP.clgLevelCompleted[31])
			{
				return true;
			}
			break;
		case 1066:
			if (GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 32)
			{
				return false;
			}
			if (!GameAPP.clgLevelCompleted[32])
			{
				return true;
			}
			break;
		}
		return false;
	}

	internal bool LimTravel(int theSeedType) => LimTravelWithMessage(theSeedType, true);

	internal bool LimTravelWithMessage(int theSeedType, bool showMessage)
	{
		if (GameAPP.developerMode || EvolutionModeDirector.GrantsUltimateFusion(theSeedType))
			return false;

		var type = (PlantType)theSeedType;
		var travel = TravelMgr.Instance;
		if (board.boardTag.enableAllTravelPlant || travel?.ulockedPlants_temp?.Contains(type) == true)
			return false;
		if (!Lawnf.IsUltiPlant(type) && theSeedType is not (911 or 967 or 5009 or 5010))
			return false;

		if (!board.boardTag.enableTravelPlant && !board.isTravel)
		{
			if (showMessage) InGameText.Instance?.EnableText("该配方仅旅行模式可用", 7f);
			return true;
		}

		int unlock = theSeedType switch
		{
			901 or 939 => (int)TravelUnlocks.UltimateGatling,
			902 or 948 => (int)TravelUnlocks.UltimateTorch,
			903 or 921 => (int)TravelUnlocks.UltimateChomper,
			904 or 933 => (int)TravelUnlocks.UltimateFume,
			909 or 920 => (int)TravelUnlocks.UltimateStar,
			910 or 949 => (int)TravelUnlocks.UltimateGloom,
			911 or 922 => (int)TravelUnlocks.UltimatePumpkin,
			913 or 925 => (int)TravelUnlocks.UltimateTallNut,
			914 or 952 => (int)TravelUnlocks.UltimateMelon,
			915 or 964 => (int)TravelUnlocks.UltimateCannon,
			924 or 967 => (int)TravelUnlocks.UltimateHypno,
			927 or 946 => (int)TravelUnlocks.UltimateBigGatling,
			934 or 955 => (int)TravelUnlocks.UltimateCabbage,
			940 or 991 => (int)TravelUnlocks.UltimateSpring,
			941 or 5003 => (int)TravelUnlocks.UltimateKelp,
			943 or 945 => (int)TravelUnlocks.UltimateCorn,
			947 or 980 => (int)TravelUnlocks.UltimateSpruce,
			951 => (int)TravelUnlocks.UltimateBigChomper,
			953 or 966 => (int)TravelUnlocks.UltimateExplodeCannon,
			954 => (int)TravelUnlocks.UltimateSunflower,
			957 or 981 => (int)TravelUnlocks.UltimateWinterMelon,
			958 or 996 => (int)TravelUnlocks.UltimateCattail,
			960 => (int)TravelUnlocks.UltimateSeaShroom,
			977 or 990 => (int)TravelUnlocks.UltimateJalapeno,
			984 or 989 => (int)TravelUnlocks.UltimateLanternSplit,
			985 or 986 => (int)TravelUnlocks.UltimateHelmetGatling,
			997 => (int)TravelUnlocks.UltimateHugeNut,
			5004 => (int)TravelUnlocks.UltimateFurnace,
			_ => -1,
		};
		int buff = theSeedType switch
		{
			917 => 4, 923 => 14, 929 => 11, 930 => 2, 931 => 6, 938 => 18,
			961 => 25, 962 => 8, 963 or 969 => 7001, 965 => 31, 968 => 5,
			971 or 972 => 7000, 973 => 17, 974 => 26, 975 => 22, 978 => 32,
			982 => 21, 983 => 28, 987 or 988 => 7003, 995 => 38,
			999 or 5000 => 7002, 5005 => 36, 5006 or 5007 => 7004, 5010 => (int)AdvBuff.越滚越大,
			_ => -1,
		};
		bool locked = unlock >= 0 ? travel?.data?.unlockedPlants?.Contains((TravelUnlocks)unlock) != true
			: buff >= 0 && !Lawnf.TravelAdvanced(buff);
		if (locked && !board.boardTag.enableTravelPlant && theSeedType is >= 901 and <= 904)
			locked = !GameAPP.unlocked[theSeedType - 900];
		if (locked && showMessage) InGameText.Instance?.EnableText("尚未解锁配方", 7f);
		return locked;
	}

	private void MixEvent(int theSeedType, GameObject plant, int theRow)
	{
		Plant component = plant.GetComponent<Plant>();
		Vector3 position = component.shadow.transform.position;
		position = new Vector3(position.x, position.y + 0.5f);
		switch (theSeedType)
		{
		case 2:
			board.CreateExplode(position, theRow);
			break;
		case 10:
			board.CreateFreeze(position);
			break;
		case 11:
		{
			Vector2 position2 = new Vector2(component.shadow.transform.position.x - 0.3f, component.shadow.transform.position.y + 0.3f);
			board.SetDoom(component.thePlantColumn, component.thePlantRow, setPit: false, position2);
			break;
		}
		case 16:
			board.CreateFireLine(theRow);
			break;
		}
	}

	private void UniqueEvent(int theSeedType, GameObject plant, int theRow)
	{
		Vector3 position = plant.GetComponent<Plant>().shadow.transform.position;
		position = new Vector3(position.x, position.y + 0.5f);
		switch (theSeedType)
		{
		case 1007:
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			break;
		case 1009:
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			break;
		case 1015:
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			CreateCoin.Instance.SetCoin(0, 0, 0, 0, position);
			break;
		case 1058:
			if (theRow != 0)
			{
				board.CreateFireLine(theRow - 1);
			}
			if (theRow != board.roadNum - 1)
			{
				board.CreateFireLine(theRow + 1);
			}
			board.CreateFireLine(theRow);
			break;
		}
	}

	public bool IsPuff(int theSeedType) => TypeMgr.IsPuff(theSeedType);

	public bool InTheSameBox(Plant p1, Plant p2)
	{
		if (p1.thePlantRow == p2.thePlantRow && p1.thePlantColumn == p2.thePlantColumn)
		{
			return true;
		}
		return false;
	}

	public GameObject CreatePlantPreview(MixData.PlantType plantType) => CreatePlantPreview((int)plantType);

	public GameObject CreatePlantPreview(int plantType)
	{
		if (plantType < 0 || GameAPP.plantPrefab == null)
			return null;
		GameObject prefab = GameAPP.plantPrefab[plantType];
		if (prefab == null) return null;
		GameObject go = UnityEngine.Object.Instantiate(prefab);
		foreach (var col in go.GetComponentsInChildren<Collider2D>(true))
			col.enabled = false;
		foreach (var pl in go.GetComponentsInChildren<Plant>(true))
			pl.enabled = false;
		return go;
	}

	public void AdjustLightLevel(int boxX, int boxY, int level, int range = 2)
	{
		Board b = Board.Instance != null ? Board.Instance : GameAPP.board?.GetComponent<Board>();
		if (b == null) return;
		GridSystem gs = b.EnsureGridSystem();
		int maxC = gs != null && gs.ColumnCount > 0 ? gs.ColumnCount : 10;
		int maxR = gs != null && gs.RowCount > 0 ? gs.RowCount : 6;
		for (int c = Mathf.Max(0, boxX - range); c <= Mathf.Min(maxC - 1, boxX + range); c++)
		{
			for (int r = Mathf.Max(0, boxY - range); r <= Mathf.Min(maxR - 1, boxY + range); r++)
			{
				b.AddLightLevel(c, r, level);
			}
		}
	}
}
