using UnityEngine;

public class SmallIceShroom : Plant
{
    private bool triggered;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (triggered || board == null || !collision.TryGetComponent<Zombie>(out var target)
            || target.theZombieRow != thePlantRow || target.beforeDying || target.HasBuff(EffectType.Freeze)
            || !SearchUniqueZombie(target) || (target is PolevaulterZombie jumper && jumper.polevaulterStatus == 1))
            return;

        triggered = true;
        target.SetFreeze(4f);
        GameAPP.PlaySound(67);
        GameObject particle = GameAPP.particlePrefab[24];
        if (particle != null)
        {
            Vector3 position = shadow != null ? shadow.transform.position : transform.position;
            Instantiate(particle, position, Quaternion.identity, board.transform);
        }
        Die();
    }
}
