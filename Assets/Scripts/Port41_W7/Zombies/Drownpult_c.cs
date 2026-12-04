using UnityEngine;
using UnityEngine.Rendering;

public class Drownpult_c : Drownpult_b
{
    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (board == null) return;

        Vector3 origin = transform.position;
        var burst = GameAPP.particlePrefab[(int)ParticleType.MachineExplodeBrown];
        if (burst != null)
            Instantiate(burst, new Vector3(origin.x, origin.y + 0.6f, 0f), Quaternion.identity, board.transform);

        if (isMindControlled || board.boardTag.rogueShooting) return;
        int count = basketballNum * WeaponsPerShot;
        for (int i = 0; i < count; i++)
        {
            var projectile = SpawnDrownWeapon<DrownpultDeathProjectile>(origin + 2f * Vector3.up);
            if (projectile != null)
                projectile.Launch(new Vector2(Random.Range(-5f, 5f), Random.Range(3f, 5f)));
        }
    }
}

internal sealed class DrownpultDeathProjectile : DrownProjectile
{
    internal void Launch(Vector2 velocity)
    {
        free = true;
        horizontal = false;
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.gravityScale = 0f;
            body.velocity = velocity;
        }
    }

    protected override void Start()
    {
        if (TryGetComponent<Animator>(out var animator)) animator.enabled = true;
        if (!TryGetComponent<SortingGroup>(out var sorting))
            sorting = gameObject.AddComponent<SortingGroup>();
        sorting.sortingLayerName = $"bullet{Board.Instance?.VisualRow(theRow) ?? theRow}";
    }
}
