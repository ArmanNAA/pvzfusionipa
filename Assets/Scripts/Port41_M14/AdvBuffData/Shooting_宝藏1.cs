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
    public class Shooting_宝藏1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_宝藏1;
        public override string Description => "幸运-宝藏：立即生成一波2倍血量和速度的僵尸，全部消灭后获得一次500幸运的词条抽取机会";

        public Shooting_宝藏1()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    SummonAndAward(board, 2f, 5);
                }

                public static async void SummonAndAward(Board board, float health, int lucky)
                {
                    var shooting = ShootingManager.Instance;
                    if (board == null || Board.Instance != board || shooting == null) return;
                    var spawned = new List<Zombie>();
                    int wave = Mathf.Clamp(board.theWave, 0, InitZombieList.zombieList != null ? InitZombieList.zombieList.GetLength(1) - 1 : 0);
                    if (InitZombieList.zombieList != null)
                    {
                        int slots = InitZombieList.zombieList.GetLength(0);
                        for (int i = 0; i < slots; i++)
                        {
                            int zType = InitZombieList.zombieList[i, wave];
                            if (zType <= 0) continue;
                            int row = board.boardSpawner != null ? board.boardSpawner.GetRandomRow() : UnityEngine.Random.Range(0, Mathf.Max(1, board.roadNum));
                            var go = CreateZombie.Instance != null ? CreateZombie.Instance.SetZombie(0, row, zType, 9.9f, false) : null;
                            if (go != null && go.TryGetComponent<Zombie>(out var z))
                            {
                                Lawnf.SetZombieHealth(z, health);
                                z.theOriginSpeed *= health;
                                spawned.Add(z);
                            }
                        }
                    }
                    var token = board.GetCancellationTokenOnDestroy();
                    while (spawned.Count > 0 && board != null && Board.Instance == board && !token.IsCancellationRequested)
                    {
                        spawned.RemoveAll(z => z == null || z.theStatus == 1);
                        if (spawned.Count == 0) break;
                        try { await UniTask.Yield(token); }
                        catch (OperationCanceledException) { return; }
                    }
                    if (spawned.Count == 0 && !token.IsCancellationRequested && board != null && Board.Instance == board
                        && shooting != null && ShootingManager.Instance == shooting)
                    {
                        shooting.LuckyShow(lucky);
                    }
                }
    }
}
