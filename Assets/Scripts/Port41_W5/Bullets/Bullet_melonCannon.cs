using System.Collections.Generic;
using UnityEngine;

public class Bullet_melonCannon : Bullet_cannon
{
    private float spinSpeed;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { base.HitZombie(zombie); return; }
        z.TakeDamage(0, theBulletDamage);
        if (Board.Instance != null && Board.Instance.zombieArray != null)
        {
            var list = new List<GameObject>(Board.Instance.zombieArray);
            foreach (GameObject otherGo in list)
            {
                if (otherGo == null || otherGo == zombie || !otherGo.TryGetComponent<Zombie>(out var oz)) continue;
                if (oz.theStatus == 1 || oz.isMindControlled) continue;
                if (Vector2.Distance(oz.transform.position, z.transform.position) <= 1.6f)
                {
                    oz.TakeDamage(0, Mathf.Max(10, theBulletDamage / 2));
                }
            }
        }
        PlaySound(z);
        Die();
    }

    protected override void Update()
    {
        base.Update();
        if (transform.childCount == 0) return;

        var sprite = transform.GetChild(0);
        if (sprite.childCount > 1)
            sprite.GetChild(1).Rotate(0f, 0f, spinSpeed * Time.deltaTime);
    }

    public override void InitData()
    {
        base.InitData();
        spinSpeed = Random.Range(-360f, 360f);
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = true;
    }
}
