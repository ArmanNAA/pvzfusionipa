using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public partial class Mouse : MonoBehaviour
{
    private void Start()
    {
        if (Instance == null) Instance = this;
        CursorChange.SetDefaultCursor();
    }

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        LightUpPlantUnderMouse();
    }

    private void LightUpPlantUnderMouse()
    {
        if (theItemOnMouse == null) return;
        var hits = Physics2D.RaycastAll(WorldPointerPosition, Vector2.zero);
        foreach (var h in hits)
        {
            if (h.collider != null && h.collider.CompareTag("Plant") && h.collider.TryGetComponent<Plant>(out var p))
                p.FlashOnce();
        }
        foreach (var p in GetPlantsOnMouse()) if (p != null) p.FlashOnce();
    }

    private void AddNewCard(PlantType theSeedType)
    {
        if (InitBoard.Instance != null) InitBoard.Instance.CreateCard(theSeedType, true, true);
    }

    private void ChangeCardSprite(PlantType theSeedType, CardUI card)
    {
        if (card == null) return;
        card.theSeedType = (int)theSeedType;
        if (card.transform.childCount > 0)
        {
            var img = card.transform.GetChild(0).GetComponent<Image>();
            var sprite = GameAPP.spritePrefab[(int)theSeedType];
            if (img != null && sprite != null) img.sprite = sprite;
        }
    }

    public void ClickZombieCard(IZECard card) => ClickOnIZECard(card);

    private void RemovePlantWithShovel(Plant plant)
    {
        if (plant == null) return;
        if ((plant.firstFusionParent < 0 || plant.secondFusionParent < 0)
            && plant.thePlantType is (int)PlantType.GatlingPea or (int)PlantType.FireGloom or (int)PlantType.IceGloom
            && plant.board != null
            && (plant.board.boardTag.isDixMix || GameAPP.developerMode || Lawnf.TravelAdvanced(AdvBuff.拆分)))
        {
            DisassemblePlant(plant);
            return;
        }
        Shovel.RemovePlant(plant);
    }

    public bool DisassemblePlant(Plant plant, bool force = false)
    {
        if (plant == null || plant.board == null) return false;
        Board activeBoard = plant.board;
        bool free = force || GameAPP.developerMode || activeBoard.boardTag.isDixMix;
        if (!free && !Lawnf.TravelAdvanced(AdvBuff.拆分)) return false;

        int first = plant.firstFusionParent;
        int second = plant.secondFusionParent;
        if (first < 0 || second < 0)
        {
            (PlantType left, PlantType right) parents;
            switch ((PlantType)plant.thePlantType)
            {
                case PlantType.GatlingPea: parents = (PlantType.Peashooter, PlantType.SplitPea); break;
                case PlantType.FireGloom: parents = (PlantType.FireFume, PlantType.GloomShroom); break;
                case PlantType.IceGloom: parents = (PlantType.IceFumeShroom, PlantType.GloomShroom); break;
                default:
                    if (!MixData.TryGetDisMix((PlantType)plant.thePlantType, out parents)) return false;
                    break;
            }
            first = (int)parents.left;
            second = (int)parents.right;
        }

        const int sunCost = 500;
        if (!free && activeBoard.theSun < sunCost)
        {
            InGameText.Instance?.EnableText("拆解需要500阳光", 5f);
            return false;
        }

        Vector2 position = (plant.shadow != null ? plant.shadow.transform.position : plant.transform.position)
            + Vector3.up * 0.5f;
        var cardTypes = new List<int> { first, second };
        if (plant.thePlantType == (int)PlantType.CobCannon && cardTypes.Contains((int)PlantType.Cornpult))
            cardTypes.Add((int)PlantType.Cornpult);
        if (plant.thePlantType == (int)PlantType.SpruceBallista && cardTypes.Contains((int)PlantType.SpruceShooter))
            cardTypes.Add((int)PlantType.SpruceShooter);

        var cards = new List<DroppedCard>();
        foreach (int cardType in cardTypes)
        {
            var card = Lawnf.SetDroppedCard(position, (PlantType)cardType);
            if (card == null)
            {
                foreach (var spawned in cards)
                    Destroy(spawned.gameObject);
                return false;
            }
            cards.Add(card);
        }

        plant.Die((int)DieReason.ByDisMix);
        if (!free) activeBoard.UseSun(sunCost);
        var glove = GameObject.Find("Glove");
        if (glove != null && glove.TryGetComponent<GloveMgr>(out var manager))
            manager.StartCooldown(free ? 10f : 20f);
        GameAPP.PlaySound(23);
        return true;
    }

    private List<Zombie> GetZombiesOnMouse()
    {
        var list = new List<Zombie>();
        foreach (var h in Physics2D.RaycastAll(WorldPointerPosition, Vector2.zero))
            if (h.collider != null && h.collider.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !list.Contains(z))
                list.Add(z);
        return list;
    }

    private void Bejeweled1(CardUI card)
    {
        if (card == null || Board.Instance == null) return;
        if (BejeweledManager.Instance != null && Board.Instance.theSun >= card.theSeedCost)
        {
            Board.Instance.UseSun(card.theSeedCost);
            BejeweledManager.Instance.RefrashBejeweldPlant();
            ClearItemOnMouse();
            GameAPP.PlaySound((int)SoundType.PlantGrow, 0.5f, 1.0f);
        }
        else Single(card);
    }

    private bool BilliardBall2(CardUI card)
    {
        var lawn = Board.Instance;
        var type = (PlantType)card.theSeedType;
        if (type == PlantType.ObsidianWallNut)
        {
            if (card.isAvailable && !card.disabled && BilliardManager.Instance != null &&
                BilliardManager.Instance.billiardRod != null && BilliardManager.Instance.billiardRod.Upgrade())
            {
                lawn.UseSun(card.theSeedCost);
                card.disabled = true;
            }
            return true;
        }

        string path;
        switch (type)
        {
            case PlantType.StarFruit: path = "Items/BigStar"; break;
            case PlantType.SuperStar: path = "Items/BigSuperStar"; break;
            case PlantType.UltimateStar: path = "Items/BigUltimateStar"; break;
            default: return false;
        }
        if (!card.isAvailable || card.disabled || !M16WorldPointer.CanPlay) return true;

        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null || !prefab.TryGetComponent<BigStar>(out _)) return true;
        var meteor = Object.Instantiate(prefab, lawn.transform, false).GetComponent<BigStar>();
        meteor.BeginBilliardPurchase(lawn);
        lawn.UseSun(card.theSeedCost);
        card.CD = 0f;
        card.isAvailable = false;
        return true;
    }

    private static bool IsHammerEffectCard(CardUI card) =>
        GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.HammerZombie2
        && card.thePlantType is PlantType.CherryBomb or PlantType.IceShroom or PlantType.Jalapeno;

    private bool HammerClick(CardUI card)
    {
        if (card == null || Hammer.Instance == null || Board.Instance == null) return false;
        PlantType type = (PlantType)card.theSeedType;
        if (type != PlantType.CherryBomb && type != PlantType.IceShroom && type != PlantType.Jalapeno)
            return false;
        if (card.disabled || !card.isAvailable)
        {
            GameAPP.PlaySound(26);
            return true;
        }
        if (Hammer.Instance.SwitchType(card.theSeedType)) Board.Instance.UseSun(card.theSeedCost);
        return true;
    }

    private void ReinforcePlant()
    {
        var plants = GetPlantsOnMouse();
        if (plants.Count == 0 && PointerOnLawn)
        {
            foreach (var p in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
                if (p != null && p.thePlantHealth > 0) plants.Add(p);
        }
        if (theItemOnMouse != null) UnityEngine.Object.Destroy(theItemOnMouse);
        ClearItemOnMouse();
        if (plants.Count > 0 && Money.Instance != null)
            Money.Instance.ReinforcePlant(plants[0]);
    }

    private Plant SetPlantFromCard(int column, int row, PlantType type)
    {
        if (CreatePlant.Instance == null) return null;
        var go = CreatePlant.Instance.SetPlant(column, row, (int)type);
        return go != null ? go.GetComponent<Plant>() : null;
    }

    private void SetPlantLevel(Plant plant)
    {
        if (plant == null) return;
        plant.Upgrade(1, true, false);
        plant.ModifyDamage(PlantDamageAdder.Level, 0.25f, true);
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.RandomCloud, plant.transform.position, plant.thePlantRow);
    }

    // Each packet keeps the ID of the plant on the lawn. Its face and price advertise the next stage.
    private readonly struct ShootingStage
    {
        internal readonly int type, price;
        private readonly int health, damage;
        private readonly float interval, production, speed, speedBonus;

        internal ShootingStage(int type, int price = 100, float interval = 0f, float production = 0f,
            int health = 0, int damage = 0, float speed = 1f, float speedBonus = 0f)
        {
            this.type = type;
            this.price = price;
            this.interval = interval;
            this.production = production;
            this.health = health;
            this.damage = damage;
            this.speed = speed;
            this.speedBonus = speedBonus;
        }

        internal void Apply(Plant plant)
        {
            if (interval > 0f) plant.thePlantAttackInterval = interval;
            if (production > 0f) plant.thePlantProduceInterval = production;
            if (health > 0) plant.thePlantHealth = plant.thePlantMaxHealth = health;
            if (damage > 0) plant.GetExtraState().baseAttackDamageOverride = damage;
            plant.thePlantSpeed = plant.thePlantSpeed * speed + speedBonus;
        }
    }

    // PC Mouse.Shooting1 through Shooting5. ShootingAll uses the first three sets together.
    private static readonly (int group, ShootingStage[] stages)[] ShootingRoutes =
    {
        (1, new[]
        {
            new ShootingStage(0),
            new ShootingStage(1030, interval: 1f),
            new ShootingStage(1090, 200, interval: 0.75f, speedBonus: 0.5f),
            new ShootingStage(1032, 300, interval: 0.5f, speedBonus: 1.5f),
            new ShootingStage(1017, 500, interval: 0.5f, speedBonus: 1.5f),
            new ShootingStage(1005, 1000, interval: 0.5f, speedBonus: 0.5f),
            new ShootingStage(901, 2000, interval: 0.5f, speedBonus: 1.5f)
        }),
        (1, new[]
        {
            new ShootingStage(5),
            new ShootingStage(1012),
            new ShootingStage(1013, 500),
            new ShootingStage(903, 3000)
        }),
        (1, new[]
        {
            new ShootingStage(9),
            new ShootingStage(7, interval: 1f),
            new ShootingStage(1037, 300, interval: 0.75f, speedBonus: 1f),
            new ShootingStage(1046, 1000, interval: 1f),
            new ShootingStage(904, 1500, interval: 1f, speed: 2f),
            new ShootingStage(910, 3000, interval: 1f, speed: 2f)
        }),
        (1, new[]
        {
            new ShootingStage(18),
            new ShootingStage(1053),
            new ShootingStage(1055, 300),
            new ShootingStage(1052, 500),
            new ShootingStage(902, 1500)
        }),
        (1, new[]
        {
            new ShootingStage(23),
            new ShootingStage(1081, interval: 1f),
            new ShootingStage(1104, 300, interval: 0.75f),
            new ShootingStage(909, 3000, interval: 0.5f, damage: 120)
        }),
        (2, new[]
        {
            new ShootingStage(3),
            new ShootingStage(1027),
            new ShootingStage(1039, 500, health: 16000),
            new ShootingStage(913, 2500, health: 100000)
        }),
        (2, new[]
        {
            new ShootingStage(6),
            new ShootingStage(1035, interval: 0.5f, speed: 3f),
            new ShootingStage(908, 3000, interval: 0.2f, speed: 8f)
        }),
        (2, new[]
        {
            new ShootingStage(26),
            new ShootingStage(32, 300, interval: 2f),
            new ShootingStage(1121, interval: 1.5f),
            new ShootingStage(1126, 1000, interval: 0.75f, speed: 2f),
            new ShootingStage(914, 3000, interval: 0.5f, speed: 3f)
        }),
        (2, new[]
        {
            new ShootingStage(28),
            new ShootingStage(1120),
            new ShootingStage(1123, 500, interval: 12f),
            new ShootingStage(1132, 1000, interval: 12f),
            new ShootingStage(915, 4000, interval: 12f)
        }),
        (2, new[]
        {
            new ShootingStage(30),
            new ShootingStage(1128),
            new ShootingStage(916, 1500, speed: 3f)
        }),
        (3, new[]
        {
            new ShootingStage(1),
            new ShootingStage(1033, health: 6000, production: 10f),
            new ShootingStage(1006, 500, health: 6000, production: 1f),
            new ShootingStage(905, 2000, health: 12000)
        }),
        (3, new[]
        {
            new ShootingStage(8),
            new ShootingStage(1147),
            new ShootingStage(900, 1000),
            new ShootingStage(917, 2500)
        }),
        (3, new[]
        {
            new ShootingStage(14),
            new ShootingStage(1058, interval: 0.75f, speed: 1.5f),
            new ShootingStage(1047, 750, interval: 0.75f, speed: 1.5f),
            new ShootingStage(918, 25),
            new ShootingStage(919, 2500, interval: 0.75f, speed: 1.5f)
        }),
        (3, new[]
        {
            new ShootingStage(17),
            new ShootingStage(1063, interval: 0.2f, speed: 5f),
            new ShootingStage(1074, 1000, interval: 0.3f, damage: 500, speed: 3f),
            new ShootingStage(906, 1500, interval: 0.3f, damage: 2000, speed: 3f)
        }),
        (3, new[]
        {
            new ShootingStage(24),
            new ShootingStage(1088),
            new ShootingStage(1110, 500, health: 8000),
            new ShootingStage(911, 1000, health: 16000),
            new ShootingStage(922, 2000, health: 16000)
        }),
        (4, new[]
        {
            new ShootingStage(0),
            new ShootingStage(1030, damage: 30),
            new ShootingStage(1032, 200, damage: 40),
            new ShootingStage(1168, 500, damage: 50),
            new ShootingStage(1161, 500, damage: 60),
            new ShootingStage(927, 2500, damage: 200)
        }),
        (4, new[]
        {
            new ShootingStage(8),
            new ShootingStage(1045),
            new ShootingStage(928, 2000)
        }),
        (4, new[]
        {
            new ShootingStage(9),
            new ShootingStage(1024, 500, interval: 0.2f),
            new ShootingStage(1038, 200, interval: 0.2f, damage: 40),
            new ShootingStage(1042, 300, interval: 0.2f, damage: 80),
            new ShootingStage(930, 2000)
        }),
        (4, new[]
        {
            new ShootingStage(25),
            new ShootingStage(1100),
            new ShootingStage(1157, 300),
            new ShootingStage(924, 2000)
        }),
        (5, new[]
        {
            new ShootingStage(3),
            new ShootingStage(1048, health: 8000),
            new ShootingStage(931, 2000)
        }),
        (5, new[]
        {
            new ShootingStage(7),
            new ShootingStage(1037, interval: 1f, damage: 80),
            new ShootingStage(1046, 1500, interval: 1f, damage: 80, speedBonus: 0.5f),
            new ShootingStage(904, 3000),
            new ShootingStage(933, 0)
        }),
        (5, new[]
        {
            new ShootingStage(26),
            new ShootingStage(1135, damage: 100, interval: 0.75f, speed: 2f),
            new ShootingStage(1111, 500, damage: 100, interval: 0.75f, speed: 2f),
            new ShootingStage(934, 2500, damage: 500)
        }),
        (5, new[]
        {
            new ShootingStage(30),
            new ShootingStage(1185),
            new ShootingStage(937, 2000)
        }),
    };

    private static bool UsesRoute(ChallengeLevel level, int group)
    {
        switch (level)
        {
            case ChallengeLevel.Shooting:
            case ChallengeLevel.FlagShooting: return group == 1;
            case ChallengeLevel.Shooting2:
            case ChallengeLevel.FlagShooting2: return group == 2;
            case ChallengeLevel.Shooting3:
            case ChallengeLevel.FlagShooting3: return group == 3;
            case ChallengeLevel.ShootingAll: return group <= 3;
            case ChallengeLevel.Shooting4: return group == 4;
            case ChallengeLevel.Shooting5: return group == 5;
            default: return false;
        }
    }

    private static int NextStage(ShootingStage[] stages, int current)
    {
        if (current + 1 < stages.Length) return current + 1;
        // Shooting5 can alternate between its two ultimate fume forms.
        return stages[current].type == 933 ? current - 1 : -1;
    }

    private static void ShowShootingStage(CardUI card, ShootingStage[] stages, int current)
    {
        int next = NextStage(stages, current);
        card.ChangeCardSprite((PlantType)stages[next >= 0 ? next : current].type);
        card.theSeedType = stages[current].type;
        card.theSeedCost = next >= 0 ? stages[next].price : 100;
        card.CD = card.fullCD = 0f;
    }

    internal static void PrepareShootingCards(ChallengeLevel level)
    {
        var bank = InGameUIMgr.Instance;
        if (bank == null || bank.cardOnBank == null || !System.Array.Exists(ShootingRoutes, route => UsesRoute(level, route.group)))
            return;

        var kept = new Dictionary<int, CardUI>();
        foreach (var obj in (GameObject[])bank.cardOnBank.Clone())
        {
            if (obj == null || !obj.TryGetComponent<CardUI>(out var card)) continue;
            bool lily = level == ChallengeLevel.Shooting5 && card.thePlantType == PlantType.LilyPad;
            bool eligible = lily || System.Array.Exists(ShootingRoutes, r => UsesRoute(level, r.group)
                && r.stages[0].type == card.theSeedType);
            if (eligible && !card.isExtra && !kept.ContainsKey(card.theSeedType))
                kept.Add(card.theSeedType, card);
            else bank.RemoveCardFromBank(obj);
        }
        foreach (var route in ShootingRoutes)
        {
            if (!UsesRoute(level, route.group)) continue;
            int initial = route.stages[0].type;
            if (!kept.TryGetValue(initial, out var card))
                card = bank.CreateAndAddCard(initial, quick: true, reuseExisting: false);
            if (card == null) continue;
            card.ChangeCardSprite((PlantType)initial);
            card.theSeedCost = 100;
            card.CD = card.fullCD = 0f;
        }
        if (level == ChallengeLevel.Shooting5)
        {
            if (!kept.TryGetValue((int)PlantType.LilyPad, out var lily))
                lily = bank.CreateAndAddCard((int)PlantType.LilyPad, quick: true);
            if (lily != null) lily.theSeedCost = 0;
        }
    }

    private bool ClickShootingCard(ChallengeLevel level, CardUI card)
    {
        if (card is DroppedCard) return false;
        switch (level)
        {
            case ChallengeLevel.Shooting6: return ShootingData.Shooting6(card);
            case ChallengeLevel.Shooting7: return ShootingData.Shooting7(card);
            case ChallengeLevel.Shooting8: return ShootingData.Shooting8(card);
        }
        foreach (var route in ShootingRoutes)
        {
            if (!UsesRoute(level, route.group)) continue;
            int current = System.Array.FindIndex(route.stages, stage => stage.type == card.theSeedType);
            if (current < 0) continue;
            var board = Board.Instance;
            if (board == null || board.createPlant == null || card.disabled || card.CD < card.fullCD) return true;
            int id = card.theSeedType;
            var plants = Lawnf.GetAllPlants(board);
            var targets = plants.FindAll(p => p != null && p.thePlantHealth > 0 && (p.thePlantType == id
                || id == 3 && p.thePlantType is 1028 or 1029 or 1129 || id == 0 && p.thePlantType == 1020));
            if (targets.Count == 0)
            {
                if (board.theSun < 100) return true;
                int row = 0;
                while (row < board.roadNum && plants.Exists(p => p != null && !p.isFly && p.thePlantHealth > 0
                    && p.thePlantColumn == 0 && p.thePlantRow == row)) row++;
                if (row < board.roadNum && board.createPlant.SetPlant(0, row, route.stages[0].type, isFreeSet: true) != null)
                {
                    board.UseSun(100);
                    card.ChangeCardSprite((PlantType)route.stages[0].type);
                    card.theSeedCost = 100;
                }
                return true;
            }

            int next = NextStage(route.stages, current);
            if (next < 0 || board.theSun < card.theSeedCost) return true;
            bool upgraded = false;
            var upgrade = route.stages[next];
            foreach (var old in targets)
            {
                var placed = board.createPlant.SetPlant(old.thePlantColumn, old.thePlantRow, upgrade.type, isFreeSet: true);
                if (placed == null || !placed.TryGetComponent<Plant>(out var plant)) continue;
                old.Die((int)DieReason.ByMix);
                upgrade.Apply(plant);
                upgraded = true;
            }
            if (upgraded)
            {
                board.UseSun(card.theSeedCost);
                ShowShootingStage(card, route.stages, next);
            }
            return true;
        }
        return false;
    }

    private void Single(CardUI card)
    {
        if (card == null) return;
        var converted = TurnPlantsToNewPlants(card, (PlantType)card.theSeedType, (PlantType)thePlantTypeOnMouse);
        if (converted.Length == 0)
        {
            if (thePlantTypeOnMouse >= 0) AddNewCard((PlantType)thePlantTypeOnMouse);
            ClickOnCard(card);
        }
    }

    private Plant TryChomperPlant()
    {
        if (Board.Instance?.gridSystem != null)
        {
            var grid = Board.Instance.gridSystem.GetGrid(theMouseColumn, theMouseRow);
            if (grid != null)
            {
                foreach (var p in grid.plants)
                {
                    if (p != null && p.thePlantType == 5) { p.SetAttributeCountdown(0f); return p; }
                }
            }
        }
        return SetPlantFromCard(theMouseColumn, theMouseRow, (PlantType)thePlantTypeOnMouse);
    }

    private static UltimateSeaShroom FindUltimateSeaCardTarget(int column, int row, int seed)
    {
        if (seed is not (8 or 10 or 11)) return null;
        foreach (var occupant in Lawnf.Get1x1Plants(column, row))
            if (occupant is UltimateSeaShroom sea && sea.thePlantHealth > 0) return sea;
        return null;
    }

    private static Plant FindFedSeaShroom(int column, int row)
    {
        foreach (Plant plant in Lawnf.Get1x1Plants(column, row))
            if (plant != null && plant.thePlantHealth > 0 && plant is SeaFume or SeaScaedyshroom or IceSeaShroom or DoomSeaShroom or SeaHypno)
                return plant;
        return null;
    }

    public Plant TryEatSeashroom(int column, int row)
    {
        Plant plant = FindFedSeaShroom(column, row);
        switch (plant)
        {
            case SeaFume fume: fume.Eat(); break;
            case SeaScaedyshroom scaredy: scaredy.EatSeashroom(); break;
            case IceSeaShroom ice: ice.Eat(); break;
            case DoomSeaShroom doom: doom.Eat(); break;
            case SeaHypno hypno: hypno.Eat(); break;
        }
        return plant;
    }

    private Plant TryHamburgerPlant(PlantType thePlantType)
    {
        if (Board.Instance?.gridSystem == null) return null;
        foreach (var plant in Lawnf.Get1x1Plants(theMouseColumn, theMouseRow))
        {
            if (plant != null && plant.thePlantType == (int)PlantType.Hamburger
                && plant is Hamburger hamburger && hamburger.AddStage(thePlantType))
                return hamburger;
        }
        return null;
    }

    private Plant TryRepairPlant()
    {
        foreach (var p in GetPlantsOnMouse())
            if (p != null && p.thePlantHealth < p.thePlantMaxHealth) { p.Recover(p.thePlantMaxHealth); return p; }
        return null;
    }

    private Plant TrySubmarinePlant()
    {
        if (Board.Instance?.gridSystem != null)
        {
            var grid = Board.Instance.gridSystem.GetGrid(theMouseColumn, theMouseRow);
            if (grid != null && grid.plants.Count > 0) return grid.plants[0];
        }
        return SetPlantFromCard(theMouseColumn, theMouseRow, (PlantType)thePlantTypeOnMouse);
    }

    private bool TrySynchronizeHeldPlant()
    {
        if (!TravelRogueManager.IsLevel || theItemOnMouse == null) return false;
        var card = theItemOnMouse.GetComponent<CardUI>();
        var screenPos = Camera.main != null ? (Vector2)Camera.main.WorldToScreenPoint(WorldPointerPosition) : (Vector2)Input.mousePosition;
        return (card != null && TravelRogueManager.Instance != null && TravelRogueManager.Instance.PlantSyncTargetAt(card, screenPos) != null)
            || thePlantTypeOnMouse >= 0;
    }

    private Plant[] TurnPlantsToNewPlants(CardUI card, PlantType newType, PlantType nextType)
    {
        var list = new List<Plant>();
        if (CreatePlant.Instance == null || Board.Instance == null) return list.ToArray();
        var go = CreatePlant.Instance.SetPlant(theMouseColumn, theMouseRow, (int)newType);
        if (go != null && go.TryGetComponent<Plant>(out var placed)) list.Add(placed);
        if (list.Count == 0 && (int)nextType >= 0)
        {
            var nextGo = CreatePlant.Instance.SetPlant(theMouseColumn, theMouseRow, (int)nextType, isFreeSet: true);
            if (nextGo != null && nextGo.TryGetComponent<Plant>(out var resurrected)) list.Add(resurrected);
        }
        return list.ToArray();
    }
}
