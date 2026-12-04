using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel
{
    public class VectorVsZombie : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)186;
        public override int MaxWave => 10;
        public override string Name => "僵尸分拣大挑战";
        public override SceneType SceneType => SceneType.MidMap;
        public override List<PlantType> PreselectCards => Enumerable.Repeat(PlantType.VectorPlant, 14).ToList();
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)3, (ZombieType)9, (ZombieType)210, (ZombieType)30
        };

        private static readonly Dictionary<Vector2Int, int> Destinations = new Dictionary<Vector2Int, int>
        {
            {new Vector2Int(0, 1), 1}, {new Vector2Int(1, 2), 0}, {new Vector2Int(13, 2), 3},
            {new Vector2Int(8, 1), 9}, {new Vector2Int(8, 5), 210}, {new Vector2Int(4, 7), 30}
        };

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.disableSelectCard = true;
            board.fallSun = false;
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            board.theSun = 3;
            foreach (var target in Destinations)
            {
                var preview = ZombiePreview.CreateLineup(target.Value, board.transform);
                if (preview == null) continue;
                preview.tag = "Untagged";
                Vector2 feet = board.SceneLayout.CellToWorld(target.Key.x, target.Key.y);
                var shadow = preview.transform.Find("Shadow");
                preview.transform.position += (Vector3)feet - (shadow != null ? shadow.position : preview.transform.position);
                var visuals = UnitVisualEffectBridge.GetOrAdd(preview);
                visuals.SetTintColor(new Color(1f, 1f, 1f, 0.5f));
                visuals.SetSortingLayerAndOrder($"zombie{board.VisualRow(target.Key.y)}", -1);
            }
            EventManager.AddListener_obj(GameEvent.ZombieDeath, obj =>
            {
                if (Board.Instance != board || board.droppedAwardOrOver || !(obj is Zombie zombie)
                    || zombie.board != board || zombie.Column < board.columnNum - 1) return;
                CreateZombie.Instance?.SetZombie(0, zombie.theZombieRow, zombie.theZombieType, 9.9f);
            }, board);
        }

        public override void ReinforceZombie(Zombie zombie)
        {
            base.ReinforceZombie(zombie);
            if (zombie != null && !zombie.isMindControlled)
                zombie.StartCoroutine(FollowSortingRoute(zombie, zombie.board));
        }

        private static IEnumerator FollowSortingRoute(Zombie zombie, Board board)
        {
            // Let the spawn finish registration before an arrival can retire the zombie.
            yield return null;
            while (board != null && board == Board.Instance && !board.droppedAwardOrOver && zombie.Alive && !zombie.isMindControlled)
            {
                if (GameAPP.theGameStatus == 0)
                {
                    var cell = new Vector2Int(zombie.Column, zombie.theZombieRow);
                    if (Destinations.TryGetValue(cell, out int required))
                    {
                        bool correct = zombie.theZombieType == required;
                        bool lost = !correct && board.theSun <= 0;
                        ParticleManager.Instance?.SetParticle(correct ? 62 : 11, zombie.Position + Vector2.up * 0.7f, cell.y);
                        GameAPP.PlaySound(correct ? 125 : 26, 0.5f, 1f);
                        if (!correct && !lost) board.UseSun(1);
                        if (lost)
                        {
                            board.droppedAwardOrOver = true;
                            UIMgr.EnterLoseMenu("回收错误太多，回收站已关闭\n打不过试试调低难度，减少僵尸数量");
                        }
                        zombie.Die(2);
                        yield break;
                    }

                    // VectorPlant writes the player-selected destination into its corner.
                    var grid = board.gridSystem?.GetGrid(cell.x, cell.y);
                    if (grid != null && zombie.GetComponent<TowerRouteWalker>() == null)
                        foreach (var plant in grid.plants)
                            if (plant is VectorPlant arrow && arrow.corner != null && arrow.corner.next != null)
                            {
                                Corner.FollowRoute(zombie, arrow.corner);
                                break;
                            }
                }
                yield return null;
            }
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            if (board == null) return;
            board.timeUntilNextWave = 30f;
            if (InGameUI.Instance != null)
                foreach (var card in InGameUI.Instance.Cards)
                    if (card != null && card.thePlantType == PlantType.VectorPlant)
                    {
                        card.theSeedCost = 0;
                        card.CD = card.fullCD = 0.5f;
                    }
            InGameText.Instance?.ShowText("点击箭头，让它指向同行或同列的其他箭头。将僵尸引到对应的回收站。你有三次容错机会。", 6f, -400f);
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            if (plant != null) plant.SetPlantStatus(PlantStatus.Raised);
        }
    }
}
