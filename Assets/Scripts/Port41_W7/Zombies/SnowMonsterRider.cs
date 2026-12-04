using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class SnowMonsterRider : Zombie
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
        theStatus = (int)ZombieStatus.Raised;
    }

    public override void SetFreeze(float time) { }
    public override void SetCold(float time) { }
    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || board == null || collision == null) return;
        CrashEntity(collision, inWater: false, knockBack: 0.3f);
    }

    protected override Plant CrashEntity(Collider2D collision, bool inWater = false, float knockBack = 1f)
    {
        if (isMindControlled || collision == null || !collision.TryGetComponent<Plant>(out var plant) ||
            TypeMgr.IsCaltrop(plant.thePlantType) || plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0)
            return null;

        if (TypeMgr.UncrashablePlant(plant) || plant.thePlantType == (int)PlantType.ObsidianWallNut ||
            plant.thePlantType == (int)PlantType.CaltropNut)
        {
            GameAPP.PlaySound(77, 0.5f, 1f);
            plant.FlashOnce();
            if (plant.thePlantType == (int)PlantType.TallIceNut || plant.thePlantType == (int)PlantType.ObsidianWallNut)
                transform.Translate(knockBack, 0f, 0f);
            else
                plant.TakeDamage(500);
            return null;
        }

        if (plant.TryProtectByCaltropPumpkin(this))
        {
            transform.Translate(knockBack, 0f, 0f);
            return null;
        }

        GameAPP.PlaySound(Random.Range(8, 10), 0.5f, 1f);
        CrashPlant(plant);
        return plant;
    }

    private void CrashPlant(Plant plant)
    {
        if (plant == null) return;
        int row = plant.thePlantRow;
        int col = plant.thePlantColumn;
        int pushCol = col - 1;
        while (pushCol >= 0 && Lawnf.Get1x1Plants(pushCol, row).Count > 0)
            pushCol--;

        if (pushCol < 0)
        {
            plant.Crashed(this);
            return;
        }

        for (int c = pushCol; c < col; c++)
        {
            foreach (var p in new List<Plant>(Lawnf.Get1x1Plants(c, row)))
            {
                if (p == null) continue;
                GameAPP.PlaySound(Random.Range(72, 74), 0.5f, 1f);
                p.FlashOnce();
                if (CreatePlant.Instance == null ||
                    CreatePlant.Instance.SetPlant(c - 1, row, p.thePlantType, p.gameObject, isFreeSet: true) == null)
                    p.Crashed(this);
            }
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        if (theStatus == (int)ZombieStatus.Raised && theHealth < theMaxHealth / 2)
        {
            ChangeStatus((int)ZombieStatus.Default);
            anim?.SetTrigger("jump");
        }

        foreach (Transform sprites in changeSprites)
        {
            if (sprites != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, sprites.gameObject);
        }
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
