using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PlantType = MixData.PlantType;

public sealed class RadiationEffect
{
    private static readonly Dictionary<Board, RadiationEffect> Active = new Dictionary<Board, RadiationEffect>();
    private readonly Board board;
    private readonly Vector2 position;
    private readonly float radius;
    private readonly int damage;
    private readonly PlantType fromType;
    private readonly ParticleLease visual;
    private float damageTimer = 0.5f;
    private CancellationTokenSource lifetime;

    public float Remaining { get; private set; }
    public bool Completed { get; private set; }

    public RadiationEffect(Board board, Vector2 position, float radius, int damage, PlantType fromType,
        float duration, ParticleLease visual)
    {
        this.board = board;
        this.position = position;
        this.radius = radius;
        this.damage = damage;
        this.fromType = fromType;
        this.visual = visual;
        Remaining = duration;
        BoardEffectTasks.OwnVisual(visual);
    }

    public async UniTask RunAsync(CancellationToken token)
    {
        if (Completed || lifetime != null) return;
        if (board == null)
        {
            Completed = true;
            visual.Release();
            return;
        }

        if (Active.TryGetValue(board, out var previous))
            previous.Stop();
        Active[board] = this;
        using var source = CancellationTokenSource.CreateLinkedTokenSource(token);
        lifetime = source;

        try
        {
            while (board != null && Remaining > 0f && !source.IsCancellationRequested)
            {
                await BoardEffectTasks.NextFixed(source.Token);
                if (BoardEffectTasks.Running(board))
                    Step(Time.fixedDeltaTime);
            }
        }
        finally
        {
            if (Active.TryGetValue(board, out var current) && current == this) Active.Remove(board);
            lifetime = null;
            Completed = true;
            visual.Release();
        }
    }

    public void Stop() => lifetime?.Cancel();

    internal void Step(float dt)
    {
        Remaining -= dt;
        if (Remaining <= 0f) return;
        damageTimer -= dt;
        if (damageTimer > 0f) return;

        damageTimer = 0.5f;
        foreach (var hit in Physics2D.OverlapCircleAll(position, radius, LayerMask.GetMask("Zombie")))
        {
            if (hit == null || !hit.TryGetComponent<Zombie>(out var zombie)) continue;

            float amount = damage * Remaining;
            if (zombie.theFirstArmor == null) amount *= 3f;
            zombie.TakeSourcedDamage(DamageType.NormalAll, (int)amount, fromType);
        }
    }
}
