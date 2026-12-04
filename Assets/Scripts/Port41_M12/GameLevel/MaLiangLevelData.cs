using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel
{
    public class MaLiangLevelData : ChallengeLevelData, IDisposable
    {
        public enum MaLiangMode
        {
            Standard = 0,
            Abstract = 1,
            Custom = 2
        }

        public class SpriteData
        {
            public Sprite sprite;
            public float similarity;
            public float strength;
            public float maxValue;
            public float minValue;

            public SpriteData(Sprite sprite, float similarity, float strength, float maxValue = 1f, float minValue = -0.1f)
            {
                this.sprite = sprite;
                this.similarity = similarity;
                this.strength = strength;
                this.maxValue = maxValue;
                this.minValue = minValue;
            }
        }

        private const float UndrawnMultiplier = 0.01f;
        private const string DrawingPrefab = "ui/prefabs/MaLiangMenu";
        private const string ChoicePrefab = "ui/prefabs/MultipleChoiceMenu";
        private static readonly Dictionary<int, int> StartingCardCosts = new Dictionary<int, int> { { (int)PlantType.LilyPad, 25 } };
        private readonly Dictionary<PlantType, SpriteData> spriteDictionary = new Dictionary<PlantType, SpriteData>();
        private readonly Dictionary<ZombieType, SpriteData> zombieSpriteDictionary = new Dictionary<ZombieType, SpriteData>();
        private MaLiangMode mode;
        private MaLiangModeInput modeInput;
        private Board owningBoard;

        protected override ChallengeLevel Level => ChallengeLevel.MaLiang;
        public override int MaxWave => 40;
        public override string Name => "神笔马良";
        public override PlantType PlantUnlockedIfPassedThisLevel => (PlantType)210;
        public override List<PlantType> PreselectCards => new List<PlantType> { PlantType.LilyPad };
        public override Dictionary<int, int> PlantCostOverrides => StartingCardCosts;
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)105, (ZombieType)110, (ZombieType)215
        };

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            Dispose();
            mode = MaLiangMode.Standard;
            MaLiangLocalRequest.WarmUpCoreMLAsync();
            if (board == null) return;
            owningBoard = board;
            board.disableSelectCard = true;
            board.boardTag.isSuperRandom = true;
            board.boardTag.enableAllTravelPlant = true;
            board.DieEvent.AddListener(Dispose);
            var travel = TravelMgr.Instance;
            travel?.GetNormalBuff(1000);
            travel?.GetNormalBuff(18);
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            if (board == null) return;
            EnsureStartingCards(board);
            var menu = PushChoice(MenuHost);
            if (menu == null) return;
            menu.RegisterWindow(3);
            menu.CenterWindows();
            menu.SetCancelable(false);
            menu.SetRefreshable(false);
            menu.RegisterOption("标准模式", "画出植物或魅惑僵尸，画笔等级影响数值。", () => Select(MaLiangMode.Standard), PlantType.Nothing);
            menu.RegisterOption("抽象模式", "将自己的画作显示为召唤单位的外观。", () => Select(MaLiangMode.Abstract), PlantType.Nothing);
            menu.RegisterOption("定制模式", "为已种下的植物绘制自定义贴图。", () => Select(MaLiangMode.Custom), PlantType.Nothing);

            void Select(MaLiangMode selection)
            {
                menu.PopMenu();
                BeginMode(board, selection);
            }
        }

        internal void BeginMode(Board board, MaLiangMode selection)
        {
            if (board == null) return;
            mode = selection;
            if (mode == MaLiangMode.Custom)
            {
                var hud = InGameUIMgr.Instance;
                if (hud != null)
                {
                    foreach (var packet in (GameObject[])hud.cardOnBank.Clone())
                    {
                        if (packet == null || !packet.TryGetComponent<CardUI>(out var card)) continue;
                        var ui = MenuHost as InGameUI;
                        if (ui == null || !ui.RemoveCardFromBank(card, true))
                            hud.RemoveCardFromBank(packet);
                    }
                }
                if (board.TryGetComponent<InitBoard>(out var init))
                    for (int i = 0; i < 14; i++)
                        init.CreateCard((int)PlantType.Present, true, true, reuseExisting: false);
                var parent = MenuHost != null ? MenuHost.transform : GameAPP.canvasUp?.transform;
                GetModeInput(board).ConfigureCustom(parent, () => OpenCustomSelection(board));
                return;
            }

            EnsureStartingCards(board);
            CreateBrush(board, "木头", 100, 3f, 1f, -0.1f);
            CreateBrush(board, "白银", 300, 7.5f, 3f, -0.3f);
            CreateBrush(board, "黄金", 1000, 30f, 5f, -0.5f);
            CreateBrush(board, "钻石", 5000, 50f, 9f, -0.9f);
        }

        private void EnsureStartingCards(Board board)
        {
            if (board.TryGetComponent<InitBoard>(out var init))
                foreach (var seed in PreselectCards)
                    init.CreateCard(seed, true, true);
            else
                foreach (var seed in PreselectCards)
                    InGameUIMgr.Instance?.CreateAndAddCard((int)seed, quick: true);
        }

        private void CreateBrush(Board board, string material, int cost, float cooldown, float maxValue, float minValue)
        {
            var hud = InGameUIMgr.Instance;
            if (hud == null) return;
            var card = SpecialCard.GetCard(FunctionCardType.InfoCard);
            if (card == null) return;
            card.name = material + "神笔";
            if (card.transform.Find("Text")?.GetComponent<TMP_Text>() is TMP_Text title)
                title.text = material + "\n神笔";
            if (card.transform.Find("Cost")?.GetComponent<TMP_Text>() is TMP_Text price)
                price.text = cost.ToString();

            card.theSeedCost = cost;
            card.cool = true;
            card.DeferCooldown = true;
            card.fullCD = card.CD = cooldown;
            card.onClickedThis = brush => OpenRecognition(board, cost, maxValue, minValue, brush);
            hud.AddCardToBank(card.gameObject);
            if (!card.isSelected) UnityEngine.Object.Destroy(card.gameObject);
        }

        private static BaseMenu MenuHost =>
            InGameUI.Instance != null && InGameUI.Instance.isActiveAndEnabled ? InGameUI.Instance : null;

        private static MultipleChoiceMenu PushChoice(BaseMenu host)
        {
            if (host != null)
                return host.PushPrefab(Resources.Load<GameObject>(ChoicePrefab)) as MultipleChoiceMenu;
            return UIModalInput.BlocksWorldInput
                ? null : UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out _);
        }

        private static MaLiangMenu PushDrawing(BaseMenu host)
        {
            if (host != null)
                return host.PushPrefab(Resources.Load<GameObject>(DrawingPrefab)) as MaLiangMenu;
            return UIModalInput.BlocksWorldInput
                ? null : UIResourcesLoader.Push<MaLiangMenu>(UIType.MaLiangMenu, out _);
        }

        internal bool OpenRecognition(Board board, int cost = 0, float maxValue = 1f, float minValue = -0.1f,
            SpecialCard brush = null)
        {
            if (board == null || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return false;
            if (board.theSun < cost)
            {
                GameAPP.PlaySound(26);
                (InGameText.Instance ?? InGameText.EnsureToastHost())?.ShowText("阳光不足", 2f, -400f);
                return false;
            }
            var menu = PushDrawing(MenuHost);
            if (menu == null) return false;
            GameAPP.PlaySound(25);
            menu.PauseBattle(board);
            menu.OnParsed += result =>
            {
                if (board == null || board.theSun < cost || result?.appearance.valid != true || !result.recognized) return;
                var drawing = menu.CreateSprite();
                if (!ApplyRecognition(board, result, drawing, maxValue, minValue))
                {
                    MaLiangModeInput.ReleaseDrawing(drawing);
                    return;
                }

                board.UseSun(cost);
                if (brush != null) brush.StartCooldown();
                menu.PopMenu();
                FinishReward(result);
            };
            return true;
        }

        internal bool ApplyRecognition(Board board, MaLiangRecognitionResult result, Sprite drawing,
            float maxValue = 1f, float minValue = -0.1f)
        {
            if (board == null || result?.appearance.valid != true || !result.recognized) return false;
            var layout = board.SceneLayout;
            Vector2 drop = layout != null ? layout.CellToWorld(layout.Columns / 2, layout.Rows / 2) : Vector2.zero;
            drop.y += 0.7f;
            bool abstractMode = mode == MaLiangMode.Abstract;
            var data = new SpriteData(drawing, result.similarity, result.strength, maxValue, minValue);
            if (result.isZombie)
            {
                if (GameAPP.zombiePrefab[result.Type] == null) return false;
                var card = Lawnf.CreateZombieCardCard(result.zombieType, drop, worldPickup: true);
                if (card == null) return false;
                zombieSpriteDictionary[result.zombieType] = data;
                card.onSetZombie = zombie =>
                {
                    ModifyZombie(zombie, data.similarity, data.strength, data.maxValue, data.minValue);
                    if (abstractMode) SetAbstractZombie(zombie, data.sprite);
                };
            }
            else
            {
                if (GameAPP.plantPrefab[result.Type] == null) return false;
                var card = Lawnf.SetDroppedCard(drop, result.plantType, 0);
                if (card == null) return false;
                card.lifeTime = 0f;
                card.AllowsSpecialSeed = true;
                spriteDictionary[result.plantType] = data;
                card.plantAction = plant => ApplyPlantDrawing(plant, data, abstractMode);
                if (result.similarity < 0.7f && CreateZombie.Instance != null)
                {
                    for (int row = 0; row < board.roadNum; row++)
                    {
                        CreateZombie.Instance.SetZombie(0, row, 105, 9.9f);
                        CreateZombie.Instance.SetZombie(0, row, 110, 9.9f);
                        if (board.theWave >= 30) CreateZombie.Instance.SetZombie(0, row, 215, 9.9f);
                    }
                }
            }
            GetModeInput(board).RememberDrawing(drawing);
            return true;
        }

        private static void FinishReward(MaLiangRecognitionResult result)
        {
            string name = result.isZombie ? Lawnf.GetName(result.zombieType) : AlmanacMgr.GetPlantName(result.Type);
            foreach (var candidate in result.candidates)
            {
                if (candidate.type != result.Type || candidate.isZombie != result.isZombie) continue;
                if (!string.IsNullOrEmpty(candidate.name)) name = candidate.name;
                break;
            }

            string message = $"获得{(result.isZombie ? "魅惑僵尸" : "植物")}：{name}\n强度 = {result.strength:F2}\n相似度 = {result.similarity:P1}";
            if (!result.isZombie && result.similarity < 0.7f)
                message += "\n画作相似度太低，惊动了一群僵尸前来进攻";
            (InGameText.Instance ?? InGameText.EnsureToastHost())?.ShowText(message, 4f, -400f);
        }

        private MaLiangModeInput GetModeInput(Board board)
        {
            if (modeInput == null || modeInput.gameObject != board.gameObject)
            {
                if (!board.TryGetComponent<MaLiangModeInput>(out modeInput))
                    modeInput = board.gameObject.AddComponent<MaLiangModeInput>();
            }
            return modeInput;
        }

        public virtual void Dispose()
        {
            if (owningBoard != null) owningBoard.DieEvent.RemoveListener(Dispose);
            owningBoard = null;
            if (modeInput != null) modeInput.Release();
            modeInput = null;
            spriteDictionary.Clear();
            zombieSpriteDictionary.Clear();
            MaLiangLocalRequest.ReleaseCoreML();
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            if (plant == null || plant.thePlantType == (int)PlantType.Present || mode == MaLiangMode.Standard) return;

            // CreatePlant has just reset the speed for the newly placed or relocated unit.
            plant.GetExtraState().maLiangSpeedMultiplier = 1f;
            ApplyStoredPlantDrawing(plant);
        }

        private void ApplyStoredPlantDrawing(Plant plant)
        {
            if (spriteDictionary.TryGetValue((PlantType)plant.thePlantType, out var drawing))
                ApplyPlantDrawing(plant, drawing, true);
            else if (mode == MaLiangMode.Custom)
            {
                var state = plant.GetExtraState();
                plant.thePlantSpeed *= UndrawnMultiplier / state.maLiangSpeedMultiplier;
                state.maLiangSpeedMultiplier = UndrawnMultiplier;
                state.maLiangDamageMultiplier = UndrawnMultiplier;
                plant.ModifyDamage(PlantDamageAdder.MaLiang, 0f);
                MaLiangModeInput.HideOriginalVisuals(plant.gameObject);
            }
        }

        private static void ApplyPlantDrawing(Plant plant, SpriteData data, bool showDrawing)
        {
            if (plant == null) return;
            ModifyPlant(plant, data.similarity, data.strength, data.maxValue, data.minValue);
            foreach (var animator in plant.GetComponentsInChildren<Animator>(true))
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (showDrawing) SetAbstractPlant(plant, data.sprite);
        }

        public static void ModifyPlant(Plant plant, float similarity, float strength, float maxValue, float minValue)
        {
            if (plant == null) return;
            float speed = Mathf.Max(0.1f, SimilarityMultiplier(similarity, maxValue, minValue));
            float damage = StrengthMultiplier(strength, maxValue, minValue);
            var state = plant.GetExtraState();
            plant.thePlantSpeed *= speed / state.maLiangSpeedMultiplier;
            state.maLiangSpeedMultiplier = speed;
            state.maLiangDamageMultiplier = 1f;
            plant.ModifyDamage(PlantDamageAdder.MaLiang, damage - 1f);
        }

        public static void ModifyZombie(Zombie zombie, float similarity, float strength, float maxValue, float minValue)
        {
            if (zombie == null) return;
            zombie.maLiangSpeed = SimilarityMultiplier(similarity, maxValue, minValue);
            float health = StrengthMultiplier(strength, maxValue, minValue);
            zombie.theAttackDamage = (int)(zombie.theAttackDamage * health);
            Lawnf.SetZombieHealth(zombie, health);
        }

        private static float SimilarityMultiplier(float similarity, float maxValue, float minValue) => similarity >= 0.8f
            ? Mathf.Lerp(1f, 1f + maxValue, (similarity - 0.8f) / 0.2f)
            : 1f + Mathf.Lerp(minValue, 1f, similarity / 0.8f);

        private static float StrengthMultiplier(float strength, float maxValue, float minValue) => strength >= 3.5f
            ? Mathf.Lerp(1f, 1f + maxValue, (strength - 3.5f) / 1.5f)
            : Mathf.Lerp(1f + minValue, 1f, (strength - 1f) / 2.5f);

        private void OpenCustomSelection(Board board)
        {
            if (board == null || UIModalInput.BlocksWorldInput) return;
            var plants = Lawnf.GetPlants(-1, board, alloc: true);
            // A drawing is stored per plant type. Several plants of the same
            // type share one option, including Puff-shrooms from one gift.
            var plantTypes = new HashSet<int>();
            plants.RemoveAll(plant => plant == null || !plant.gameObject.activeInHierarchy ||
                plant.thePlantType == (int)PlantType.Present || MaLiangModeInput.FindVisual(plant.gameObject) == null ||
                !plantTypes.Add(plant.thePlantType));
            if (plants.Count == 0)
            {
                InGameText.Instance?.ShowText("请先种下要绘制贴图的植物", 2f, -400f);
                return;
            }
            if (plants.Count == 1)
            {
                OpenCustomDrawing(MenuHost, board, (PlantType)plants[0].thePlantType);
                return;
            }
            var chooser = PushChoice(MenuHost);
            if (chooser == null) return;
            chooser.RegisterWindow(3);
            chooser.CenterWindows();
            chooser.SetCancelable(true);
            chooser.SetRefreshable(false, enableTurnPage: true);
            foreach (Plant plant in plants)
            {
                var type = (PlantType)plant.thePlantType;
                chooser.RegisterOption(AlmanacMgr.GetPlantName((int)type),
                    $"第 {plant.thePlantRow + 1} 行，第 {plant.thePlantColumn + 1} 列",
                    () => OpenCustomDrawing(chooser, board, type), type,
                    previewSprite: Round17MenuBindings.GetPlantPortrait((int)type));
            }
        }

        private void OpenCustomDrawing(BaseMenu host, Board board, PlantType type)
        {
            var drawing = PushDrawing(host);
            if (drawing == null) return;
            drawing.TargetPlantType = type;
            drawing.PauseBattle(board);
            drawing.OnParsed += result =>
            {
                if (board == null || result?.appearance.valid != true || !result.recognized || result.plantType != type) return;
                var sprite = drawing.CreateSprite();
                if (sprite == null) return;
                GetModeInput(board).RememberDrawing(sprite);
                spriteDictionary[type] = new SpriteData(sprite, result.similarity, result.strength, 9f, -0.9f);
                foreach (var plant in Lawnf.GetPlants((int)type, board, alloc: true))
                    if (plant != null) ApplyStoredPlantDrawing(plant);

                drawing.PopMenu();
                if (host is MultipleChoiceMenu chooser) chooser.PopMenu();
                InGameText.Instance?.ShowText($"已替换贴图：{AlmanacMgr.GetPlantName((int)type)}\n相似度 = {result.similarity:P1}",
                    4f, -400f);
            };
        }

        public static void SetAbstractPlant(Plant plant, Sprite sprite, bool ownsSprite = false)
        {
            if (plant == null || sprite == null) return;
            if (ownsSprite && plant.board != null && plant.board.TryGetComponent<MaLiangModeInput>(out var session))
                session.ReplaceDrawing(plant.gameObject, sprite);
            else MaLiangModeInput.DisplayDrawing(plant.gameObject, sprite);
        }

        public static void SetAbstractZombie(Zombie zombie, Sprite sprite)
        {
            if (zombie != null && sprite != null)
                MaLiangModeInput.DisplayDrawing(zombie.gameObject, sprite);
        }

        public static void SpriteAnim(Transform transform)
        {
            if (transform != null) transform.localScale = Vector3.one;
        }
    }
}
