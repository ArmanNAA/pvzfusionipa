using System.Runtime.CompilerServices;
using UnityEngine;

public class Bullet_cannon_jalaNut : Bullet_cannon
{
    private sealed class ImpactBank
    {
        public int Count;
    }

    private const int DetonationCost = 8;
    private static readonly ConditionalWeakTable<Board, ImpactBank> ImpactBanks =
        new ConditionalWeakTable<Board, ImpactBank>();

    public GameObject prefab;

    protected override bool CannonEffect()
    {
        var board = Board.Instance;
        if (IsDestructionRequested || board == null) return true;

        var bank = ImpactBanks.GetValue(board, _ => new ImpactBank());
        if (++bank.Count < DetonationCost) return true;

        bank.Count -= DetonationCost;
        if (prefab == null || !prefab.TryGetComponent<NutItem>(out var effectPrefab)) return false;

        GameAPP.PlaySound(95, 0.5f, 1f);
        var effect = Instantiate(effectPrefab, transform.position, Quaternion.identity, board.transform);
        effect.board = board;
        effect.damage = theBulletDamage;
        return true;
    }
}
