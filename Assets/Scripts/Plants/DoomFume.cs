using UnityEngine;

public class DoomFume : Plant
{
    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || this.GetPlantStatus() != PlantStatus.Rest || attributeCountdown > 0f) return;

        this.SetPlantStatus(PlantStatus.Default);
        anim?.SetTrigger("backToIdle");
    }

    public void Shoot()
    {
        if (anim == null || this.GetPlantStatus() != PlantStatus.Default) return;

        anim.SetTrigger("shoot");
        this.SetPlantStatus(PlantStatus.Rest);
        this.SetAttributeCountdown(30f);
    }

    private void AnimShoot()
    {
        if (board == null) return;

        Transform muzzle = transform.Find("Shoot");
        if (muzzle != null && GameAPP.particlePrefab[31] != null)
        {
            GameObject particle = Instantiate(GameAPP.particlePrefab[31], muzzle.position,
                Quaternion.Euler(0f, 90f, 0f), board.transform);
            if (particle.TryGetComponent<Renderer>(out var renderer))
                renderer.sortingLayerName = $"particle{board.VisualRow(thePlantRow)}";
        }

        GameAPP.PlaySound(58, 0.5f, 1f);
        AttackZombie();
    }

    private void AttackZombie()
    {
        if (board.zombieArray == null) return;

        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        bool hit = false;
        for (int i = board.zombieArray.Count - 1; i >= 0; i--)
        {
            GameObject unit = board.zombieArray[i];
            if (unit == null || !unit.TryGetComponent<Zombie>(out var target) || target.shadow == null
                || target.shadow.transform.position.x < originX || target.theZombieRow != thePlantRow
                || !SearchUniqueZombie(target)) continue;

            target.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
            hit = true;
        }

        if (hit) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }
}
