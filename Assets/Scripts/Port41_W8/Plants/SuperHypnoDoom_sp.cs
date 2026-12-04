using Cysharp.Threading.Tasks;
using UnityEngine;

public class SuperHypnoDoom_sp : SuperHypnoDoom
{
    private bool exploded;

    public override void AnimExplode()
    {
        if (board == null || exploded) return;
        exploded = true;

        var owner = board;
        int column = thePlantColumn;
        int row = thePlantRow;
        int damage = attackDamage;
        int source = thePlantType;
        float x = transform.position.x;
        Die();

        new BoardAction(owner).SetDoom(column, row, setPit: true, damage: damage, action: Effect,
            fromType: source);
        var summon = CreateZombie.Instance?.SpawnCombatZombie(row, (int)ZombieType.UltimateGargantuar, x,
            mindControlled: true);
        if (summon != null && summon.TryGetComponent<Zombie>(out var zombie))
            ZombieUpdate(zombie).Forget();
    }

    protected override void Effect(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1) return;

        if (zombie.isDoom || zombie.CurrentAllHealth < zombie.TotalAllHealth * 3 / 4)
            zombie.SetMindControl();
        zombie.isDoom = true;
        zombie.doomWithPit = false;
        zombie.SetColor(zombie.gameObject, (int)Zombie.ZombieColor.Doom);
    }

    private static async UniTask ZombieUpdate(Zombie zombie)
    {
        if (await UniTask.Delay(6000, cancellationToken: zombie.GetCancellationTokenOnDestroy())
                .SuppressCancellationThrow()
            || zombie == null || zombie.theStatus == 1 || zombie.board != Board.Instance)
            return;

        int row = zombie.theZombieRow;
        Vector3 position = zombie.transform.position;
        zombie.Die(2);
        CreateZombie.Instance?.SpawnCombatZombie(row, (int)ZombieType.SuperGargantuar, position.x,
            mindControlled: true);
        CreateParticle.SetParticle(11, position + Vector3.up, row);
    }
}
