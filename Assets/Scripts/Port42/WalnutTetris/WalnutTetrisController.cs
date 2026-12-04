using System.Collections.Generic;
using GameLevel;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace WalnutTetris
{
    public sealed class WalnutTetrisController : MonoBehaviour
    {
        private const int NoBoardTouch = int.MinValue;

        private readonly Dictionary<int, WalnutTetrisBlock> blocks = new Dictionary<int, WalnutTetrisBlock>();
        private readonly List<WalnutTetrisBlock> falling = new List<WalnutTetrisBlock>();
        private readonly List<SpriteRenderer> landing = new List<SpriteRenderer>();

        private WalnutTetrisHud hud;
        private Sprite solid;
        private Texture2D solidTexture;
        private Camera gameCamera;
        private Vector2 origin;

        private float fallTimer;
        private float lockTimer;
        private float horizontalTimer;
        private float softDropTimer;
        private float clearTimer;

        private TravelData fusionData;
        private bool grantedFusion;
        private int horizontalDirection;
        private int lockResets;
        private bool started;
        private bool finished;
        private int screenWidth;
        private int screenHeight;

        private SpecialCard victoryCard;
        private int spentSun;
        private int lastSyncedScore;

        // Touch gesture state for direct board swiping on iPad
        private int boardTouchId = NoBoardTouch;
        private Vector2 touchStartPos;
        private Vector2 touchLastPos;
        private float touchStartTime;
        private bool touchMoved;

        public Board Board { get; private set; }
        public WalnutTetrisRules Rules { get; private set; }
        public Vector2 CellSize { get; private set; }
        public Transform PlayRoot { get; private set; }

        public bool HasWon => Rules != null && Rules.Completed;

        internal bool GameplayBlocked => GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame
            || Time.timeScale <= 0f || UIModalInput.BlocksWorldInput || (Board != null && Board.over);

        public bool AcceptsInput => started
            && !finished
            && Rules != null
            && Rules.HasActive
            && !Rules.AwaitingClear
            && !Rules.Resolving
            && !GameplayBlocked;

        public bool HasAnimations
        {
            get
            {
                foreach (var kv in blocks)
                {
                    if (kv.Value != null && kv.Value.IsAnimating) return true;
                }
                return false;
            }
        }

        private void Awake()
        {
            Board = GetComponent<Board>();
        }

        public void BeginGame()
        {
            if (started) return;
            started = true;
            Rules = new WalnutTetrisRules();
            CellSize = new Vector2(1.0f, 1.0f);
            origin = new Vector2(-4.5f, -5.0f);
            gameCamera = Camera.main;
            CreateSolidSprite();

            var rootGo = new GameObject("WalnutTetrisField");
            rootGo.transform.SetParent(transform, false);
            PlayRoot = rootGo.transform;

            for (int x = 0; x < WalnutTetrisConfig.columns; x++)
            {
                for (int y = 0; y < WalnutTetrisConfig.rows; y++)
                {
                    Vector3 center = GetCellCenter(new Vector2Int(x, y));
                    CreateRectangle(PlayRoot, center, CellSize * 0.94f, WalnutTetrisConfig.CellFillColor, -1500);
                }
            }

            var border = PlayRoot.gameObject.AddComponent<WalnutTetrisBorder>();
            border.Initialize(this);

            hud = gameObject.AddComponent<WalnutTetrisHud>();
            hud.Initialize(this);

            GrantFusion();
            HideNormalTools();
            CreateVictoryCard();
            AdjustCamera();

            SpawnNext();
            hud.Refresh();
        }

        private void GrantFusion()
        {
            if (grantedFusion) return;
            grantedFusion = true;
            if (TravelMgr.Instance != null)
            {
                fusionData = TravelMgr.Instance.data;
                if (!TravelMgr.Instance.HasNormalBuff(18))
                {
                    TravelMgr.Instance.GetNormalBuff(18);
                }
            }
        }

        private void HideNormalTools()
        {
            InGameUI ui = InGameUI.Instance;
            if (ui == null) return;
            if (ui.ShovelBank != null) ui.ShovelBank.SetActive(false);
            if (ui.GloveBank != null) ui.GloveBank.SetActive(false);
            if (ui.HammerBank != null) ui.HammerBank.SetActive(false);
            if (ui.ConveyorBelt != null) ui.ConveyorBelt.SetActive(false);
        }

        private void CreateVictoryCard()
        {
            if (InitBoard.Instance == null) return;
            CardUI cardUi = InitBoard.Instance.CreateCard(FunctionCardType.InfoCard, true);
            victoryCard = cardUi as SpecialCard;
            if (victoryCard == null) return;

            victoryCard.name = WalnutTetrisText.victoryCard;
            victoryCard.theSeedCost = WalnutTetrisConfig.victorySunCost;
            victoryCard.cool = false;
            victoryCard.onClickedThis = _ => TryPurchaseVictory();

            var title = victoryCard.transform.Find("Text")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (title != null) title.text = WalnutTetrisText.victoryCard;
            var cost = victoryCard.transform.Find("Cost")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (cost != null) cost.text = WalnutTetrisConfig.victorySunCost.ToString();
        }

        public bool TryPurchaseVictory()
        {
            if (Board == null || Rules == null || HasWon || finished || GameplayBlocked) return false;
            if (Board.theSun < WalnutTetrisConfig.victorySunCost)
            {
                GameAPP.PlaySound((int)WalnutTetrisConfig.insufficientSunSound);
                InGameText.Instance?.ShowText($"阳光不足，需要 {WalnutTetrisConfig.victorySunCost} 阳光购买胜利", 2f, -400f);
                return false;
            }

            Board.theSun -= WalnutTetrisConfig.victorySunCost;
            spentSun += WalnutTetrisConfig.victorySunCost;
            Rules.Complete();
            finished = true;
            GameAPP.PlaySound((int)WalnutTetrisConfig.clearSound);
            hud?.Refresh();
            if (!Board.droppedAwardOrOver)
                BoardVictory.Win(Board);
            return true;
        }

        internal void AdjustCamera()
        {
            if (gameCamera == null || !gameCamera.orthographic) return;
            screenWidth = Screen.width;
            screenHeight = Screen.height;

            float boardH = WalnutTetrisConfig.rows * CellSize.y;
            float viewH = boardH + (WalnutTetrisConfig.cameraBottomPaddingRows + WalnutTetrisConfig.cameraTopPaddingRows) * CellSize.y;
            gameCamera.orthographicSize = viewH * 0.5f;

            Vector3 center = GetCellCenter(new Vector2Int(WalnutTetrisConfig.columns / 2, WalnutTetrisConfig.rows / 2));
            gameCamera.transform.position = new Vector3(center.x - WalnutTetrisConfig.cameraHorizontalOffset, center.y + CellSize.y * 0.6f, gameCamera.transform.position.z);
        }

        private void CreateSolidSprite()
        {
            if (solid != null) return;
            solidTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            solidTexture.SetPixel(0, 0, Color.white);
            solidTexture.Apply();
            solid = Sprite.Create(solidTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        public Vector3 GetCellCenter(Vector2Int cell)
        {
            return new Vector3(
                origin.x + (cell.x + 0.5f) * CellSize.x,
                origin.y + (cell.y + 0.5f) * CellSize.y,
                0f);
        }

        public SpriteRenderer CreateRectangle(Transform parent, Vector2 position, Vector2 size, Color color, int order)
        {
            CreateSolidSprite();
            var go = new GameObject("Rectangle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = solid;
            sr.color = color;
            sr.sortingLayerName = "up";
            sr.sortingOrder = order;
            return sr;
        }

        public void CreateBorder(Transform parent, Vector2 position, Vector2 size, Color color, float width, int order)
        {
            CreateBorderTracked(parent, position, size, color, width, order, null);
        }

        private void CreateBorderTracked(Transform parent, Vector2 position, Vector2 size, Color color, float width, int order, List<SpriteRenderer> tracked)
        {
            float halfW = size.x * 0.5f;
            float halfH = size.y * 0.5f;
            AddTracked(CreateRectangle(parent, position + new Vector2(0f, halfH - width * 0.5f), new Vector2(size.x, width), color, order), tracked);
            AddTracked(CreateRectangle(parent, position + new Vector2(0f, -halfH + width * 0.5f), new Vector2(size.x, width), color, order), tracked);
            AddTracked(CreateRectangle(parent, position + new Vector2(-halfW + width * 0.5f, 0f), new Vector2(width, size.y), color, order), tracked);
            AddTracked(CreateRectangle(parent, position + new Vector2(halfW - width * 0.5f, 0f), new Vector2(width, size.y), color, order), tracked);
        }

        private static void AddTracked(SpriteRenderer renderer, List<SpriteRenderer> tracked)
        {
            if (tracked != null && renderer != null) tracked.Add(renderer);
        }

        private void Update()
        {
            if (!started || finished || Rules == null) return;
            if (Screen.width != screenWidth || Screen.height != screenHeight)
                AdjustCamera();

            if (GameplayBlocked)
            {
                CancelBoardTouch();
                return;
            }

            float dt = Time.deltaTime;
            if (Rules.TickFrozen(dt))
            {
                if (Rules.HasActive)
                {
                    SyncActiveBlocks();
                    ResolveFallingRows();
                }
                hud?.Refresh();
            }

            if (Rules.AwaitingClear)
            {
                clearTimer -= Time.unscaledDeltaTime;
                if (clearTimer <= 0f) ResolveLock(Rules.LockPiece());
                SyncSun();
                return;
            }

            if (clearTimer > 0f)
            {
                clearTimer -= dt;
                if (clearTimer <= 0f)
                {
                    WalnutTetrisResolution res = Rules.ResolveNextChain();
                    ApplyResolution(res);
                    if (Rules.GameOver)
                        TriggerLose();
                    else if (Rules.Resolving)
                        clearTimer = WalnutTetrisConfig.chainClearDelay;
                    else if (!Rules.HasActive)
                        SpawnNext();
                    hud?.Refresh();
                }
                SyncSun();
                return;
            }

            if (AcceptsInput)
            {
                HandleKeyboardInput(dt);
                HandleTouchInput();
                TickGravity(dt);
            }
            else
                CancelBoardTouch();

            SyncSun();
        }

        private void HandleKeyboardInput(float dt)
        {
            bool left = Input.GetKey(WalnutTetrisConfig.leftKey) || Input.GetKey(WalnutTetrisConfig.leftAlternativeKey);
            bool right = Input.GetKey(WalnutTetrisConfig.rightKey) || Input.GetKey(WalnutTetrisConfig.rightAlternativeKey);
            int dir = (right ? 1 : 0) - (left ? 1 : 0);

            if (dir != 0)
            {
                if (dir != horizontalDirection)
                {
                    horizontalDirection = dir;
                    Move(dir);
                    horizontalTimer = WalnutTetrisConfig.horizontalRepeatDelay;
                }
                else
                {
                    horizontalTimer -= dt;
                    if (horizontalTimer <= 0f)
                    {
                        Move(dir);
                        horizontalTimer = WalnutTetrisConfig.horizontalRepeatInterval;
                    }
                }
            }
            else
            {
                horizontalDirection = 0;
            }

            if (Input.GetKeyDown(WalnutTetrisConfig.rotateKey) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                Rotate();

            if (Input.GetKey(WalnutTetrisConfig.softDropKey) || Input.GetKey(WalnutTetrisConfig.softDropAlternativeKey))
            {
                softDropTimer -= dt;
                if (softDropTimer <= 0f)
                {
                    SoftDrop();
                    softDropTimer = WalnutTetrisConfig.softDropInterval;
                }
            }
            else
            {
                softDropTimer = 0f;
            }

            if (Input.GetKeyDown(WalnutTetrisConfig.hardDropKey))
                HardDrop();
        }

        private void HandleTouchInput()
        {
            if (!AcceptsInput || gameCamera == null || Input.touchCount == 0)
            {
                CancelBoardTouch();
                return;
            }

            if (boardTouchId != NoBoardTouch)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    UnityEngine.Touch touch = Input.GetTouch(i);
                    if (touch.fingerId != boardTouchId || touch.phase == TouchPhase.Began) continue;
                    UpdateBoardTouch(touch);
                    return;
                }
                CancelBoardTouch();
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                UnityEngine.Touch touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Began || !IsInsideBoard(touch.position)) continue;
                if (TouchSkillRouter.IsPointerOverUI(touch.fingerId, touch.position, out _)) continue;

                boardTouchId = touch.fingerId;
                touchStartPos = touchLastPos = touch.position;
                touchStartTime = Time.unscaledTime;
                return;
            }
        }

        private bool IsInsideBoard(Vector2 screenPosition)
        {
            if (!gameCamera.pixelRect.Contains(screenPosition)) return false;
            Ray ray = gameCamera.ScreenPointToRay(screenPosition);
            if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance)) return false;
            var size = new Vector2(WalnutTetrisConfig.columns * CellSize.x, WalnutTetrisConfig.rows * CellSize.y);
            return new Rect(origin, size).Contains(ray.GetPoint(distance));
        }

        private void UpdateBoardTouch(UnityEngine.Touch touch)
        {
            if (touch.phase == TouchPhase.Canceled)
            {
                CancelBoardTouch();
                return;
            }

            float pixelsPerUnit = gameCamera.pixelHeight / (2f * gameCamera.orthographicSize);
            float pixelsPerRow = pixelsPerUnit * CellSize.y;
            if (touch.phase == TouchPhase.Ended)
            {
                float elapsed = Time.unscaledTime - touchStartTime;
                Vector2 total = touch.position - touchStartPos;
                if (!touchMoved && total.magnitude < pixelsPerRow * 0.33f && elapsed < 0.3f)
                    Rotate();
                else if (total.y < -pixelsPerRow * 1.3f && elapsed < 0.28f
                    && Mathf.Abs(total.y) > Mathf.Abs(total.x) * 1.6f)
                    HardDrop();
                else
                    ApplyTouchMovement(touch.position, pixelsPerUnit, pixelsPerRow);
                CancelBoardTouch();
                return;
            }

            ApplyTouchMovement(touch.position, pixelsPerUnit, pixelsPerRow);
        }

        private void ApplyTouchMovement(Vector2 screenPosition, float pixelsPerUnit, float pixelsPerRow)
        {
            float horizontalStep = Mathf.Max(1f, pixelsPerUnit * CellSize.x * 0.75f);
            float deltaX = screenPosition.x - touchLastPos.x;
            while (Mathf.Abs(deltaX) >= horizontalStep)
            {
                int direction = deltaX > 0f ? 1 : -1;
                Move(direction);
                touchLastPos.x += direction * horizontalStep;
                deltaX = screenPosition.x - touchLastPos.x;
                touchMoved = true;
            }
            if (screenPosition.y - touchLastPos.y <= -pixelsPerRow * 0.7f)
            {
                SoftDrop();
                touchLastPos.y = screenPosition.y;
                touchMoved = true;
            }
        }

        private void CancelBoardTouch()
        {
            boardTouchId = NoBoardTouch;
            touchMoved = false;
        }

        private void OnDisable() => CancelBoardTouch();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelBoardTouch();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelBoardTouch();
        }

        private void TickGravity(float dt)
        {
            if (!AcceptsInput) return;
            if (Rules.Grounded)
            {
                lockTimer += dt;
                if (lockTimer >= WalnutTetrisConfig.lockDelay)
                {
                    lockTimer = 0f;
                    ResolveLock(Rules.LockPiece());
                }
            }
            else
            {
                lockTimer = 0f;
                fallTimer += dt;
                if (fallTimer >= Rules.FallInterval)
                {
                    fallTimer = 0f;
                    if (Rules.TryMove(Vector2Int.down))
                    {
                        SyncActiveBlocks();
                        if (!ResolveFallingRows())
                            UpdateLandingPreview();
                    }
                }
            }
        }

        private bool ResolveFallingRows()
        {
            if (Rules == null) return false;
            WalnutTetrisResolution res = Rules.ResolveActiveRows();
            if (res == null || !res.HasClears) return false;
            ApplyResolution(res);
            if (Rules.GameOver)
                TriggerLose();
            else if (Rules.Resolving)
            {
                clearTimer = WalnutTetrisConfig.normalClearDelay;
                ClearLandingPreview();
            }
            hud?.Refresh();
            return true;
        }

        public void Move(int direction)
        {
            if (!AcceptsInput) return;
            bool wasGrounded = Rules.Grounded;
            if (Rules.TryMove(new Vector2Int(direction, 0)))
            {
                if (wasGrounded) ResetLock();
                SyncActiveBlocks();
                if (!ResolveFallingRows())
                    UpdateLandingPreview();
            }
        }

        public void Rotate()
        {
            if (!AcceptsInput) return;
            bool wasGrounded = Rules.Grounded;
            if (!Rules.TryRotate()) return;
            if (wasGrounded) ResetLock();
            SyncActiveBlocks();
            if (!ResolveFallingRows()) UpdateLandingPreview();
        }

        public void SoftDrop()
        {
            if (!AcceptsInput) return;
            if (Rules.SoftDrop())
            {
                fallTimer = 0f;
                SyncActiveBlocks();
                if (!ResolveFallingRows())
                    UpdateLandingPreview();
                hud?.Refresh();
            }
        }

        public void HardDrop()
        {
            if (!AcceptsInput) return;
            WalnutTetrisResolution res = Rules.HardDrop(deferNormalClear: true);
            SyncActiveBlocks();
            ResolveLock(res);
        }

        public void ResetLock()
        {
            if (lockResets < WalnutTetrisConfig.maxLockResets)
            {
                lockTimer = 0f;
                lockResets++;
            }
        }

        private void ResolveLock(WalnutTetrisResolution res)
        {
            CancelBoardTouch();
            if (Rules.AwaitingClear)
            {
                clearTimer = WalnutTetrisConfig.normalClearDelay;
                ClearLandingPreview();
                hud?.Refresh();
                return;
            }
            falling.Clear();
            lockTimer = 0f;
            lockResets = 0;
            fallTimer = 0f;

            ApplyResolution(res);
            if (Rules.GameOver)
                TriggerLose();
            else if (Rules.Resolving)
            {
                clearTimer = WalnutTetrisConfig.normalClearDelay;
                ClearLandingPreview();
            }
            else
                SpawnNext();
            hud?.Refresh();
        }

        private void ApplyResolution(WalnutTetrisResolution res)
        {
            if (res == null) return;

            for (int i = 0; i < res.Activations.Count; i++)
            {
                WalnutTetrisActivation act = res.Activations[i];
                Vector3 pos = GetCellCenter(act.Cell);
                if (act.Type == PlantType.DoomNut)
                {
                    ParticleManager.Instance?.SetParticle((int)WalnutTetrisConfig.doomParticle, pos, 0);
                    ScreenShake.TriggerShake(WalnutTetrisConfig.shakeDuration);
                    GameAPP.PlaySound(WalnutTetrisConfig.cherrySound);
                }
                else if (act.Type == PlantType.CherryNut)
                {
                    ParticleManager.Instance?.SetParticle((int)WalnutTetrisConfig.cherryParticle, pos, 0);
                    ScreenShake.TriggerShake(WalnutTetrisConfig.shakeDuration);
                    GameAPP.PlaySound(WalnutTetrisConfig.cherrySound);
                }
                else if (act.Type == PlantType.FireNut)
                {
                    ParticleManager.Instance?.SetParticle((int)WalnutTetrisConfig.fireParticle, pos, 0);
                    GameAPP.PlaySound(WalnutTetrisConfig.fireSound);
                }
                else if (act.Type == PlantType.IceNut)
                {
                    ParticleManager.Instance?.SetParticle((int)WalnutTetrisConfig.iceParticle, pos, 0);
                    GameAPP.PlaySound(Random.Range(WalnutTetrisConfig.iceSoundMin, WalnutTetrisConfig.iceSoundMax + 1));
                }
            }

            if (res.ClearedLines > 0)
            {
                GameAPP.PlaySound((int)WalnutTetrisConfig.clearSound);
                hud?.ShowClear(res.ClearedLines);
            }

            for (int i = 0; i < res.RemovedIds.Count; i++)
            {
                int id = res.RemovedIds[i];
                if (blocks.TryGetValue(id, out WalnutTetrisBlock b))
                {
                    blocks.Remove(id);
                    if (b != null) b.Clear(true);
                }
            }

            foreach (WalnutTetrisNut n in Rules.GetSettledNuts())
            {
                if (blocks.TryGetValue(n.Id, out WalnutTetrisBlock b) && b != null)
                    b.SetCell(n.Cell, !n.IsFrozen);
            }
        }

        private void SpawnNext()
        {
            if (!Rules.SpawnNext())
            {
                TriggerLose();
                return;
            }
            falling.Clear();
            IReadOnlyList<WalnutTetrisNut> nuts = Rules.ActiveNuts;
            for (int i = 0; i < nuts.Count; i++)
            {
                WalnutTetrisNut nut = nuts[i];
                WalnutTetrisBlock block = CreateBlock(nut);
                if (block != null)
                {
                    blocks[nut.Id] = block;
                    falling.Add(block);
                }
            }
            UpdateLandingPreview();
        }

        private WalnutTetrisBlock CreateBlock(WalnutTetrisNut nut)
        {
            if (nut == null) return null;
            var go = new GameObject("TetrisNut_" + nut.Id);
            go.transform.SetParent(PlayRoot, false);
            var block = go.AddComponent<WalnutTetrisBlock>();

            Plant plant = null;
            if (CreatePlant.Instance != null)
            {
                GameObject pGo = CreatePlant.Instance.SetPlant(0, 0, (int)nut.Type, isFreeSet: true);
                if (pGo != null)
                {
                    plant = pGo.GetComponent<Plant>();
                    if (plant != null)
                    {
                        BoardGrid g = Board != null ? Board.gridSystem?.GetGrid(0, 0) : null;
                        if (g != null) g.RemovePlant(plant);
                        plant.enabled = false;
                    }
                }
            }

            block.Initialize(this, plant, nut);
            return block;
        }

        private void SyncActiveBlocks()
        {
            for (int i = 0; i < falling.Count; i++)
            {
                WalnutTetrisBlock b = falling[i];
                if (b != null && b.Nut != null)
                    b.SetCell(b.Nut.Cell, false);
            }
        }

        private void UpdateLandingPreview()
        {
            ClearLandingPreview();
            if (Rules == null || !Rules.HasActive || PlayRoot == null) return;
            int dist = Rules.GetDropDistance();
            IReadOnlyList<WalnutTetrisNut> nuts = Rules.ActiveNuts;
            Vector2 previewSize = CellSize * (1f - WalnutTetrisConfig.ghostInset);
            for (int i = 0; i < nuts.Count; i++)
            {
                Vector2Int c = nuts[i].Cell + new Vector2Int(0, -dist);
                Vector3 pos = GetCellCenter(c);
                SpriteRenderer sr = CreateRectangle(PlayRoot, pos, previewSize, new Color(1f, 0.94f, 0.75f, 0.22f), WalnutTetrisConfig.ghostSortOrder);
                landing.Add(sr);
                CreateBorderTracked(PlayRoot, pos, previewSize, WalnutTetrisConfig.CellBorderColor, WalnutTetrisConfig.ghostBorderWidth, WalnutTetrisConfig.ghostSortOrder + 1, landing);
            }
        }

        private void ClearLandingPreview()
        {
            for (int i = 0; i < landing.Count; i++)
            {
                if (landing[i] == null) continue;
                landing[i].gameObject.SetActive(false);
                Destroy(landing[i].gameObject);
            }
            landing.Clear();
        }

        private void SyncSun()
        {
            if (Board == null || Rules == null) return;
            if (Rules.Score != lastSyncedScore)
            {
                lastSyncedScore = Rules.Score;
                Board.theSun = Mathf.Max(0, WalnutTetrisConfig.startSun + Rules.Score * WalnutTetrisConfig.sunPerPoint - spentSun);
                hud?.Refresh();
            }
        }

        private void TriggerLose()
        {
            if (finished || HasWon || Board == null || Board.over) return;
            SyncSun();
            finished = true;
            CancelBoardTouch();
            ClearLandingPreview();
            Board.over = true;
            Board.boardStatistics?.GameOver(GameResult.Defeat);
            UIMgr.EnterLoseMenu(WalnutTetrisText.lose);
        }

        private void OnDestroy()
        {
            if (solid != null) Destroy(solid);
            if (solidTexture != null) Destroy(solidTexture);
        }
    }
}
