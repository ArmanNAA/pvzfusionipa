using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UI;

namespace PVPScaryPot
{
    public class PVPScareyPot : MonoBehaviour
    {
        public class PlayerData
        {
            public List<int> rows;
            public PlayerData nextPlayer;
            public int actionCount;
            public bool zombiePassed;
            public TextMeshPro textMesh;
            public string Name { get; set; }

            public PlayerData(List<int> rows, string name, TextMeshPro textMesh)
            {
                this.rows = rows;
                Name = name;
                this.textMesh = textMesh;
            }

            public void Action(Plant plant)
            {
                if (plant == null) return;
                if (actionCount <= 0 || !rows.Contains(plant.thePlantRow))
                {
                    plant.Die();
                    InGameText.Instance?.ShowText(actionCount <= 0
                        ? $"{Name}已经没有行动次数" : "禁止在对手地盘放植物", 2f, -400f);
                    return;
                }

                actionCount--;
                InGameUI.Instance?.SetLevelName($"{Name}还有{actionCount}次行动机会");
            }

            public void OnRoundEnd()
            {
                if (textMesh != null) textMesh.color = Color.white;
                nextPlayer?.OnRoundStart();
            }

            public void OnRoundStart()
            {
                actionCount++;
                zombiePassed = false;
                if (Instance != null) Instance.currentPlayer = this;
                if (textMesh != null) textMesh.color = Color.yellow;
                InGameUI.Instance?.SetLevelName($"{Name}的回合开始了，你有{actionCount}次行动机会");
            }
        }

        public static PVPScareyPot Instance;
        public static bool streamerMode;
        public static bool waterPrint1;
        public static bool waterPrint2;
        public bool rightPutPot;
        public bool randomCard;
        public bool autoRule;
        internal bool BoardStarted { get; set; }
        internal InGameUI ControlsHud { get; set; }
        public PlayerData player1;
        public PlayerData player2;

        private Board board;
        private PlayerData currentPlayer;
        private List<MixData.PlantType> randomCardPool;
        private readonly List<Vector2Int> redPotPositions = new List<Vector2Int>();
        private int? placementFinger;
        private Vector2 placementStart;
        private Vector2Int placementCell;

        private void Awake()
        {
            Instance = this;
            board = GetComponentInParent<Board>();
            if (board == null) board = Board.Instance;
            var labels = GetComponentsInChildren<TextMeshPro>(true);
            player1 = new PlayerData(new List<int> { 0, 1, 2 }, "玩家A", labels.FirstOrDefault(t => t.name == "Player1"));
            player2 = new PlayerData(new List<int> { 3, 4, 5 }, "玩家B", labels.FirstOrDefault(t => t.name == "Player2"));
            player1.nextPlayer = player2;
            player2.nextPlayer = player1;
            RefreshPlayerNames();
        }

        private void OnEnable()
        {
            EventManager.AddListener_obj(GameEvent.OnPlantCreate, OnPlantCreated, this);
            UIModalInput.WorldInputBlocked += CancelPotPlacement;
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameEvent.OnPlantCreate, OnPlantCreated);
            UIModalInput.WorldInputBlocked -= CancelPotPlacement;
            CancelPotPlacement();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelPotPlacement();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelPotPlacement();
        }

        private void CancelPotPlacement() => placementFinger = null;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnPlantCreated(object value)
        {
            if (autoRule && currentPlayer != null && value is Plant plant && plant.board == board)
                currentPlayer.Action(plant);
        }

        internal void RefreshPlayerNames()
        {
            player1.Name = streamerMode ? "挑战者" : "玩家A";
            player2.Name = streamerMode ? "主播" : "玩家B";
            if (player1.textMesh != null) player1.textMesh.text = player1.Name;
            if (player2.textMesh != null) player2.textMesh.text = player2.Name;
        }

        internal void AdvanceReferee(UIButton button)
        {
            if (!M16WorldPointer.CanPlay) return;
            if (autoRule)
            {
                currentPlayer?.OnRoundEnd();
                return;
            }

            autoRule = true;
            player1.OnRoundStart();
            var label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label != null) label.text = "结束回合";
            InitBoard.Instance?.CreateCard(256);
        }

        public void HardMode(UIButton button)
        {
            if (board == null || Board.Instance != board || !M16WorldPointer.CanPlay
                || redPotPositions.Count > 0)
                return;

            int column = board.columnNum - 1;
            foreach (int row in new[] { 1, 4 })
            {
                var cell = new Vector2Int(column, row);
                var oldPot = FindPot(cell);
                if (oldPot == null || !ScaryPotManager.TryCreateLeaderPot(column, row)) continue;

                // Retire the original pot after registering its replacement.
                oldPot.thePlantType = -1;
                oldPot.theZombieType = -1;
                oldPot.Die();
                redPotPositions.Add(cell);
            }

            if (redPotPositions.Count == 0) return;
            InGameText.Instance?.ShowText("危机模式已开启，红色罐子开出的僵尸品质概率大幅提高", 5f);
            if (button != null) Destroy(button.gameObject);
        }

        private ScaryPot FindPot(Vector2Int cell)
        {
            foreach (var entry in board.griditemArray)
                if (entry != null && entry.TryGetComponent<ScaryPot>(out var pot)
                    && pot.theItemColumn == cell.x && pot.theItemRow == cell.y)
                    return pot;
            return null;
        }

        public bool OnZombieNearLine(Zombie zombie)
        {
            if (zombie == null || zombie.board != board || zombie.theStatus == 1 || zombie.isMindControlled)
                return false;
            zombie.SetGold();
            if (redPotPositions.Count > 0 && TypeMgr.IsLeaderZombie(zombie.theZombieType))
            {
                foreach (var cell in redPotPositions)
                    if (FindPot(cell) == null) ScaryPotManager.TryCreateLeaderPot(cell.x, cell.y);
            }
            if (currentPlayer != null && !currentPlayer.zombiePassed)
            {
                currentPlayer.zombiePassed = true;
                currentPlayer.nextPlayer.actionCount++;
                InGameText.Instance?.ShowText($"有僵尸过线了，{currentPlayer.nextPlayer.Name}获得1次行动次数", 2f, -400f);
            }
            return true;
        }

        private void RandomCardUpdate()
        {
            var hud = ControlsHud;
            if (hud == null || hud.cards == null) return;
            randomCardPool ??= ScaryPotManager.GetRandomCardPool();
            if (randomCardPool.Count == 0) return;
            var heldCard = Mouse.Instance != null ? Mouse.Instance.theCardOnMouse : null;
            foreach (var card in hud.cards)
            {
                if (card == null || card == heldCard || card is SpecialCard || card is DroppedCard) continue;
                card.ChangeCardSprite(randomCardPool[Random.Range(0, randomCardPool.Count)]);
            }
        }

        private void Update()
        {
            if (board == null || Board.Instance != board || board.over || board.droppedAwardOrOver || !M16WorldPointer.CanPlay)
            {
                placementFinger = null;
                return;
            }
            if (!Application.isMobilePlatform)
            {
                if (Input.GetKeyDown(KeyCode.O)) randomCard = !randomCard;
                if (Input.GetKeyDown(KeyCode.I)) rightPutPot = !rightPutPot;
                if (Input.GetKeyDown(KeyCode.U)) ClearPlants();
                if (Input.GetKeyDown(KeyCode.Y)) ClearZombies();
                if (autoRule && Input.GetKeyDown(KeyCode.Return)) currentPlayer?.OnRoundEnd();
            }
            if (randomCard) RandomCardUpdate();
            if (rightPutPot) UpdatePotPlacement();
            else placementFinger = null;
        }

        internal void ClearPlants()
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
                if (plant != null) plant.Die();
        }

        internal void ClearZombies()
        {
            foreach (var zombie in Lawnf.GetAllZombies(board))
                if (zombie != null) zombie.Die();
        }

        private void UpdatePotPlacement()
        {
            var mouse = Mouse.Instance;
            if (mouse != null && (mouse.theItemOnMouse != null || mouse.theCardOnMouse != null))
            {
                CancelPotPlacement();
                return;
            }
            if (!Application.isMobilePlatform && M16WorldPointer.TouchCount == 0 && !placementFinger.HasValue)
            {
                if (Input.GetMouseButtonDown(1)
                    && TryGetEmptyPotCell(M16WorldPointer.MouseId, Input.mousePosition, false, out var cell))
                    PlacePot(cell);
                return;
            }
            if (M16WorldPointer.TouchCount > 1)
            {
                CancelPotPlacement();
                return;
            }
            if (placementFinger.HasValue)
            {
                int finger = placementFinger.Value;
                float tapRadius = RetinaPointerInput.TapRadius;
                if (!M16WorldPointer.TryRead(finger, out var screen, out var phase) || phase == TouchPhase.Canceled
                    || (screen - placementStart).sqrMagnitude > tapRadius * tapRadius)
                {
                    CancelPotPlacement();
                }
                else if (phase == TouchPhase.Ended)
                {
                    CancelPotPlacement();
                    if (TryGetEmptyPotCell(finger, screen, true, out var cell) && cell == placementCell)
                        PlacePot(cell);
                }
                return;
            }
            if (M16WorldPointer.TryGetPressedLawnPointer(out int id, out var position) && id >= 0
                && TryGetEmptyPotCell(id, position, true, out var startCell))
            {
                placementFinger = id;
                placementStart = position;
                placementCell = startCell;
            }
        }

        private bool TryGetEmptyPotCell(int pointer, Vector2 screen, bool touch, out Vector2Int cell)
        {
            cell = default;
            if (!M16WorldPointer.CanBeginOnLawn(pointer, screen) || board.SceneLayout == null
                || !M16WorldPointer.TryToWorld(Camera.main, screen, 0f, out var world)
                || !board.SceneLayout.TryWorldToCell(world, out int column, out int row))
                return false;
            if (board.griditemArray.Any(item => item != null && item.TryGetComponent<GridItem>(out var gridItem)
                && gridItem.theItemColumn == column && gridItem.theItemRow == row))
                return false;
            if (touch && Physics2D.OverlapPointAll(world).Any(hit => hit.GetComponentInParent<CardUI>() != null
                || hit.GetComponentInParent<Plant>() != null || hit.GetComponentInParent<Coin>() != null))
                return false;
            cell = new Vector2Int(column, row);
            return true;
        }

        private static void PlacePot(Vector2Int cell) =>
            ScaryPotManager.CreateScaryPot(ScaryPotManager.GetRandomZombieType(), cell.x, cell.y);
    }
}
