using UnityEngine;

public class SnowDrown : DrownZombie
{
    public GameObject weaponPrefab;

    public virtual void AnimShoot() => GetDrownWeapon();

    public virtual void ChangeArmSpirte()
    {
        foreach (Transform arm in transform)
        {
            if (arm.CompareTag("ZombieArmUpper")) ChangeArmSpirte(arm.gameObject);
        }
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm.TryGetComponent<SpriteRenderer>(out var renderer)) renderer.enabled = false;
        if (arm.transform.childCount > 0) arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public new virtual DrownProjectile GetDrownWeapon() => DrownTrident.Launch(this, weaponPrefab, true);

    protected override DrownProjectile MakeDrownWeapon() => GetDrownWeapon();
}
