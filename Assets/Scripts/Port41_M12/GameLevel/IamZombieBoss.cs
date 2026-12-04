using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel
{
    public class IamZombieBoss : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)185;
        public override int MaxWave => 20;
        public override string Name => "我是僵？王";
        public override SceneType SceneType => (SceneType)7;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)73, (ZombieType)2, (ZombieType)16, (ZombieType)30, (ZombieType)0, (ZombieType)4,
            (ZombieType)15, (ZombieType)74, (ZombieType)9, (ZombieType)8, (ZombieType)5
        };

        private static readonly (int zombie, int cost, float cooldown)[] Hand =
        {
            (128, 75, 15f), (109, 150, 20f), (21, 300, 30f), (15, 300, 30f),
            (16, 500, 70f), (30, 400, 50f), (26, 400, 50f), (35, 500, 70f),
            (60, 150, 50f), (100, 75, 10f), (130, 150, 20f), (108, 250, 20f),
            (102, 400, 50f), (52, 500, 70f)
        };

        public override List<ZombieType> PreselectCards_zombie =>
            Hand.Select(slot => (ZombieType)slot.zombie).ToList();

        // EndoFlame reads this field in AttributeEvent. The port does not expose its PC setter.
        private static readonly FieldInfo ProducerType = typeof(EndoFlame).GetField("_zombieType",
            BindingFlags.Instance | BindingFlags.NonPublic);

        public static void BuildHand(InitBoard setup)
        {
            foreach (var slot in Hand)
            {
                var card = setup.CreateCard((int)PlantType.EndoFlame, shadow: true, quick: true, reuseExisting: false);
                if (card == null) continue;
                var zombieType = (ZombieType)slot.zombie;
                var portrait = GameAPP.resourcesManager?.GetZombieSprite(zombieType)
                    ?? Round17MenuBindings.GetZombiePortrait(slot.zombie) ?? EvolutionZombieIndex.GetPortrait(slot.zombie);
                card.ConfigureEvolution((int)PlantType.EndoFlame, InGameUIMgr.Instance, portrait);
                card.name = $"Producer_{zombieType}";
                card.theSeedCost = slot.cost;
                card.CD = card.fullCD = slot.cooldown;
                card.plantAction = plant =>
                {
                    if (!(plant is EndoFlame flame)) return;
                    ProducerType.SetValue(flame, zombieType);
                    flame.thePlantAttackInterval = slot.cooldown;
                    var marker = ZombiePreview.CreateLineup((int)zombieType, flame.transform);
                    if (marker != null)
                    {
                        marker.tag = "Untagged";
                        marker.transform.localScale *= 0.33f;
                        marker.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                        Vector3 feet = flame.shadow != null ? flame.shadow.transform.position : flame.transform.position;
                        var shadow = marker.transform.Find("Shadow");
                        marker.transform.position += feet + Vector3.left * 0.5f
                            - (shadow != null ? shadow.position : marker.transform.position);
                        UnitVisualEffectBridge.GetOrAdd(marker).SetSortingLayerAndOrder($"plant{flame.board.VisualRow(flame.thePlantRow)}", 1);
                    }
                    float first = slot.zombie == 60 ? Time.deltaTime : Random.Range(3f, 7f);
                    flame.SetAttributeCountdown(first, slot.cooldown);
                };
            }
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.cardCountLimit = CardCount;
            board.boardTag.imZombieBoss = true;
            board.boardTag.disableSelectCard = true;
            board.timeUntilNextWave = 30f;
            if (board.config != null)
            {
                board.config.startTip = "种植僵尸后，火红莲会持续为你生产僵尸";
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun = 300;
        }
    }
}
