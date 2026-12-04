using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;

namespace AdvBuffData
{
    public class Shooting_业火1 : BaseBuff<AdvBuff>
    {
        private CancellationTokenSource cts;

        public override AdvBuff BuffType => AdvBuff.Shooting_业火1;
        public override string Description => "不朽-业火：点击任意地方时，在点击位置释放业火爆炸，这个技能有10秒的冷却，如果击杀了僵尸则将冷却降为1秒";

        public Shooting_业火1()
        {
        }

        public override void OnSelect(Board board)
                {
                    EndRuntime();
                    if (board == null) return;
                    cts = CancellationTokenSource.CreateLinkedTokenSource(GetRuntimeToken(board));
                    ClickUpdate(board, cts.Token).Forget();
                }

                public override void EndRuntime()
                {
                    if (cts != null)
                    {
                        try { cts.Cancel(); } catch { }
                        try { cts.Dispose(); } catch { }
                        cts = null;
                    }
                    base.EndRuntime();
                }

                private int Damage
                {
                    get
                    {
                        int baseVal = Lawnf.TravelAdvanced(AdvBuff.Shooting_业火2) ? 1000 : 500;
                        return Lawnf.Multiply(baseVal, ShootingManager.Damage);
                    }
                }

                private async UniTaskVoid ClickUpdate(Board board, CancellationToken token)
                {
                    float cd = 0f;
                    bool announced = false;
                    while (board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        if (GameAPP.theGameStatus == 0)
                        {
                            if (cd > 0f)
                            {
                                float rate = Lawnf.TravelAdvanced(AdvBuff.Shooting_业火3) ? 2f : 1f;
                                cd -= Time.deltaTime * rate;
                                if (cd <= 0f)
                                {
                                    cd = 0f;
                                    announced = false;
                                }
                            }
                            if (cd <= 0f && !announced)
                            {
                                InGameText.Instance?.ShowText("业火冷却完毕", 1f, -400f);
                                announced = true;
                            }
                            var view = Camera.main;
                            if (cd <= 0f && view != null
                                && M16WorldPointer.TryGetPressedLawnPointer(out _, out var screen)
                                && view.pixelRect.Contains(screen)
                                && M16WorldPointer.TryToWorld(view, screen, 0f, out var worldPos))
                            {
                                bool killed = Explode(worldPos);
                                cd = killed ? 1f : 10f;
                                announced = false;
                            }
                        }
                        try { await UniTask.Yield(token); }
                        catch (OperationCanceledException) { break; }
                    }
                }

                private bool Explode(Vector2 position)
                {
                    var board = Board.Instance;
                    if (board == null) return false;
                    ParticleManager.Instance?.SetParticle(73, position, 11, true);
                    GameAPP.PlaySound(40, 0.2f, 1f);
                    int dmg = Damage;
                    bool killed = false;
                    bool hasMax = Lawnf.TravelAdvanced(AdvBuff.Shooting_业火Max);

                    var cols = Physics2D.OverlapCircleAll(position, 1f, hasMax ? LayerMask.GetMask("Zombie", "Plant") : LayerMask.GetMask("Zombie"));
                    foreach (var col in cols)
                    {
                        if (col == null) continue;
                        if (col.TryGetComponent<Zombie>(out var z) && z != null && Lawnf.InLandStatus(z))
                        {
                            bool aliveBefore = z.theStatus != 1 && z.theHealth > 0;
                            z.TakeDamage(0, dmg);
                            if (aliveBefore && (z.theStatus == 1 || z.theHealth <= 0))
                                killed = true;
                        }
                        else if (hasMax && col.TryGetComponent<Plant>(out var p) && p != null)
                        {
                            p.FlashOnce();
                            int buffCnt = ShootingManager.Instance != null ? ShootingManager.Instance.GetPlantBuffsCount((PlantType)p.thePlantType) : 0;
                            int lineDmg = Lawnf.Multiply(dmg, 1f + buffCnt * 0.1f);
                            board.boardAction?.CreateFireLine(p.thePlantRow, lineDmg, false, false, false);
                        }
                    }
                    return killed;
                }
    }
}
