using System.Collections.Generic;
using UnityEngine;

public class UltimateTorch : SquashTorch
{
    // Keys and payloads follow UltimateTorch's PC projectile table.
    private static readonly Dictionary<int, (int Bonus, int Scale, int Output, int Credit)> Conversions =
        new Dictionary<int, (int, int, int, int)>
        {
            { 0, (40, 0, 27, 1) },
            { 1, (0, 3, 105, 1) },
            { 3, (0, 0, 36, 3) },
            { 7, (40, 0, 27, 1) },
            { 8, (0, 3, 109, 1) },
            { 11, (0, 3, 108, 1) },
            { 15, (0, 0, 0, 1) },
            { 23, (0, 0, 235, 3) },
            { 25, (30, 0, 27, 1) },
            { 26, (40, 0, 27, 1) },
            { 87, (0, 1, 107, 1) },
            { 93, (0, 1, 239, 1) },
            { 126, (0, 0, 236, 3) },
            { 153, (30, 0, 154, 1) },
            { 175, (30, 0, 87, 1) },
            { 194, (0, 0, 237, 3) },
            { 195, (0, 0, 238, 3) },
            { 204, (0, 3, 205, 1) },
            { 231, (0, 3, 27, 1) }
        };

    private readonly List<(float Amount, float Expires)> cherryBoosts = new List<(float, float)>();
    private readonly HashSet<Zombie> pulseTargets = new HashSet<Zombie>();
    private bool dying;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(60);
        attributeCountdown = 3f;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (dying) return;
        cherryBoosts.RemoveAll(boost => boost.Expires <= Time.time);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(3f);
        AttackNearby();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!TryGetIncomingBullet(collision, out Bullet bullet)) return;
        int type = AdvancedTorchWood.TorchBulletType(bullet);
        if (!Conversions.TryGetValue(type, out var conversion)) return;

        int credit = conversion.Credit;
        bool boostedCherry = type == 3 && Lawnf.TravelAdvanced(AdvBuff.火力全开);
        if (boostedCherry) credit = 6;

        if (!AdvancedTorchWood.ConvertBullet(bullet, this, conversion.Output,
                conversion.Bonus + conversion.Scale * bullet.Damage))
            return;

        if (boostedCherry)
            cherryBoosts.Add((0.001f * Lawnf.GetPlantCount(MixData.PlantType.UltimateGatling, board), Time.time + 5f));

        fireTimes += credit;
        int threshold = this.GetAttributeCount();
        if (Lawnf.TravelUltimate(UltiBuff.事半功倍)) threshold /= 2;
        if (fireTimes <= threshold) return;

        fireTimes = 0;
        SummonSquash();
    }

    protected override void SummonSquash()
    {
        SummonPlant();
    }

    protected override bool SummonPlant(int dmg = 300)
    {
        if (board == null || board.createPlant == null) return false;

        int columnCount = board.SceneLayout?.Columns ?? board.boxType.GetLength(0);
        for (int column = thePlantColumn + 1; column < columnCount; column++)
        {
            switch (board.GetBoxType(column, thePlantRow))
            {
                case BoxType.Water:
                    continue;
                case BoxType.Roof:
                    board.createPlant.SetPlant(column, thePlantRow, (int)MixData.PlantType.Pot);
                    break;
            }
            GameObject spawned = board.createPlant.SetPlant(column, thePlantRow, (int)MixData.PlantType.JalaSquash,
                allowSpecialSeed: true);
            if (spawned == null) continue;

            if (spawned.TryGetComponent(out Plant squash)) squash.SetResolvedAttackDamage(attackDamage);
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud,
                spawned.transform.position + Vector3.up * 0.5f, thePlantRow);
            fireTimes = 0;
            return true;
        }

        if (Lawnf.TravelUltimate(UltiBuff.窝红温了) || this.GetAttributeCount() <= 10)
        {
            if (Lawnf.TravelAdvanced(AdvBuff.火力全开))
            {
                float multiplier = 1f;
                foreach (var boost in cherryBoosts)
                    if (boost.Expires > Time.time) multiplier += boost.Amount;
                board.boardAction.CreateFireLine(thePlantRow, (int)(1800f * multiplier), shake: false,
                    fromType: thePlantType);
                foreach (Plant plant in Lawnf.GetAllPlants(board))
                    if (plant.thePlantRow == thePlantRow)
                        BombCherry.HandlePlants(plant, realCherry: false);
            }
            else
            {
                board.boardAction.CreateFireLine(thePlantRow, 1800, shake: false, fromType: thePlantType);
            }
        }

        return false;
    }

    private void AttackNearby()
    {
        if (board == null || shadow == null) return;

        pulseTargets.Clear();
        Vector2 center = shadow.transform.position + Vector3.up * 0.7f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.board != board ||
                Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1 || !Lawnf.InLandStatus(zombie) ||
                !pulseTargets.Add(zombie)) continue;

            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage / 6, (MixData.PlantType)thePlantType);
            zombie.Warm();
            if (pulseTargets.Count <= 3)
            {
                ParticleManager.Instance?.SetParticle(63, hit.bounds.center, zombie.theZombieRow);
                GameAPP.PlaySound(61, 0.5f, 1f);
            }
        }
        pulseTargets.Clear();
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (dying) return;
        dying = true;
        board?.boardAction.CreateFireLine(thePlantRow, attackDamage, shake: false, fromType: thePlantType);
        base.DieEvent(reason);
    }
}
