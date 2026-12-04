using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(1020)]
public partial class Mouse : MonoBehaviour
{
	public static Mouse Instance;

	public Renderer r;

	public int theMouseRow;

	public int theMouseColumn;

	public float theBoxXofMouse;

	public float theBoxYofMouse;

	public int thePlantTypeOnMouse = -1;

	public int theZombieTypeOnMouse = -1;

	public GameObject plantShadow;

	public GameObject[] plantShadows = new GameObject[5];

	public GameObject zombieShadow;

	public GameObject theItemOnMouse;

	public CardUI theCardOnMouse;

	public IZECard theIZECardOnMouse;

	public GameObject thePlantOnGlove;

	public GameObject theZombieOnGlove;

	private bool existShadow;

	private Vector2 pointerDownScreenPos;

	private bool pickedUpOnThisPress;

	private enum TouchAction { None, Select, Place, Skill, Target, MovePlant }

	private TouchSkillRouter touchRouter;
	private int touchFinger = -1;
	private bool waitForAllFingers;
	private bool useTouchPosition;
	private Vector2 touchPosition;
	private TouchAction touchAction;
	private bool touchLeftTapRadius;
	private float touchBeganAt;
	private Corner.Towards heldTowerFacing = Corner.Towards.right;
	private bool holdingDirectionalTower;
	private bool keptGloveSelection;
	private bool pointerOnLayout;
	private bool queuedTouchFrame;
	private UnityEngine.Touch queuedTouch;
	private int queuedTouchCount;
	private float touchClock;
	internal bool ViewportGestureBusy => theItemOnMouse != null || touchAction != TouchAction.None;

	private CobCannon aimingCobCannon;
	private Plant aimingPlant;
	private Plant shootingPlantToMove;
	private GameObject aimingMarker;
	private GloveMgr gloveForHeldPlant;
	private GloveMgr gloveForHeldZombie;
	private bool PointerOnLawn => pointerOnLayout;

	private Vector2 PointerPosition => useTouchPosition ? touchPosition : (Vector2)Input.mousePosition;
	internal Vector3 WorldPointerPosition => ScreenPointOnLawnPlane(Camera.main, PointerPosition);
	private Hammer HeldHammer => theItemOnMouse != null ? theItemOnMouse.GetComponent<Hammer>() : null;

	private static Vector3 ScreenPointOnLawnPlane(Camera view, Vector2 screen)
	{
		var ray = view.ScreenPointToRay(screen);
		return Mathf.Abs(ray.direction.z) > 0.0001f
			? ray.GetPoint(-ray.origin.z / ray.direction.z)
			: view.ScreenToWorldPoint(screen);
	}

	private void UpdatePointerCell(Vector2 world)
	{
		var board = Board.Instance;
		var layout = board.SceneLayout;
		int column, row;
		if (layout != null)
		{
			pointerOnLayout = layout.TryWorldToCell(world, out column, out row);
			if (!pointerOnLayout) return;
			Vector2 cell = layout.CellToWorld(column, row);
			theBoxXofMouse = cell.x;
			theBoxYofMouse = cell.y;
		}
		else
		{
			// Original campaign prefabs have no SceneLayout. Their pointer rows
			// still follow the visible lawn, while placement uses the actor feet.
			const float cellWidth = 1.35f;
			column = Mathf.FloorToInt((world.x - GetBoxXFromColumn(0)) / cellWidth + 0.5f);
			row = GameLevel.Scene.BoardSceneLayout.RowFromY(world.y, GameLevel.Scene.BoardSceneLayout.StandardGrassTop,
				GameLevel.Scene.BoardSceneLayout.StandardRowHeight(board.roadNum));
			pointerOnLayout = column >= 0 && column < board.boxType.GetLength(0) && row >= 0 && row < board.roadNum;
			if (!pointerOnLayout) return;
			theBoxXofMouse = GetBoxXFromColumn(column);
			theBoxYofMouse = GetBoxYFromRow(row);
		}
		theMouseColumn = column;
		theMouseRow = row;
	}

	private void Awake()
	{
		Instance = this;
		gameObject.AddComponent<CoinPointerRaycaster>().Initialize(this);
	}

	private void OnDisable()
	{
		ClearPlantTarget();
		CancelTouch();
		if (touchRouter != null) touchRouter.Detach(this);
		touchRouter = null;
		waitForAllFingers = false;
		useTouchPosition = false;
		queuedTouchFrame = false;
	}

	private void Update()
	{
		var view = Camera.main;
		// The EventSystem and battle input read the same per-frame pointer source.
		var events = EventSystem.current;
		var module = events != null ? events.currentInputModule : null;
		var input = module != null ? module.input : null;
		int touches = input != null ? input.touchCount : Input.touchCount;
		bool nativeTouchFrame = touches > 0 || touchFinger >= 0 || waitForAllFingers;
		useTouchPosition = touches > 0;
		UnityEngine.Touch touch = useTouchPosition ? (input != null ? input.GetTouch(0) : Input.GetTouch(0)) : default;
		if (useTouchPosition) touchPosition = touch.position;

		if (view == null || Board.Instance == null || GameAPP.theGameStatus != 0 || TouchSkillRouter.ModalOpen
			|| touches > 1 || (useTouchPosition && touch.phase == TouchPhase.Canceled)
			|| (touchFinger >= 0 && (!useTouchPosition || touch.fingerId != touchFinger || !view.pixelRect.Contains(touch.position))))
		{
			AbortPointerInput(touches);
			return;
		}
		if (waitForAllFingers)
		{
			if (touches == 0) waitForAllFingers = false;
			return;
		}
		if ((Application.isMobilePlatform || nativeTouchFrame) && (touchRouter == null || touchRouter.gameObject != view.gameObject))
		{
			if (touchRouter != null) touchRouter.Detach(this);
			touchRouter = TouchSkillRouter.Attach(view, this);
		}

		if (Input.GetKeyDown(KeyCode.T)) Board.Instance.ToggleBulletDamage();
		if (IOSDisplayAdapter.ContainsGameplayPoint(view, PointerPosition))
		{
			UpdatePointerCell(WorldPointerPosition);
			DrawItemOnMouse();
			if (aimingMarker != null)
			{
				if (aimingPlant == null) ClearPlantTarget();
				else aimingMarker.transform.position = WorldPointerPosition;
			}
		}
		else pointerOnLayout = false;
		PlantPreviewUpdate();

		if (nativeTouchFrame)
		{
			queuedTouch = touch;
			queuedTouchCount = touches;
			queuedTouchFrame = true;
			return;
		}
		MouseClick();
	}

	private void LateUpdate()
	{
		touchClock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
		if (!queuedTouchFrame) return;
		queuedTouchFrame = false;
		// Screen-space HUD and lawn tests use the same projection after
		// BoardViewportController has applied this frame's camera pose.
		RouteTouchSample(queuedTouch.fingerId, queuedTouch.phase, queuedTouch.position, queuedTouchCount, touchClock);
	}

	private void RouteTouchSample(int finger, TouchPhase phase, Vector2 screen, int count, float now)
	{
		pickedUpOnThisPress = false;
		if (count == 0)
		{
			CancelTouch();
			waitForAllFingers = false;
			return;
		}
		if (waitForAllFingers) return;
		if (count > 1 || phase == TouchPhase.Canceled || GameAPP.theGameStatus != 0 || TouchSkillRouter.ModalOpen)
		{
			AbortPointerInput(count);
			return;
		}
		var view = Camera.main;
		if (view == null || !view.pixelRect.Contains(screen))
		{
			pointerOnLayout = false;
			if (touchFinger == finger) AbortPointerInput(count);
			else if (phase == TouchPhase.Began) waitForAllFingers = true;
			return;
		}

		useTouchPosition = true;
		touchPosition = screen;
		var world = (Vector2)WorldPointerPosition;
		UpdatePointerCell(world);
		bool overEvolutionEntry = EvolutionEntryButton.ContainsScreenPoint(screen);
		bool inHud = TouchSkillRouter.IsPointerOverUI(finger, screen, out var hudObject) || overEvolutionEntry;
		if (phase == TouchPhase.Began)
		{
			CancelTouch();
			touchFinger = finger;
			touchBeganAt = now;
			pointerDownScreenPos = screen;
			if (!inHud && !overEvolutionEntry && TryClickPrize(world))
				return;
			if (IsHeldHammerDock(screen))
			{
				touchAction = TouchAction.Place;
				return;
			}
			if (!inHud && PointerOnLawn && theItemOnMouse == null
				&& (aimingCobCannon != null || aimingPlant != null))
			{
				touchAction = TouchAction.Target;
				return;
			}
			if (!overEvolutionEntry && TryCollectVisibleCoin(world, hudObject, inHud))
			{
				touchAction = TouchAction.Select;
				return;
			}
			if (inHud)
			{
				// Keep normal card/tool HUD input. A blocked press never plants
				// or activates a skill in the field behind the HUD.
				if (TrySelectFromTouch(hudObject))
				{
					ClearPlantTarget();
					touchAction = TouchAction.Select;
				}
			}
			else if (theItemOnMouse != null)
			{
				touchAction = TouchAction.Place;
			}
			else
			{
				BeginLawnTouch(finger, screen, now, world);
				EventManager.TriggerEvent(GameEvent.OnMouseClick,
					new GameLevel.EventNodes.MouseClickData(theMouseRow, theMouseColumn, theItemOnMouse, true));
			}
			return;
		}

		if (touchFinger != finger) return;
		float tapRadius = RetinaPointerInput.TapRadius;
		touchLeftTapRadius |= (screen - pointerDownScreenPos).sqrMagnitude > tapRadius * tapRadius;
		if ((touchAction == TouchAction.MovePlant || (touchAction == TouchAction.Place && thePlantOnGlove != null))
			&& !inHud && !touchLeftTapRadius && now - touchBeganAt >= 0.5f
			&& (thePlantOnGlove != null || CanMoveShootingPlant(PlantUnderTool()))
			&& Board.Instance.TryGetComponent<GameLevel.RogueShooting.ShootingManager>(out var moving))
		{
			moving.continuousMove = !moving.continuousMove;
			shootingPlantToMove = moving.continuousMove && thePlantOnGlove == null ? PlantUnderTool() : null;
			InGameText.Instance?.EnableText(moving.continuousMove ? "连续移动已开启" : "连续移动已关闭", 2f);
			touchAction = TouchAction.None;
			return;
		}
		if (touchAction == TouchAction.Place && holdingDirectionalTower && !inHud && !touchLeftTapRadius
			&& now - touchBeganAt >= 0.5f)
		{
			RotateHeldTower();
			touchAction = TouchAction.None;
			return;
		}
		if (phase != TouchPhase.Ended)
		{
			if (touchAction == TouchAction.Skill && touchRouter != null)
				touchRouter.Gesture.Move(finger, now, screen, world, inHud || theItemOnMouse != null);
			return;
		}

		if (touchAction == TouchAction.Skill && touchRouter != null)
			touchRouter.Gesture.End(finger, now, screen, world, inHud || theItemOnMouse != null);
		else if (touchAction == TouchAction.Target || touchAction == TouchAction.MovePlant)
		{
			if (!touchLeftTapRadius && !inHud && PointerOnLawn && theItemOnMouse == null)
			{
				if (touchAction == TouchAction.Target) TryFireAimedCannon(world);
				else TryMoveShootingPlant(world);
			}
		}
		else if (theItemOnMouse != null)
		{
			bool draggedItem = touchAction == TouchAction.Select && CanDragHeldItem()
				&& (screen - pointerDownScreenPos).sqrMagnitude > tapRadius * tapRadius;
			if (touchAction == TouchAction.Place || draggedItem)
			{
				keptGloveSelection = false;
				var held = theItemOnMouse;
				var hammer = HeldHammer;
				bool returnedHammer = IsHeldHammerDock(screen);
				bool placed = !returnedHammer && !inHud && (PointerOnLawn || hammer != null);
				if (returnedHammer) PutDownItem();
				else if (placed) LeftClickWithSomeThing();
				// A rejected or out-of-bounds drop spends nothing and restores its source.
				if (theItemOnMouse == held && !(placed && hammer != null && hammer.IsHammerZombieMode)
					&& !(placed && keptGloveSelection))
					PutDownItem();
			}
		}
		CancelTouch();
	}

	private bool TryClickPrize(Vector2 world)
	{
		Physics2D.SyncTransforms();
		foreach (var collider in Physics2D.OverlapPointAll(world))
		{
			if (collider != null && collider.GetComponentInParent<PrizeMgr>() is PrizeMgr prize)
			{
				prize.Clicked();
				touchAction = TouchAction.Select;
				return true;
			}
		}
		return false;
	}

	private void BeginLawnTouch(int finger, Vector2 screen, float now, Vector2 world)
	{
		var colliders = Physics2D.OverlapPointAll(world);
		foreach (var collider in colliders)
		{
			if (!TrySelectFromTouch(collider.gameObject)) continue;
			ClearPlantTarget();
			touchAction = TouchAction.Select;
			return;
		}
		if (PointerOnLawn && UsesShootingPlantMovement)
		{
			var plant = PlantUnderTool();
			bool usesCannonGesture = plant is CobCannon && !(plant is MelonCannon);
			if (shootingPlantToMove != null || (!usesCannonGesture && CanMoveShootingPlant(plant)))
			{
				touchAction = TouchAction.MovePlant;
				return;
			}
		}
		if (touchRouter == null) return;
		foreach (var collider in colliders)
		{
			var cannon = collider.GetComponentInParent<CobCannon>();
			var target = cannon != null && !(cannon is MelonCannon)
				? new CobCannonTouchTarget(this, cannon) : TouchSkillRouter.FindTarget(collider);
			if (!touchRouter.Gesture.Begin(finger, now, screen, world, target, false)) continue;
			touchAction = TouchAction.Skill;
			return;
		}
	}

	private bool TryCollectVisibleCoin(Vector2 world, GameObject hudObject, bool inHud)
	{
		if (theItemOnMouse != null) return false;
		var coin = FindCoinAt(world, out int order);
		if (coin == null) return false;
		if (inHud)
		{
			var hud = Board.Instance?.theInGameUI;
			if (hud == null || hudObject == null || !hudObject.transform.IsChildOf(hud.transform)) return false;
			var canvas = hudObject.GetComponentInParent<Canvas>();
			if (canvas != null && (canvas.sortingOrder >= order ||
				SortingLayer.GetLayerValueFromID(canvas.sortingLayerID) > SortingLayer.GetLayerValueFromID(SortingLayer.NameToID("UI"))))
				return false;
		}
		return coin.TryCollect();
	}

	internal Coin FindCoinAt(Vector2 world, out int order)
	{
		var board = GetComponent<Board>();
		order = int.MinValue;
		if (GameAPP.autoCollect || board == null || board != Board.Instance || board.coinArray == null)
			return null;

		Coin hit = null;
		float nearestDistance = .6f * .6f;
		foreach (var entry in board.coinArray)
		{
			if (entry == null || !entry.activeInHierarchy || !entry.TryGetComponent<Coin>(out var coin)
				|| coin.theMoveType == 1) continue;

			float distance = ((Vector2)entry.transform.position - world).sqrMagnitude;
			if (distance > .6f * .6f) continue;
			var sprite = entry.GetComponentInChildren<SpriteRenderer>();
			int sortingOrder = sprite != null && sprite.sortingLayerName == "UI" ? sprite.sortingOrder : 0;
			if (sortingOrder < order || (sortingOrder == order && distance > nearestDistance)) continue;

			hit = coin;
			order = sortingOrder;
			nearestDistance = distance;
		}
		return hit;
	}

	internal Coin FindCoinForCanvasRaycast(Camera camera, Vector2 screen, out int order)
	{
		order = 0;
		if (camera == null || !isActiveAndEnabled || theItemOnMouse != null || GameAPP.theGameStatus != 0
			|| Board.Instance?.theInGameUI == null || TouchSkillRouter.ModalOpen
			|| !IOSDisplayAdapter.ContainsGameplayPoint(camera, screen) || EvolutionEntryButton.ContainsScreenPoint(screen))
			return null;

		var input = EventSystem.current?.currentInputModule?.input;
		if ((input != null ? input.touchCount : Input.touchCount) > 1)
			return null;
		return FindCoinAt(ScreenPointOnLawnPlane(camera, screen), out order);
	}

	private bool TrySelectFromTouch(GameObject hit)
	{
		if (hit == null) return false;
		Component selected = FindTouchItem(hit);
		if (selected == null) return false;
		if (HeldHammer != null && selected is CardUI effectCard && IsHammerEffectCard(effectCard))
		{
			ClickOnCard(effectCard);
			return true;
		}
		if (theItemOnMouse != null)
		{
			bool same = selected == theCardOnMouse || selected == theIZECardOnMouse || selected.gameObject == theItemOnMouse;
			PutDownItem();
			if (same) return false;
		}
		if (selected is Bucket bucket) bucket.Pick();
		else if (selected is ShovelMgr shovel)
		{
			if (shovel.isPickUp) return false;
			shovel.PickUp();
			theItemOnMouse = shovel.gameObject;
			GameAPP.PlaySound(21);
		}
		else if (selected is GloveMgr glove)
		{
			if (glove.isPickUp || !glove.avaliable) return false;
			glove.PickUp();
			theItemOnMouse = glove.gameObject;
			GameAPP.PlaySound(19);
		}
		else if (selected is Hammer hammer)
		{
			return hammer.OnClick(this);
		}
		else if (selected is Wheel wheel)
		{
			if (wheel.isPickUp || !wheel.avaliable) return false;
			wheel.PickUp();
			theItemOnMouse = wheel.gameObject;
			GameAPP.PlaySound(19);
		}
		else if (selected is ItemBtn itemBtn)
		{
			var bean = itemBtn.Clicked();
			if (bean == null) return false;
			theItemOnMouse = bean;
			GameAPP.PlaySound(19);
		}
		else if (selected is CardUI card)
		{
			// Authored action cards receive exactly one EventSystem click on release.
			if (card is SpecialCard special && special.UsesCanvasPointer) return false;
			ClickOnCard(card);
		}
		else if (selected is IZECard izeCard) ClickOnIZECard(izeCard);
		return theItemOnMouse != null;
	}

	private static Component FindTouchItem(GameObject hit)
	{
		for (Transform node = hit.transform; node != null; node = node.parent)
		{
			if (node.TryGetComponent<Bucket>(out var bucket)) return bucket;
			if (node.TryGetComponent<ShovelMgr>(out var shovel)) return shovel;
			if (node.TryGetComponent<GloveMgr>(out var glove)) return glove;
			if (node.TryGetComponent<Hammer>(out var hammer)) return hammer;
			if (node.TryGetComponent<Wheel>(out var wheel)) return wheel;
			if (node.TryGetComponent<ItemBtn>(out var itemBtn)) return itemBtn;
			if (node.TryGetComponent<CardUI>(out var card)) return card;
			if (node.TryGetComponent<IZECard>(out var izeCard)) return izeCard;
		}
		return null;
	}

	private void CancelTouch()
	{
		if (touchRouter != null) touchRouter.Gesture.Cancel();
		touchFinger = -1;
		touchAction = TouchAction.None;
		touchLeftTapRadius = false;
	}

	private void AbortPointerInput(int touchCount)
	{
		// The camera reads these contacts in LateUpdate, after the held item is returned.
		if (touchCount > 0 && ViewportGestureBusy && Camera.main is Camera view
			&& view.TryGetComponent<BoardViewportController>(out var viewport))
			viewport.BlockPanUntilRelease();
		queuedTouchFrame = false;
		pickedUpOnThisPress = false;
		pointerOnLayout = false;
		PutDownItem();
		ClearPlantTarget();
		CancelTouch();
		PlantPreviewUpdate();
		waitForAllFingers = touchCount > 0;
	}

	private bool IsHeldHammerDock(Vector2 screen)
	{
		var hammer = HeldHammer;
		if (hammer == null || hammer.defaultParent == null
			|| !(hammer.defaultParent.transform is RectTransform dock)) return false;
		var canvas = dock.GetComponentInParent<Canvas>()?.rootCanvas;
		var camera = canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay
			? null : canvas != null && canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
		return RectTransformUtility.RectangleContainsScreenPoint(dock, screen, camera);
	}

	public int GetColumnFromX(float x)
	{
		if (Board.Instance != null && Board.Instance.SceneLayout != null)
			return Board.Instance.SceneLayout.NearestColumn(x);
		if (x < -5.6f)
		{
			return 0;
		}
		if (x > 8.2f)
		{
			return 9;
		}
		return Mathf.Min(9, (int)((x + 5.6f) / 1.37f));
	}

	public int GetRowFromY(float y)
	{
		var board = Board.Instance;
		var layout = board != null ? board.SceneLayout : null;
		if (layout != null) return layout.NearestRow(new Vector2(layout.WorldX(0), y));
		if (board == null || board.roadNum <= 0) return 0;

		int row = GameLevel.Scene.BoardSceneLayout.RowFromY(y, GameLevel.Scene.BoardSceneLayout.StandardGrassTop,
			GameLevel.Scene.BoardSceneLayout.StandardRowHeight(board.roadNum));
		return Mathf.Clamp(row, 0, board.roadNum - 1);
	}

	public float GetBoxXFromColumn(int theColumn)
	{
		var layout = Board.Instance != null ? Board.Instance.SceneLayout : null;
		if (layout != null && theColumn >= 0 && theColumn < layout.Columns)
			return layout.CellToWorld(theColumn, 0).x;
		return -4.8f + 1.35f * (float)theColumn;
	}

	public float GetBoxYFromRow(int theRow)
	{
		var layout = Board.Instance != null ? Board.Instance.SceneLayout : null;
		if (layout != null && theRow >= 0 && theRow < layout.Rows)
			return layout.CellToWorld(0, theRow).y;
		if (Board.Instance.roadNum == 5)
		{
			return 2.3f - 1.67f * (float)theRow;
		}
		return 2.3f - 1.45f * (float)theRow;
	}

	public float GetLandY(float x, int theRow)
	{
		var layout = Board.Instance != null ? Board.Instance.SceneLayout : null;
		if (layout != null && theRow >= 0 && theRow < layout.Rows)
			return layout.HeightAtX(theRow, x);
		return GetBoxYFromRow(theRow);
	}

	private bool CreatePlantOnMouse(int theSeedType)
	{
		if (GameAPP.prePlantPrefab[theSeedType] == null)
		{
			if (InGameText.Instance != null)
			{
				InGameText.Instance.EnableText("错误：尝试生成不存在的种植预览！", 3f);
			}
			Debug.LogError("尝试生成错误的种植预览");
			return false;
		}
		GameObject gameObject = GameAPP.prePlantPrefab[theSeedType];
		GameObject gameObject2 = Object.Instantiate(gameObject);
		if (!gameObject2.TryGetComponent<SpriteRenderer>(out var sprite))
		{
			Object.Destroy(gameObject2);
			return false;
		}
		gameObject2.name = gameObject.name;
		gameObject2.transform.position = WorldPointerPosition;
		gameObject2.transform.SetParent(GameAPP.board.transform);
		// Render above SeedBank (UI:-100), Sun/Coins (UI:100..899), and below modals (UI:31000).
		foreach (var group in gameObject2.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
		{
			group.sortingLayerName = "UI";
			group.sortingOrder = 1000;
		}
		foreach (var rend in gameObject2.GetComponentsInChildren<Renderer>(true))
		{
			rend.sortingLayerName = "UI";
			rend.sortingOrder = 1000 + Mathf.Clamp(rend.sortingOrder, 0, 20);
		}
		sprite.sortingLayerName = "UI";
		sprite.sortingOrder = 1000;
		theItemOnMouse = gameObject2;
		var plantPrefab = GameAPP.plantPrefab[theSeedType];
		holdingDirectionalTower = plantPrefab != null && plantPrefab.TryGetComponent<TowerPlant>(out _);
		if (holdingDirectionalTower)
		{
			var held = thePlantOnGlove != null ? thePlantOnGlove.GetComponent<TowerPlant>() : null;
			heldTowerFacing = held != null ? held.towards : Corner.Towards.right;
			SetTowerPreviewFacing();
		}
		return true;
	}

	private void RotateHeldTower()
	{
		heldTowerFacing = heldTowerFacing == Corner.Towards.left ? Corner.Towards.right : Corner.Towards.left;
		SetTowerPreviewFacing();
	}

	private void SetTowerPreviewFacing()
	{
		var rotation = Quaternion.Euler(0f, heldTowerFacing == Corner.Towards.left ? 180f : 0f, 0f);
		if (theItemOnMouse != null) theItemOnMouse.transform.rotation = rotation;
		if (plantShadow != null) plantShadow.transform.rotation = rotation;
	}

	private bool CreateZombieOnMouse(int theZombieType)
	{
		GameObject preview = ZombiePreview.CreateCursor(theZombieType);
		if (preview == null) return false;
		preview.transform.position = WorldPointerPosition;
		preview.transform.SetParent(GameAPP.board.transform);
		theItemOnMouse = preview;
		return true;
	}

	private void DrawItemOnMouse()
	{
		if (theItemOnMouse == null) return;
		Vector3 world = WorldPointerPosition;
		if (theItemOnMouse.name == "Shovel")
		{
			float z = theItemOnMouse.transform is RectTransform ? theItemOnMouse.transform.position.z : 0f;
			theItemOnMouse.transform.position = new Vector3(world.x + 0.4f, world.y + 0.4f, z);
		}
		else if (theItemOnMouse.transform is RectTransform rect)
		{
			rect.position = new Vector3(world.x, world.y, rect.position.z);
		}
		else
		{
			theItemOnMouse.transform.position = new Vector3(world.x, world.y, -3f);
		}
	}

	private void PlantPreviewUpdate()
	{
		if (theItemOnMouse != null)
		{
			if (theItemOnMouse.CompareTag("Preview"))
			{
				if (!existShadow)
				{
					existShadow = true;
					GameObject gameObject = (plantShadow = Object.Instantiate(theItemOnMouse));
					gameObject.transform.SetParent(GameAPP.board.transform);
					foreach (var group in gameObject.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
					{
						group.sortingLayerName = "Default";
						group.sortingOrder = 0;
					}
					foreach (var rend in gameObject.GetComponentsInChildren<Renderer>(true))
					{
						rend.sortingLayerName = "Default";
						rend.sortingOrder = 0;
					}
					SpriteRenderer component = gameObject.GetComponent<SpriteRenderer>();
					if (component != null)
					{
						Color color = component.color;
						color.a = 0.5f;
						component.color = color;
						component.sortingLayerName = "Default";
						component.sortingOrder = 0;
					}
				}
			}
			else if (plantShadow != null)
			{
				Object.Destroy(plantShadow);
				plantShadow = null;
				existShadow = false;
			}
		}
		else if (plantShadow != null)
		{
			Object.Destroy(plantShadow);
			plantShadow = null;
			existShadow = false;
		}
		if (!(plantShadow != null))
		{
			return;
		}
		bool izPreview = (GetComponent<Board>().isIZ || theIZECardOnMouse != null) && theZombieTypeOnMouse != -5;
		if (theZombieOnGlove != null && PointerOnLawn)
		{
			plantShadow.transform.position = new Vector3(WorldPointerPosition.x, GetLandY(WorldPointerPosition.x, theMouseRow), 0f);
		}
		else if (theZombieOnGlove == null && izPreview && PointerOnLawn)
		{
			int column = GetIZPlacementColumn(Board.Instance, theMouseColumn, theZombieTypeOnMouse, theIZECardOnMouse?.isMindControlled == true);
			plantShadow.transform.position = new Vector3(GetBoxXFromColumn(column), theBoxYofMouse + 1f, 0f);
		}
		else if (theZombieOnGlove == null && !izPreview && PointerOnLawn && CanPreviewPlant())
		{
			float y = theBoxYofMouse + 0.7f;
			var activeBoard = Board.Instance;
			if (activeBoard != null && activeBoard.gridSystem != null
				&& activeBoard.gridSystem.HasPot(theMouseColumn, theMouseRow)
				&& !TypeMgr.IsPot(thePlantTypeOnMouse))
			{
				y += 0.1f;
			}
			plantShadow.transform.position = new Vector3(theBoxXofMouse, y, 0f);
		}
		else
		{
			plantShadow.transform.position = new Vector3(100f, 100f, 100f);
		}
	}

	private bool CanPreviewPlant()
	{
		var board = GetComponent<Board>();
		if (board.boardTag.isLoonGame)
		{
			if (theMouseColumn >= (board.config?.redLineColumn ?? 2)) return false;
			if (thePlantTypeOnMouse != (int)MixData.PlantType.BigWallNut)
				return LoonManager.CanLaunch(board, theMouseColumn, theMouseRow, (MixData.PlantType)thePlantTypeOnMouse);
		}
		var factory = GetComponent<CreatePlant>();
		return FindFeedingPot() != null || FindMachineNut(thePlantTypeOnMouse) != null || FindUltimateSeaCardTarget(theMouseColumn, theMouseRow, thePlantTypeOnMouse) != null
			|| (thePlantTypeOnMouse == (int)MixData.PlantType.SeaShroom && FindFedSeaShroom(theMouseColumn, theMouseRow) != null)
			|| factory.CheckBox(theMouseColumn, theMouseRow, thePlantTypeOnMouse,
				allowSpecialSeed: CanPlantSpecialCard(board, theCardOnMouse, thePlantTypeOnMouse))
			|| factory.CanMixAt(theMouseColumn, theMouseRow, thePlantTypeOnMouse, thePlantOnGlove);
	}

	private static bool CanPlantSpecialCard(Board board, CardUI card, int seedType) =>
		(card as DroppedCard)?.AllowsSpecialSeed == true || (card != null
			&& UIMgr.UsesEasyTravel(board) && EvolutionCardIndex.IsAdvanced(seedType));

	private GoldScaryPot FindFeedingPot()
	{
		foreach (Plant plant in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
			if (plant is GoldScaryPot pot && pot.CanStore) return pot;
		return null;
	}

	private SuperMachineNut FindMachineNut(int seed)
	{
		if (seed != (int)MixData.PlantType.WallNut) return null;
		foreach (Plant plant in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
			if (plant is SuperMachineNut nut && nut.IsPlantActive()) return nut;
		return null;
	}

	private void TryToSetPlantByCard()
	{
		if (PointerOnLawn)
		{
			var card = theCardOnMouse;
			var board = GetComponent<Board>();
			if (card == null || card.disabled || board.theSun < card.theSeedCost)
			{
				PutDownItem();
				return;
			}
			int theSeedType = thePlantTypeOnMouse;
			if (board.boardTag.isLoonGame && theMouseColumn >= (board.config?.redLineColumn ?? 2))
			{
				InGameText.Instance?.ShowText("你只能在红线左侧放置植物", 3f);
				return;
			}
			if (card is DroppedCard savedCard)
			{
				foreach (var plant in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
				{
					if (!(plant is Pumpiner pumpiner) || plant.thePlantHealth <= 0 || !pumpiner.SaveCard(savedCard))
						continue;
					savedCard.Consume();
					ClearItemOnMouse(clearItem: true);
					return;
				}
			}
			GameObject placedObj;
			if (board.boardTag.isLoonGame && theSeedType != (int)MixData.PlantType.BigWallNut)
			{
				var type = (MixData.PlantType)theSeedType;
				if (!LoonManager.CanLaunch(board, theMouseColumn, theMouseRow, type)) return;
				placedObj = LoonManager.GetLoon(board, theMouseColumn, theMouseRow, type)?.gameObject;
			}
			else if (FindFeedingPot() is GoldScaryPot pot && pot.TryEatPlant((MixData.PlantType)theSeedType))
			{
				placedObj = pot.gameObject;
			}
			else if (FindMachineNut(theSeedType) is SuperMachineNut machine && machine.Summon())
			{
				placedObj = machine.gameObject;
			}
			else if (FindUltimateSeaCardTarget(theMouseColumn, theMouseRow, theSeedType) is UltimateSeaShroom sea
				&& sea.TryUseCard((MixData.PlantType)theSeedType))
			{
				placedObj = sea.gameObject;
			}
			else if (theSeedType == (int)MixData.PlantType.SeaShroom
                && TryEatSeashroom(theMouseColumn, theMouseRow) is Plant fedPlant)
            {
                placedObj = fedPlant.gameObject;
            }
			else if (TryHamburgerPlant((MixData.PlantType)theSeedType) is Plant fedHamburger)
			{
				placedObj = fedHamburger.gameObject;
			}
			else
			{
				placedObj = GetComponent<CreatePlant>().SetPlant(theMouseColumn, theMouseRow, theSeedType,
					allowSpecialSeed: CanPlantSpecialCard(board, card, theSeedType));
			}
			if (placedObj == null)
			{
				return;
			}
			if (holdingDirectionalTower && placedObj.TryGetComponent<TowerPlant>(out var placedTower))
				placedTower.SetTowards(heldTowerFacing);
			if (card.plantAction != null && placedObj.TryGetComponent<Plant>(out var placedPlant))
			{
				card.plantAction.Invoke(placedPlant);
			}
			if (!board.boardTag.isLoonGame && GameAPP.theBoardType == 1 && GameAPP.theBoardLevel == 38)
			{
				for (int i = 0; i < Board.Instance.roadNum; i++)
				{
					if (i != theMouseRow)
					{
						CreatePlant.Instance.SetPlant(theMouseColumn, i, theSeedType);
					}
				}
			}
			board.UseSun(card.theSeedCost);
			var conveyor = card.GetComponentInParent<ConveyManager>();
			if (card is DroppedCard dropped) dropped.Consume();
			else if (conveyor == null || !conveyor.Consume(card))
			{
				card.CD = 0f;
				card.PutDown();
			}
			Object.Destroy(theItemOnMouse);
			ClearItemOnMouse();
		}
		else
		{
			PutDownItem();
		}
	}

	public List<Plant> GetPlantsOnMouse()
	{
		var seen = new HashSet<Plant>();
		var hits = Physics2D.RaycastAll(new Vector2(theBoxXofMouse, theBoxYofMouse), Vector2.zero);
		foreach (var hit in hits)
		{
			if (hit.collider != null && hit.collider.TryGetComponent<Plant>(out var plant) && plant != null && plant.thePlantHealth > 0)
			{
				seen.Add(plant);
			}
		}
		var list = new List<Plant>(seen);
		list.Sort((a, b) => b.baseLayer.CompareTo(a.baseLayer));
		return list;
	}

	public bool MoveZombie(Zombie zombie, float x, int row, bool force = false)
	{
		var board = Board.Instance;
		if (board == null || zombie == null)
		{
			return false;
		}
		if (board.boardTag.rogueShooting && (int)zombie.theZombieType != 54 && !force)
		{
			InGameText.Instance?.ShowText("无法在诸神模式中移动僵尸", 3f, -400f);
			return false;
		}
		if (TypeMgr.IsBossZombie(zombie.theZombieType) && !Lawnf.TravelAdvanced(1000) && !Lawnf.TravelAdvanced(1003) && !force && !board.boardTag.isIZ)
		{
			InGameText.Instance?.ShowText("无法移动boss类僵尸", 3f, -400f);
			return false;
		}
		if ((int)zombie.theZombieType == 218 && Lawnf.GetColumnFromX(x) < 9 && zombie.theStatus == 30 && !force)
		{
			InGameText.Instance?.ShowText("扔叉之前不能至第十列左侧", 3f, -400f);
			return false;
		}
		float landY = GetLandY(x, row);
		zombie.AdjustPosition(zombie.gameObject, new Vector3(x, landY, 0f));
		zombie.theZombieRow = row;
		UnitVisualEffectBridge.GetOrAdd(zombie.gameObject).SetSortingLayerAndOrder($"zombie{(Board.Instance != null ? Board.Instance.VisualRow(row) : row)}", 0);
		return true;
	}

	private static bool IsBungeeCard(int id) => id == (int)ZombieType.BungiZombie || id == (int)ZombieType.GoldBungiZombie;

	private static int GetIZPlacementColumn(Board board, int column, int zombieType, bool mindControlled)
	{
		if (mindControlled || IsBungeeCard(zombieType) || (!board.isIZ && !board.boardTag.isIZ)) return column;
		int redLine = Mathf.Clamp(board.config?.redLineColumn ?? 5, 0, board.columnNum - 1);
		return Mathf.Max(column, redLine);
	}

	private void TryToSetZombieByCard()
	{
		var card = theIZECardOnMouse;
		var board = GetComponent<Board>();
		if (!PointerOnLawn || card == null || board.theSun < card.theZombieCost)
		{
			PutDownItem();
			return;
		}

		int column = theMouseColumn;
		int id = theZombieTypeOnMouse;
		if (id != -5)
			column = GetIZPlacementColumn(board, column, id, card.isMindControlled);
		float x = GetBoxXFromColumn(column);
		int row = theMouseRow;
		GameObject placed;
		if (id == -5) placed = CreatePlant.Instance.SetPlant(column, row, 256);
		else if (card.isMindControlled) placed = CreateZombie.Instance.SetZombieWithMindControl(0, row, id, x, true);
		else placed = CreateZombie.Instance.SetZombie(0, row, id, x, false, ignoreTerrain: IsBungeeCard(id));
		if (placed == null) return;

		if (id != -5 && placed.TryGetComponent<Zombie>(out var spawnedZombie))
			card.onSetZombie?.Invoke(spawnedZombie);
		GameAPP.PlaySound(board.roadType[row] == 1 ? 75 : Random.Range(22, 24));
		board.theSun -= card.theZombieCost;
		if (card.isMindControlled) card.Die();
		else card.PutDown();
		Object.Destroy(theItemOnMouse);
		ClearItemOnMouse();
	}

	private void TryToSetPlantByGlove()
	{
		if (!PointerOnLawn)
		{
			PutDownItem();
			return;
		}
		if (thePlantOnGlove == null || !thePlantOnGlove.TryGetComponent<Plant>(out var heldPlant))
			return;

		if (heldPlant.thePlantColumn == theMouseColumn && heldPlant.thePlantRow == theMouseRow)
		{
			if (holdingDirectionalTower && heldPlant is TowerPlant heldTower && heldTower.towards != heldTowerFacing)
			{
				heldTower.SetTowards(heldTowerFacing);
				StartPlantGloveCooldown(gloveForHeldPlant, (MixData.PlantType)thePlantTypeOnMouse);
				ClearItemOnMouse(clearItem: true);
			}
			else if (heldPlant.board.boardTag.isHappyRandom || heldPlant.board.boardTag.ultimateEndless)
				heldPlant.Upgrade(heldPlant.GetLevel() + 1);
			else if (DisassemblePlant(heldPlant))
				ClearItemOnMouse(clearItem: true);
			return;
		}

		if (TryHamburgerPlant((MixData.PlantType)thePlantTypeOnMouse) != null)
		{
			Object.Destroy(heldPlant.gameObject);
			StartPlantGloveCooldown(gloveForHeldPlant, (MixData.PlantType)thePlantTypeOnMouse);
			ClearItemOnMouse(clearItem: true);
			return;
		}

		var moved = GetComponent<CreatePlant>().SetPlant(theMouseColumn, theMouseRow, thePlantTypeOnMouse, thePlantOnGlove);
		if (moved != null)
		{
			if (holdingDirectionalTower && moved.TryGetComponent<TowerPlant>(out var tower))
				tower.SetTowards(heldTowerFacing);
			StartPlantGloveCooldown(gloveForHeldPlant, (MixData.PlantType)thePlantTypeOnMouse);
			keptGloveSelection = moved == thePlantOnGlove && heldPlant.board.boardTag.rogueShooting
				&& heldPlant.board.TryGetComponent<GameLevel.RogueShooting.ShootingManager>(out var moving)
				&& moving.continuousMove;
			if (!keptGloveSelection) ClearItemOnMouse(clearItem: true);
		}
	}

	private static void StartPlantGloveCooldown(GloveMgr glove, MixData.PlantType seedType)
	{
		if (glove == null) return;
		var board = Board.Instance;
		if (board != null && board.boardTag.freeGloveZombie)
		{
			glove.StartCooldown(0f);
			return;
		}
		if (Lawnf.TravelAdvanced(AdvBuff.至极手速) || Lawnf.TravelInvest(InvestBuff.植物重组))
		{
			glove.StartCooldown(0f);
			return;
		}
		float total = Lawnf.GetGloveCD(seedType);
		glove.SetFullCooldown(total);
		bool oneThirdRemaining = (TypeMgr.IsPuff((int)seedType) && total > 0f)
			|| TypeMgr.IsPot((int)seedType)
			|| TypeMgr.IsLily((int)seedType)
			|| TypeMgr.FlyingPlants((int)seedType);
		glove.StartCooldown(oneThirdRemaining ? total / 3f : total);
	}

	private void TryToSetZombieByGlove()
	{
		if (!PointerOnLawn)
		{
			PutDownItem();
			return;
		}
		if (theZombieOnGlove == null || !theZombieOnGlove.TryGetComponent<Zombie>(out var heldZombie))
			return;
		if (MoveZombie(heldZombie, WorldPointerPosition.x, theMouseRow))
		{
			if (gloveForHeldZombie != null)
			{
				var board = Board.Instance;
				if ((board != null && board.boardTag.freeGloveZombie) || Lawnf.TravelAdvanced(AdvBuff.至极手速) || Lawnf.TravelInvest(InvestBuff.植物重组))
				{
					gloveForHeldZombie.StartCooldown(0f);
				}
				else
				{
					float cd = Lawnf.GetGloveCD();
					gloveForHeldZombie.SetFullCooldown(cd);
					gloveForHeldZombie.StartCooldown(cd);
				}
			}
			ClearItemOnMouse(clearItem: true);
		}
	}

	private void PutDownItem()
	{
		if (theItemOnMouse == null)
		{
			if (theCardOnMouse != null) theCardOnMouse.PutDown();
			if (theIZECardOnMouse != null) theIZECardOnMouse.PutDown();
			ClearItemOnMouse();
			return;
		}
		ShovelMgr component;
		GloveMgr component2;
		Bucket component3;
		if (theItemOnMouse.CompareTag("Preview"))
		{
			if (theCardOnMouse != null)
			{
				theCardOnMouse.PutDown();
			}
			if (theIZECardOnMouse != null)
			{
				theIZECardOnMouse.PutDown();
			}
			Object.Destroy(theItemOnMouse);
			ClearItemOnMouse();
		}
		else if (theItemOnMouse.TryGetComponent<ShovelMgr>(out component))
		{
			component.PutDown();
			ClearItemOnMouse();
		}
		else if (theItemOnMouse.TryGetComponent<GloveMgr>(out component2))
		{
			component2.PutDown();
			ClearItemOnMouse();
		}
		else if (theItemOnMouse.TryGetComponent<Bucket>(out component3))
		{
			component3.PutDown();
			ClearItemOnMouse();
		}
		else if (theItemOnMouse.TryGetComponent<Hammer>(out var hammer))
		{
			hammer.PutDown();
			ClearItemOnMouse();
		}
		else if (theItemOnMouse.TryGetComponent<Wheel>(out var wheel))
		{
			wheel.PutDown();
			ClearItemOnMouse();
		}
		else
		{
			Object.Destroy(theItemOnMouse);
			ClearItemOnMouse();
		}
		GameAPP.PlaySound(19);
	}

	private void MouseClick()
	{
		if (!IOSDisplayAdapter.ContainsGameplayPoint(Camera.main, PointerPosition))
		{
			pickedUpOnThisPress = false;
			return;
		}
		if (EvolutionCardPanel.BlocksLegacyPointer || UIModalInput.BlocksWorldInput)
		{
			pickedUpOnThisPress = false;
			return;
		}
		if (Input.touchCount >= 2 && Input.GetTouch(1).phase == TouchPhase.Began)
		{
			PutDownItem();
			pickedUpOnThisPress = false;
			return;
		}
		if (Input.GetMouseButtonDown(0))
		{
			if (IsHeldHammerDock(PointerPosition))
			{
				PutDownItem();
				pickedUpOnThisPress = false;
				return;
			}
			bool inHud = TouchSkillRouter.IsPointerOverUI(-1, PointerPosition, out var hud);
			if (!EvolutionEntryButton.ContainsScreenPoint(PointerPosition)
				&& TryCollectVisibleCoin(WorldPointerPosition, hud, inHud))
			{
				pickedUpOnThisPress = false;
				return;
			}
			if (inHud)
			{
				pointerDownScreenPos = PointerPosition;
				pickedUpOnThisPress = TrySelectFromTouch(hud);
				if (pickedUpOnThisPress) ClearPlantTarget();
				return;
			}
			pointerDownScreenPos = Input.mousePosition;
			pickedUpOnThisPress = (theItemOnMouse == null);
			EventManager.TriggerEvent(GameEvent.OnMouseClick,
				new GameLevel.EventNodes.MouseClickData(theMouseRow, theMouseColumn, theItemOnMouse, true));
			LeftEvent();
		}
		if (Input.GetMouseButtonUp(0))
		{
			if (pickedUpOnThisPress && theItemOnMouse != null && Vector2.Distance(Input.mousePosition, pointerDownScreenPos) > 40f)
			{
				if (CanDragHeldItem() && Camera.main != null &&
					(PointerOnLawn || HeldHammer != null) && !TouchSkillRouter.IsPointerOverUI(-1, PointerPosition, out _))
				{
					LeftClickWithSomeThing();
				}
			}
			pickedUpOnThisPress = false;
		}
		if (Input.GetMouseButtonDown(1))
		{
			EventManager.TriggerEvent(GameEvent.OnMouseClick,
				new GameLevel.EventNodes.MouseClickData(theMouseRow, theMouseColumn, theItemOnMouse, false));
			ClearPlantTarget();
			PutDownItem();
			pickedUpOnThisPress = false;
		}
	}

	private bool CanDragHeldItem() => theItemOnMouse != null
		&& (theItemOnMouse.CompareTag("Preview") || theItemOnMouse.name == "Shovel"
		    || string.Equals(theItemOnMouse.name, "bean", System.StringComparison.OrdinalIgnoreCase)
		    || theItemOnMouse.TryGetComponent<GloveMgr>(out _)
		    || theItemOnMouse.TryGetComponent<Bucket>(out _)
		    || theItemOnMouse.TryGetComponent<Hammer>(out _)
		    || theItemOnMouse.TryGetComponent<Wheel>(out _));

	private void LeftEvent()
	{
		if (theItemOnMouse == null)
		{
			LeftClickWithNothing();
		}
		else
		{
			LeftClickWithSomeThing();
		}
	}

	private void LeftClickWithNothing()
	{
		Physics2D.SyncTransforms();
		Vector2 world = WorldPointerPosition;
		if (TryFireAimedCannon(world)) return;
		if (TryMoveShootingPlant(world)) return;
		RaycastHit2D[] array = Physics2D.RaycastAll(world, Vector2.zero);
		foreach (var hit in array)
			if (TrySelectCannon(hit.collider)) return;
		// The paired mouse on a touch device also owns the masked world callbacks.
		if (touchRouter != null && touchRouter.OwnsWorldClicks)
		{
			foreach (var hit in array)
			{
				var target = TouchSkillRouter.FindTarget(hit.collider);
				if (target == null) continue;
				target.OnTouchTap(WorldPointerPosition);
				return;
			}
		}
		List<GameObject> list = new List<GameObject>();
		RaycastHit2D[] array2 = array;
		foreach (RaycastHit2D raycastHit2D in array2)
		{
			list.Add(raycastHit2D.collider.gameObject);
		}
		foreach (GameObject item in list)
		{
			if (item.TryGetComponent<Bucket>(out var component))
			{
				component.Pick();
				return;
			}
		}
		foreach (GameObject item2 in list)
		{
			if (item2.TryGetComponent<ShovelMgr>(out var component2))
			{
				if (!component2.isPickUp)
				{
					component2.PickUp();
					theItemOnMouse = component2.gameObject;
					GameAPP.PlaySound(21);
				}
				break;
			}
			if (item2.TryGetComponent<GloveMgr>(out var component3))
			{
				if (!component3.isPickUp && component3.avaliable)
				{
					component3.PickUp();
					theItemOnMouse = component3.gameObject;
					GameAPP.PlaySound(19);
				}
				break;
			}
			var hammerTool = item2.GetComponentInParent<Hammer>();
			if (hammerTool != null)
			{
				hammerTool.OnClick(this);
				break;
			}
			var wheelTool = item2.GetComponentInParent<Wheel>();
			if (wheelTool != null)
			{
				if (!wheelTool.isPickUp && wheelTool.avaliable)
				{
					wheelTool.PickUp();
					theItemOnMouse = wheelTool.gameObject;
					GameAPP.PlaySound(19);
				}
				break;
			}
			if (item2.GetComponentInParent<ItemBtn>() is ItemBtn itemBtn)
			{
				var bean = itemBtn.Clicked();
				if (bean != null)
				{
					theItemOnMouse = bean;
					GameAPP.PlaySound(19);
				}
				break;
			}
			if (item2.TryGetComponent<CardUI>(out var component4))
			{
				ClickOnCard(component4);
				break;
			}
			if (item2.TryGetComponent<IZECard>(out var component5))
			{
				ClickOnIZECard(component5);
				break;
			}
			if (item2.TryGetComponent<Plant>(out var component6))
			{
				if (component6.OnClicked(this)) break;
				switch (component6.thePlantType)
				{
				case 1043:
					component6.GetComponent<DoomFume>().Shoot();
					break;
				case 905:
					component6.GetComponent<SuperSunNut>().SummonAndRecover();
					break;
				}
				break;
			}
		}
	}

	private bool TrySelectCannon(Collider2D collider) =>
		collider != null && ArmCobCannon(collider.GetComponentInParent<CobCannon>());

	private bool ArmCobCannon(CobCannon cannon)
	{
		if (!PointerOnLawn || cannon == null || cannon is MelonCannon
			|| cannon.board != Board.Instance || !cannon.avaliable || cannon.thePlantHealth <= 0)
			return false;
		ClearPlantTarget();
		aimingCobCannon = cannon;
		cannon.FlashOnce();
		return true;
	}

	internal void BeginPlantTarget(Plant plant, GameObject markerPrefab = null)
	{
		ClearPlantTarget();
		aimingPlant = plant;
		var marker = markerPrefab != null ? markerPrefab : Resources.Load<GameObject>("items/CobCannon_target");
		if (marker != null)
			aimingMarker = Instantiate(marker, WorldPointerPosition, Quaternion.identity, transform);
	}

	private void ClearPlantTarget()
	{
		aimingCobCannon = null;
		aimingPlant = null;
		shootingPlantToMove = null;
		if (aimingMarker != null) Destroy(aimingMarker);
		aimingMarker = null;
	}

	private bool TryFireAimedCannon(Vector2 world)
	{
		var cannon = aimingCobCannon;
		var plant = aimingPlant;
		Plant source = plant != null ? plant : cannon;
		if (source == null || source.board != Board.Instance || !PointerOnLawn) return false;
		ClearPlantTarget();
		if (source.thePlantHealth <= 0 || IsSourcePlantAtPointer(source, world)) return true;
		if (plant != null) plant.SetTargetByMouse(this);
		else cannon.TryAimAndShoot(world);
		return true;
	}

	private bool IsSourcePlantAtPointer(Plant plant, Vector2 world)
	{
		if (plant.thePlantColumn == theMouseColumn && plant.thePlantRow == theMouseRow) return true;
		foreach (var collider in Physics2D.OverlapPointAll(world, LayerMask.GetMask("Plant")))
			if (collider.GetComponentInParent<Plant>() == plant) return true;
		return false;
	}

	private bool UsesShootingPlantMovement => GameAPP.config?.shootingWithoutGlove == true
		&& Board.Instance != null && Board.Instance.boardTag.rogueShooting && theItemOnMouse == null;

	private static bool CanMoveShootingPlant(Plant plant)
	{
		if (plant == null || plant.board != Board.Instance || !plant.isActiveAndEnabled
			|| plant.thePlantHealth <= 0 || plant.thePlantType == 255) return false;
		return !plant.board.TryGetComponent<GameLevel.RogueShooting.ShootingManager>(out var shooting)
			|| !shooting.IsDuoPartner(plant);
	}

	private bool TryMoveShootingPlant(Vector2 world)
	{
		if (!UsesShootingPlantMovement || !PointerOnLawn) return false;
		if (!CanMoveShootingPlant(shootingPlantToMove))
		{
			shootingPlantToMove = PlantUnderTool();
			if (!CanMoveShootingPlant(shootingPlantToMove))
			{
				shootingPlantToMove = null;
				return false;
			}
			shootingPlantToMove.FlashOnce();
			return true;
		}

		var plant = shootingPlantToMove;
		var factory = plant.board.createPlant;
		if (IsSourcePlantAtPointer(plant, world))
			shootingPlantToMove = null;
		else if (factory != null && factory.CheckBox(theMouseColumn, theMouseRow, plant.thePlantType, allowSpecialSeed: true))
		{
			var moved = factory.SetPlant(theMouseColumn, theMouseRow, plant.thePlantType, plant.gameObject);
			if (moved != null)
				shootingPlantToMove = plant.board.TryGetComponent<GameLevel.RogueShooting.ShootingManager>(out var manager)
					&& manager.continuousMove ? moved.GetComponent<Plant>() : null;
		}
		return true;
	}

	private sealed class CobCannonTouchTarget : ITouchSkillTarget
	{
		private readonly Mouse mouse;
		private readonly CobCannon cannon;

		internal CobCannonTouchTarget(Mouse mouse, CobCannon cannon)
		{
			this.mouse = mouse;
			this.cannon = cannon;
		}

		public void OnTouchTap(Vector2 worldPos)
		{
			if (!mouse.TryMoveShootingPlant(worldPos)) mouse.ArmCobCannon(cannon);
		}

		public bool OnTouchLongPress(Vector2 worldPos)
		{
			if (cannon != null && cannon.thePlantHealth > 0)
				Core.RightMenu.RightMenu.EnsureOpenAt(worldPos, cannon);
			return false;
		}

		public void OnTouchAimDrag(Vector2 worldPos) { }
		public void OnTouchAimRelease(Vector2 worldPos) { }
		public void OnTouchAimCancel() { }
	}

	private void LeftClickWithSomeThing()
	{
		var travel = TravelRogueManager.Instance;
		if (travel != null && travel.ManualPlantSynchronization)
		{
			if (theCardOnMouse != null && PointerOnLawn)
				travel.TrySynchronizePlant(theCardOnMouse, PointerPosition);
			PutDownItem();
			return;
		}
		Bucket component;
		if (theItemOnMouse.CompareTag("Preview"))
		{
			if (theZombieOnGlove != null)
			{
				TryToSetZombieByGlove();
			}
			else if (thePlantOnGlove == null)
			{
				if (GetComponent<Board>().isIZ || theIZECardOnMouse != null)
					TryToSetZombieByCard();
				else
					TryToSetPlantByCard();
			}
			else
			{
				TryToSetPlantByGlove();
			}
		}
		else if (theItemOnMouse.name == "Shovel")
		{
			TryToRemovePlant();
		}
		else if (theItemOnMouse.name == "Glove")
		{
			TryToPickPlant();
		}
		else if (theItemOnMouse.TryGetComponent<Hammer>(out var hammer))
		{
			hammer.Use(this);
		}
		else if (PointerOnLawn && theItemOnMouse.TryGetComponent<Wheel>(out var wheel))
		{
			wheel.Use(this);
		}
		else if (theItemOnMouse.TryGetComponent<Bucket>(out component))
		{
			component.Use();
			ClearItemOnMouse();
		}
		else if (string.Equals(theItemOnMouse.name, "bean", System.StringComparison.OrdinalIgnoreCase))
		{
			ReinforcePlant();
		}
	}

	private void TryToRemovePlant()
	{
		GameObject gameObject = theItemOnMouse;
		ClearItemOnMouse();
		RemovePlantWithShovel(PlantUnderTool());
		gameObject.GetComponent<ShovelMgr>().PutDown();
	}

	private void TryToPickPlant()
	{
		GameObject gameObject = theItemOnMouse;
		ClearItemOnMouse();
		var glove = gameObject != null ? gameObject.GetComponent<GloveMgr>() : null;
		if (glove != null && glove.isZombie)
		{
			var zombies = GetZombiesOnMouse();
			if (Lawnf.TravelAdvanced(1000))
				zombies.Sort((a, b) => TypeMgr.IsBossZombie(b.theZombieType).CompareTo(TypeMgr.IsBossZombie(a.theZombieType)));
			var board = GetComponent<Board>();
			foreach (var z in zombies)
			{
				if (z == null || z.theStatus == 1) continue;
				if (board != null && board.boardTag.rogueShooting && (int)z.theZombieType != 54)
				{
					InGameText.Instance?.ShowText("无法在诸神模式中移动僵尸", 3f, -400f);
					continue;
				}
				if (TypeMgr.IsBossZombie(z.theZombieType) && !Lawnf.TravelAdvanced(1000) && !Lawnf.TravelAdvanced(1003)
					&& (board == null || !board.boardTag.isIZ))
				{
					InGameText.Instance?.ShowText("无法移动boss类僵尸", 3f, -400f);
					continue;
				}
				theZombieOnGlove = z.gameObject;
				theZombieTypeOnMouse = z.theZombieType;
				if (CreateZombieOnMouse(theZombieTypeOnMouse))
				{
					gloveForHeldZombie = glove;
					GameAPP.PlaySound(25);
				}
				else ClearItemOnMouse();
				break;
			}
			glove.PutDown();
			return;
		}
		var plant = PlantUnderTool();
		if (plant != null && plant.thePlantType != 255)
		{
			thePlantOnGlove = plant.gameObject;
			thePlantTypeOnMouse = plant.thePlantType;
			if (CreatePlantOnMouse(thePlantTypeOnMouse))
			{
				gloveForHeldPlant = glove;
				GameAPP.PlaySound(25);
			}
			else ClearItemOnMouse();
		}
		if (glove != null) glove.PutDown();
	}

	internal Plant PlantUnderTool()
	{
		var hit = Physics2D.Raycast(WorldPointerPosition, Vector2.zero, LayerMask.GetMask("Plant"));
		var direct = hit.collider != null ? hit.collider.GetComponentInParent<Plant>() : null;
		if (direct != null && direct.thePlantHealth > 0) return direct;
		if (!PointerOnLawn) return null;

		// Projected cell centres are valid tool targets even if the authored
		// sprite collider is offset from its floor/planting anchor.
		Plant top = null;
		foreach (var plant in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
			if (plant.thePlantHealth > 0 && (top == null || plant.baseLayer > top.baseLayer))
				top = plant;
		return top;
	}

	internal void CancelManualPlantSync() => PutDownItem();

	public void ClickOnCard(CardUI card)
	{
		if (card == null) return;
		var travel = TravelRogueManager.Instance;
		if (travel != null && travel.ManualPlantSynchronization)
		{
			if (travel.CanAffordPlantSynchronization(card) && CreatePlantOnMouse(card.theSeedType))
			{
				card.PickUp();
				theCardOnMouse = card;
				thePlantTypeOnMouse = card.theSeedType;
				GameAPP.PlaySound(25);
			}
			else GameAPP.PlaySound(26);
			return;
		}
		if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null && ld.ClickCard(card))
		{
			return;
		}
		if (card is SpecialCard special)
		{
			if (!special.UsesCanvasPointer) special.ClickedEvent();
			return;
		}
		if (GameAPP.theBoardType == (int)LevelType.Challenge && ClickShootingCard((ChallengeLevel)GameAPP.theBoardLevel, card))
			return;
		if (GameAPP.board.GetComponent<Board>().theSun >= card.theSeedCost)
		{
			if (GameAPP.theBoardType == (int)LevelType.Challenge &&
				GameAPP.theBoardLevel == (int)ChallengeLevel.HammerZombie2 && HammerClick(card))
				return;
			if (GameAPP.theBoardType == (int)LevelType.Challenge &&
				(GameAPP.theBoardLevel == (int)ChallengeLevel.BilliardBall2 ||
				 GameAPP.theBoardLevel == (int)ChallengeLevel.BilliardBall3) && BilliardBall2(card))
				return;
			if (BrickManager.Instance != null && BrickManager.Instance.TryPurchaseBall(card))
				return;
			if (card.isAvailable && !card.disabled && CreatePlantOnMouse(card.theSeedType))
			{
				card.PickUp();
				theCardOnMouse = card;
				thePlantTypeOnMouse = card.theSeedType;
				GameAPP.PlaySound(25);
			}
			else
			{
				GameAPP.PlaySound(26);
			}
		}
		else
		{
			GameAPP.PlaySound(26);
		}
	}

	public void ClickOnIZECard(IZECard card)
	{
		if (GameAPP.board.GetComponent<Board>().theSun >= card.theZombieCost && CreateZombieOnMouse(card.theZombieType))
		{
			card.PickUp();
			theIZECardOnMouse = card;
			theZombieTypeOnMouse = card.theZombieType;
			GameAPP.PlaySound(25);
		}
		else
		{
			GameAPP.PlaySound(26);
		}
	}

	public void ClearItemOnMouse(bool clearItem = false)
	{
		if (clearItem)
		{
			Object.Destroy(theItemOnMouse);
		}
		holdingDirectionalTower = false;
		thePlantTypeOnMouse = -1;
		theZombieTypeOnMouse = -1;
		theIZECardOnMouse = null;
		theItemOnMouse = null;
		theCardOnMouse = null;
		thePlantOnGlove = null;
		theZombieOnGlove = null;
		gloveForHeldPlant = null;
		gloveForHeldZombie = null;
	}
}

// The canvas EventSystem must see the same frontmost coin as the lawn input.
// The coin has no EventSystem click handler, so the covered HUD control never arms.
internal sealed class CoinPointerRaycaster : BaseRaycaster
{
	private Mouse mouse;

	internal void Initialize(Mouse source) => mouse = source;

	public override Camera eventCamera => Camera.main;

	public override void Raycast(PointerEventData eventData, List<RaycastResult> results)
	{
		var camera = eventCamera;
		if (mouse == null) return;
		var coin = mouse.FindCoinForCanvasRaycast(camera, eventData.position, out int order);
		if (coin == null || order < 100) return;

		results.Add(new RaycastResult
		{
			gameObject = coin.gameObject,
			module = this,
			distance = Vector3.Dot(coin.transform.position - camera.transform.position, camera.transform.forward),
			screenPosition = eventData.position,
			index = results.Count,
			sortingLayer = SortingLayer.NameToID("UI"),
			sortingOrder = order
		});
	}
}
