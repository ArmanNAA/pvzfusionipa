using UnityEngine;

public class Bullet_superCherry : Bullet
{
    public bool physicalCherry;
    public int rogueStatus;

    private bool exploded;

    protected bool HasExploded => exploded;
    protected virtual bool UsesLegacyZeroDamage => false;

    public override void InitData()
    {
        base.InitData();
        physicalCherry = false;
        rogueStatus = 0;
        exploded = false;
    }

    public override void HitLand()
    {
        Explode(theBulletRow, transform.position);
    }

    protected virtual void HitPlant(Plant plant)
    {
        if (plant == null) return;
        Vector2 position = (Vector2)transform.position - new Vector2(0.5f, 0.2f);
        Explode(plant.thePlantRow, position, plant: plant);
    }

    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null) return;
        Explode(zombie.theZombieRow, transform.position, zombie: zombie);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
            HitZombie(target);
    }

    protected override void HitPlant(GameObject plant)
    {
        if (plant != null && plant.TryGetComponent<Plant>(out var target))
            HitPlant(target);
    }

    private void Explode(int row, Vector2 position, Zombie zombie = null, Plant plant = null)
    {
        if (exploded || IsDestructionRequested) return;
        exploded = true;

        Board field = Board.Instance;
        int damage = UsesLegacyZeroDamage && rogueStatus == 0 && Damage == 0 ? 300 : Damage;
        BombCherry blast = field?.boardAction.CreateConfiguredCherryBlast(position, row, CherryBombType.Bullet,
            damage, fromType, isZombieBullet, physicalCherry);
        if (blast != null)
        {
            blast.targetPlant = plant != null ? plant.gameObject : null;

            if (zombie != null)
            {
                switch (rogueStatus)
                {
                    case 1:
                        blast.projectileDamage *= 2;
                        break;
                    case 2:
                        blast.projectileDamage *= 4;
                        blast.projectileRadius *= 0.5f;
                        break;
                    case 3:
                        blast.projectileRadius *= 1.5f;
                        blast.projectileMaxRow = 2;
                        break;
                }

                if (zombie.theStatus == (int)ZombieStatus.Flying)
                    blast.bombType = (int)CherryBombType.BulletAll;
            }
            blast.Detonate();
        }
        if (zombie != null && !isZombieBullet && field != null &&
            Lawnf.TravelAdvanced(AdvBuff.链式反应) && Random.Range(0, 100) == 0)
            field.boardAction.FirePeas(this, null, theBulletDamage * 11, Bullet_nuclear.TypeId);

        Die();
    }
}
