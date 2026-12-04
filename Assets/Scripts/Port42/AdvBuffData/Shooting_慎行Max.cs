using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace AdvBuffData
{
    public class Shooting_慎行Max : BaseBuff<AdvBuff>
    {
        internal const int spawnRow = 2;

        public override AdvBuff BuffType => AdvBuff.Shooting_慎行Max;

        public override string Description => "慎行-此路不通：每一波僵尸刷新时，僵尸只会刷新在第3路\n非boss类僵尸出现在第3路以外会被瞬间抹除";

        internal static void FilterSpawnRows(List<int> rows)
        {
            if (rows == null || rows.Count == 0)
            {
                return;
            }

            if (rows.Count > 2 && Lawnf.TravelAdvanced(AdvBuff.Shooting_慎行Max))
            {
                rows.Clear();
                rows.Add(spawnRow);
                return;
            }

            if (rows.Count > 1 && Lawnf.TravelAdvanced(AdvBuff.Shooting_慎行1))
            {
                rows.Remove(0);
            }

            if (rows.Count > 1 && Lawnf.TravelAdvanced(AdvBuff.Shooting_慎行2))
            {
                rows.Remove(4);
            }

            if (rows.Count > 1 && Lawnf.TravelAdvanced(AdvBuff.Shooting_慎行3))
            {
                rows.Remove(1);
            }
        }

        public override void OnBoardStart(Board board)
        {
            OnSelect(board);
        }

        public override async void OnSelect(Board board)
        {
            if (board == null)
            {
                return;
            }

            CancellationToken token = GetRuntimeToken(board);
            var zombies = new List<Zombie>();

            while (board != null && Board.Instance == board && !token.IsCancellationRequested)
            {
                try
                {
                    await UniTask.Delay(50, cancellationToken: token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (token.IsCancellationRequested || board == null || Board.Instance != board || board.droppedAwardOrOver)
                {
                    break;
                }

                zombies.Clear();
                if (board.zombieArray != null)
                {
                    for (int i = 0; i < board.zombieArray.Count; i++)
                    {
                        var zGo = board.zombieArray[i];
                        if (zGo != null && zGo.TryGetComponent<Zombie>(out var z))
                        {
                            zombies.Add(z);
                        }
                    }
                }

                for (int i = 0; i < zombies.Count; i++)
                {
                    Zombie z = zombies[i];
                    if (z != null && !z.isMindControlled && z.theStatus != 1 &&
                        z.theZombieRow != spawnRow && !TypeMgr.IsBossZombie(z.theZombieType))
                    {
                        z.Die(1);
                    }
                }
            }
        }
    }
}
