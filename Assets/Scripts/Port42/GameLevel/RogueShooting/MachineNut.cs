using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class MachineNut : BaseConfig
    {
        public override PlantType PlantType => (PlantType)1129;

        public override string Role => "输出/防御";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new UpgradeBuff((PlantType)1129, (PlantType)1151)
        };

        public override async void ReinforcePlant(Plant plant)
        {
            if (plant == null)
            {
                return;
            }

            if (plant.thePlantType == 1129)
            {
                plant.thePlantMaxHealth *= 8;
                plant.thePlantHealth *= 8;
            }

            CancellationToken token = plant.GetCancellationTokenOnDestroy();
            float timer = 3f;

            while (plant != null && !token.IsCancellationRequested)
            {
                try
                {
                    await UniTask.Yield(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (plant == null || token.IsCancellationRequested)
                {
                    break;
                }

                float speed = plant.GetExtraState().attributeSpeed;
                if (speed <= 0f)
                {
                    speed = plant.thePlantSpeed > 0f ? plant.thePlantSpeed : 1f;
                }

                timer -= Time.deltaTime * speed;
                if (timer <= 0f)
                {
                    timer = 3f;
                    CreateBall(plant);
                }
            }
        }

        private void CreateBall(Plant plant)
        {
            if (plant == null || plant.board == null)
            {
                return;
            }

            Board board = plant.board;
            bool big = UnityEngine.Random.Range(0, 10) < plant.GetShootingLevel();
            GameObject ballObj = UnityEngine.Object.Instantiate(plant.gameObject, board.transform);
            if (ballObj == null)
            {
                return;
            }

            if (big)
            {
                Vector3 pos = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
                ballObj.transform.localScale *= 2f;
                ballObj.transform.position = pos;
            }

            Plant copyPlant = ballObj.GetComponent<Plant>();
            if (copyPlant != null)
            {
                UnityEngine.Object.Destroy(copyPlant);
            }

            Animator anim = ballObj.GetComponent<Animator>();
            if (anim != null)
            {
                anim.Play("Round");
            }

            Collider2D col = ballObj.GetComponent<Collider2D>();
            int row = plant.thePlantRow;
            int zombieLayer = LayerMask.GetMask("Zombie");
            int baseDmg = Mathf.Max(plant.thePlantHealth, plant.thePlantMaxHealth) + plant.thePlantMaxHealth * 16;
            int damage = Mathf.Max(100, baseDmg / 100);
            if (big)
            {
                damage *= 7;
            }

            PlantType sourceType = (PlantType)plant.thePlantType;
            float range = big ? 1f : 0.5f;
            float moveSpeed = plant.GetExtraState().attributeSpeed > 0f ? plant.GetExtraState().attributeSpeed : 1f;

            TrackBall(ballObj, col, board, row, zombieLayer, damage, sourceType, range, big, moveSpeed).Forget();
        }

        private static async UniTaskVoid TrackBall(
            GameObject ballObj,
            Collider2D col,
            Board board,
            int row,
            int zombieLayer,
            int damage,
            PlantType sourceType,
            float range,
            bool big,
            float speedFactor)
        {
            if (ballObj == null)
            {
                return;
            }

            CancellationToken token = ballObj.GetCancellationTokenOnDestroy();
            float timer = 10f;
            Vector3 lastPos = ballObj.transform.position;

            while (ballObj != null && board != null && !token.IsCancellationRequested)
            {
                timer -= Time.deltaTime;
                Vector2 center = col != null ? (Vector2)col.bounds.center : (Vector2)ballObj.transform.position;

                if (timer <= 0f)
                {
                    CreateParticle.SetParticle(11, center, row);
                    UnityEngine.Object.Destroy(ballObj);
                    return;
                }

                // Fallback motion when the Round clip has no root-motion translation on mobile.
                if (Mathf.Approximately(ballObj.transform.position.x, lastPos.x))
                {
                    ballObj.transform.position += Vector3.right * (Time.deltaTime * 4f);
                }
                lastPos = ballObj.transform.position;

                Collider2D[] hits = Physics2D.OverlapCircleAll(center, range, zombieLayer);
                bool triggered = false;
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i] != null && hits[i].TryGetComponent<Zombie>(out Zombie hitZombie)
                        && hitZombie.theStatus != 1 && !hitZombie.isMindControlled && hitZombie.theZombieRow == row)
                    {
                        triggered = true;
                        break;
                    }
                }

                if (triggered)
                {
                    Collider2D[] splash = Physics2D.OverlapCircleAll(center, range * 4f, zombieLayer);
                    for (int i = 0; i < splash.Length; i++)
                    {
                        if (splash[i] != null && splash[i].TryGetComponent<Zombie>(out Zombie target)
                            && target.theStatus != 1 && !target.isMindControlled)
                        {
                            target.TakeSourcedDamage(DamageType.Carred, damage, sourceType);
                        }
                    }

                    GameAPP.PlaySound(43, 0.5f, 1f);
                    GameObject fx = CreateParticle.SetParticle(42, center, row);
                    if (big && fx != null)
                    {
                        fx.transform.localScale *= 2f;
                    }

                    if (big && Lawnf.TravelAdvanced((AdvBuff)0x2F01))
                    {
                        GameObject bombPrefab = Resources.Load<GameObject>("zombies/zombie_pogo/jackboxjump/waterjackboxjump/JackboxBomb");
                        for (int i = 0; i < 5; i++)
                        {
                            GameObject bombObj = bombPrefab != null
                                ? UnityEngine.Object.Instantiate(bombPrefab, center, Quaternion.identity, board.transform)
                                : new GameObject("JackboxBomb", typeof(JackboxBomb));
                            if (bombPrefab == null)
                            {
                                bombObj.transform.position = center;
                                bombObj.transform.SetParent(board.transform, true);
                            }

                            JackboxBomb jb = bombObj.GetComponent<JackboxBomb>();
                            if (jb == null)
                            {
                                jb = bombObj.AddComponent<JackboxBomb>();
                            }

                            jb.theRow = row;
                            jb.isMindConrolled = true;
                            jb.board = board;
                            jb.v = new Vector3(
                                UnityEngine.Random.Range(-3f, 3f),
                                Mathf.Sqrt(Mathf.Max(1f, speedFactor + 1f)) * 8f,
                                0f);
                            jb.damage = Mathf.Max(1, damage / 3);
                        }
                    }

                    UnityEngine.Object.Destroy(ballObj);
                    return;
                }

                try
                {
                    await UniTask.Yield(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
