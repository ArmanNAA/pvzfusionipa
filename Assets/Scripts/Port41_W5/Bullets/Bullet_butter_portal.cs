using UnityEngine;

public class Bullet_butter_portal : Bullet_butter
{
    public GameObject holePrefab;

    public override void HitLand()
    {
        OpenPortal(transform.position, theBulletRow);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        Vector3 position = target.shadow != null ? target.shadow.transform.position : target.transform.position;
        int row = target.theZombieRow;
        float ground = Mouse.Instance != null
            ? Mouse.Instance.GetLandY(position.x, row)
            : Lawnf.GetBoxYFromRow(row);
        position.y = ground + 0.3f;
        position.z = 0f;

        if (IsDestructionRequested) return;
        CreatePortal(position, row);
        ParticleManager.Instance?.SetParticle(11, position, row);
        GameAPP.PlaySound((int)SoundType.Butter, 0.5f, 1f);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        Die();
    }

    private void OpenPortal(Vector3 position, int row)
    {
        if (IsDestructionRequested) return;
        CreatePortal(position, row);
        ParticleManager.Instance?.SetParticle(11, position, row);
        GameAPP.PlaySound((int)SoundType.Butter, 0.5f, 1f);
        Die();
    }

    private void CreatePortal(Vector3 position, int row)
    {
        Board board = Board.Instance;
        if (holePrefab == null || board == null) return;
        var portal = Instantiate(holePrefab, position, Quaternion.identity, board.transform);
        if (portal.TryGetComponent<BlackHole>(out var hole))
        {
            hole.Row = row;
            hole.main = true;
            hole.theDamage = theBulletDamage;
        }
    }
}
