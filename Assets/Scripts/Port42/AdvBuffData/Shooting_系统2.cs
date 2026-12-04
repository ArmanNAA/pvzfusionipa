using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace AdvBuffData
{
    public class Shooting_系统2 : BaseBuff<AdvBuff>
    {
        private CancellationTokenSource _cts;
        private float cd;

        public override AdvBuff BuffType => (AdvBuff)0x3365;

        public override string Description => "护航-系统：检测系统经验值已达上限，是否系统等级突破？";

        public override void OnSelect(Board board)
        {
            base.OnSelect(board);
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)0x271F);
            InGameText.Instance?.ShowText(
                "叮！系统突破成功！获得天赋：小超质变！\n有僵尸到达小推车位置时，系统会帮你往地上砸一个《力量会给予希望》，冷却90秒",
                10f,
                -400f);
            Track(board);
        }

        private async void Track(Board board)
        {
            if (board == null)
            {
                return;
            }

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(
                board.GetCancellationTokenOnDestroy(),
                GetRuntimeToken(board));
            CancellationToken token = _cts.Token;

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

                if (token.IsCancellationRequested || board == null || Board.Instance != board)
                {
                    break;
                }

                if (cd > 0f)
                {
                    cd -= 0.05f;
                    continue;
                }

                if (board.zombieArray == null)
                {
                    continue;
                }

                for (int i = 0; i < board.zombieArray.Count; i++)
                {
                    var zGo = board.zombieArray[i];
                    if (zGo != null && zGo.TryGetComponent<Zombie>(out var zombie) && zombie.theStatus != 1 && !zombie.isMindControlled && zombie.Column <= 0)
                    {
                        Kill();
                        cd = 90f;
                        break;
                    }
                }
            }
        }

        private void Kill()
        {
            if (Board.Instance == null)
            {
                return;
            }

            GameAPP.PlaySound(95, 0.5f, 1f);
            GameObject prefab = Resources.Load<GameObject>("plants/travel/supersunnut/ultimatejalanut/Nut")
                ?? Resources.Load<GameObject>("plants/travel/supersunnut/ultimatejalanut/UltimateJalaNut")
                ?? Resources.Load<GameObject>("Port41/Plants_W6/UltimateJalaNut/UltimateSunNutPrefab");
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, Board.Instance.transform);
            }
        }

        public override void OnRemoved(Board board)
        {
            base.OnRemoved(board);
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            cd = 0f;
        }
    }
}
