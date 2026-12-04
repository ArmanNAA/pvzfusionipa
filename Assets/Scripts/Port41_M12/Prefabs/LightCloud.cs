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

public class LightCloud : MonoBehaviour
{
    public class Thread
    {
        public float interval;
        public float timer;

        public void OnUpdate(LightCloud cloud)
        {
            if (cloud == null) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;
            var candidates = Lawnf.GetAllZombies()
                .Where(z => z != null && Lawnf.InLandStatus(z))
                .OrderByDescending(z => z.transform.position.x)
                .ToList();
            if (candidates.Count == 0) return;

            var weighted = candidates
                .Select((z, idx) => new { z, w = Mathf.Max(0.1f, 1f / (idx + 1f)) })
                .ToDictionary(x => x.z, x => x.w);
            var target = weighted.GetRandomKeyByWeight();
            if (target == null) return;

            if (cloud.lightPrefab != null)
            {
                var go = Instantiate(cloud.lightPrefab, target.transform.position, Quaternion.identity, cloud.transform);
                float s = UnityEngine.Random.Range(0.9f, 1.1f);
                go.transform.localScale *= s;
                Destroy(go, 0.5f);
            }
            int snd = UnityEngine.Random.value < 0.5f ? 75 : 76;
            GameAPP.PlaySound(snd, 0.5f, 1f);
            ParticleManager.Instance?.SetParticle(74, target.transform.position.Add(y: 0.5f), target.theZombieRow, true);
            cloud.AttackZombie(target);
        }
    }

    public GameObject lightPrefab;
    public ParticleSystem particle;
    public float during = 10f;
    private float timer;
    private LayerMask zombieLayer;
    public readonly List<Thread> threads = new List<Thread>();

    private void Awake()
    {
        if (particle == null) particle = GetComponent<ParticleSystem>();
        zombieLayer = LayerMask.GetMask("Zombie");
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        float rate = Lawnf.TravelAdvanced(AdvBuff.Shooting_天罚Max) ? 4f : 1f;
        timer += Time.deltaTime;
        if (timer >= during + 2f)
        {
            Destroy(gameObject);
            return;
        }
        if (timer < during)
        {
            for (int i = 0; i < threads.Count; i++)
            {
                var th = threads[i];
                if (th == null) continue;
                int steps = rate > 1f ? 4 : 1;
                for (int s = 0; s < steps; s++)
                    th.OnUpdate(this);
            }
        }
    }

    public void AttackZombie(Zombie main)
    {
        if (main == null) return;
        Vector3 hitPos = main.transform.position.Add(y: 0.5f);
        int mainDmg = Lawnf.Multiply(1500, ShootingManager.Damage);
        int aoeDmg = Lawnf.Multiply(mainDmg, 0.33f);
        main.ApplyDamage(DamageType.Carred, mainDmg, (PlantType)275);
        var cols = Physics2D.OverlapCircleAll(hitPos, 1f, zombieLayer);
        foreach (var col in cols)
        {
            if (col == null || !col.TryGetComponent<Zombie>(out var other) || other == null) continue;
            if (other == main || other.theZombieRow != main.theZombieRow || !Lawnf.InLandStatus(other)) continue;
            other.ApplyDamage(DamageType.Carred, aoeDmg, (PlantType)275);
        }
    }

    public static LightCloud SetCloud(Board board, int threadCount, float during, float interval)
    {
        if (board == null) return null;
        GameObject prefab = Resources.Load<GameObject>("items/thunder/LightCloud");
        LightCloud cloud;
        if (prefab != null)
        {
            var go = Instantiate(prefab, board.transform);
            if (!go.TryGetComponent<LightCloud>(out cloud))
                cloud = go.AddComponent<LightCloud>();
        }
        else
        {
            var go = new GameObject("LightCloud");
            go.transform.SetParent(board.transform, false);
            cloud = go.AddComponent<LightCloud>();
        }
        cloud.during = Mathf.Max(3f, during);
        if (cloud.particle != null)
        {
            var main = cloud.particle.main;
            main.startLifetime = during;
        }
        cloud.threads.Clear();
        for (int i = 0; i < threadCount; i++)
        {
            cloud.threads.Add(new Thread
            {
                interval = interval,
                timer = UnityEngine.Random.Range(0f, interval)
            });
        }
        return cloud;
    }
}
