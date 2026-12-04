using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PlantType = MixData.PlantType;

public sealed class FireOceanEffect
{
    private static readonly Vector2 HitOffset = new Vector2(-0.05151844f, 0.67832613f);
    private static readonly Vector2 HitSize = new Vector2(2.1334057f, 1.7727766f);
    private readonly Board board;
    private readonly Vector2 position;
    private readonly ParticleLease visual;
    private readonly int row;
    private readonly int damage;
    private readonly PlantType fromType;
    private readonly List<Collider2D> colliders = new List<Collider2D>(16);
    private readonly HashSet<Zombie> hitZombies = new HashSet<Zombie>();
    private float soundTimer = 0.5f;
    private bool fading;
    private bool started;

    public float Remaining { get; private set; }
    public bool Completed { get; private set; }

    public FireOceanEffect(Board board, Vector2 position, int row, int damage, PlantType fromType,
        float duration, ParticleLease visual)
    {
        this.board = board;
        this.position = position;
        this.row = row;
        this.damage = damage;
        this.fromType = fromType;
        this.visual = visual;
        Remaining = duration;
        BoardEffectTasks.OwnVisual(visual);
    }

    public async UniTask RunAsync(CancellationToken token)
    {
        if (started) return;
        started = true;
        try
        {
            while (board != null && Remaining > 0f && !token.IsCancellationRequested)
            {
                await BoardEffectTasks.NextFixed(token);
                if (BoardEffectTasks.Running(board))
                    Step(Time.fixedDeltaTime);
            }
        }
        finally
        {
            Completed = true;
            visual.Release();
        }
    }

    internal void Step(float dt)
    {
        Remaining -= dt;
        if (Remaining < 0f) return;
        if (Remaining < 1f)
        {
            if (!fading)
            {
                fading = true;
                BoardEffectTasks.SetEmission(visual, false);
            }
            return;
        }

        soundTimer -= dt;
        if (soundTimer < 0f)
        {
            GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
            soundTimer = 0.5f;
        }

        var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
        filter.SetLayerMask(Physics2D.AllLayers);
        Physics2D.OverlapBox(position + HitOffset, HitSize, 0f, filter, colliders);
        hitZombies.Clear();
        foreach (var hit in colliders)
        {
            if (hit == null) continue;
            Zombie zombie = hit.GetComponentInParent<Zombie>();
            if (zombie == null || zombie.board != board
                || zombie.theZombieRow != row || zombie.isMindControlled || !hitZombies.Add(zombie))
                continue;

            switch (zombie.theStatus)
            {
                case 3:
                case 9:
                case 10:
                case 12:
                case 16:
                case 20:
                case 21:
                case 23:
                case 24:
                case 44:
                    continue;
            }

            zombie.TakeSourcedDamage(DamageType.NormalAll, damage, fromType);
            if (zombie == null) continue;
            if (Lawnf.TravelAdvanced(3009)) zombie.SetJalaed();
            else zombie.Warm();
        }
    }
}
