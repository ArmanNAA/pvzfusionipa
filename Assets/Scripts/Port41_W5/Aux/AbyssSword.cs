using UnityEngine;

public class AbyssSword : MonoBehaviour
{
    public AbyssSwordStar plant;

    private bool TryGetTarget(Collider2D collision, out Zombie zombie)
    {
        zombie = null;
        return GameAPP.theGameStatus == 0 && plant != null &&
            plant.GetPlantStatus() == PlantStatus.AbyssSwordStar_attacking &&
            collision != null && collision.TryGetComponent(out zombie) && plant.IsSwordTarget(zombie);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (TryGetTarget(collision, out _))
            GameAPP.PlaySound(133, 0.5f, Random.Range(1.3f, 1.8f));
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (TryGetTarget(collision, out var zombie))
            zombie.TakeSourcedDamage(DamageType.NormalAll, plant.attackDamage, (MixData.PlantType)plant.thePlantType);
    }
}
