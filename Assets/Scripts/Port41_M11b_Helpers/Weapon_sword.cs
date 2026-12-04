using System.Collections.Generic;
using UnityEngine;

public class Weapon_sword : PlayerWeapon
{
    public List<Weapon_sword_item> swords = new List<Weapon_sword_item>();
    private readonly float rotationRadius = 1.6f;
    private readonly float rotationSpeed = 180f;
    public GameObject swordPrefab;
    private readonly List<GameObject> bigSwords = new List<GameObject>();
    public GameObject bigSwordPrefab;

    public void AttackZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return;
        zombie.TakeDamage(0, Mathf.Max(AttackDamage, 60));
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.PeaSplat, zombie.transform.position, zombie.theZombieRow);
        GameAPP.PlaySound((int)SoundType.Sword, 0.5f, 1.0f);
    }

    public override void OnUpdate()
    {
        base.OnUpdate();
        int targetCount = Mathf.Max(0, level);
        while (swords.Count < targetCount && swordPrefab != null)
        {
            var go = Instantiate(swordPrefab, transform.position, Quaternion.identity, transform);
            if (!go.TryGetComponent<Weapon_sword_item>(out var item))
                item = go.AddComponent<Weapon_sword_item>();
            item.owner = this;
            swords.Add(item);
        }
        while (swords.Count > targetCount)
        {
            int last = swords.Count - 1;
            var rem = swords[last];
            swords.RemoveAt(last);
            if (rem != null) Destroy(rem.gameObject);
        }

        Vector3 pivot = player != null && player.center != null ? player.center.position : transform.position;
        Vector3 baseScale = swordPrefab != null ? swordPrefab.transform.localScale : Vector3.one;
        float speedFactor = loadingSpeed > 0f ? loadingSpeed : 1f;
        float scaleMul = Mathf.Max(0.5f, 1f + (speedFactor - 1f) * 0.25f);
        int activeCount = Mathf.Max(1, swords.Count);
        for (int i = 0; i < swords.Count; i++)
        {
            var sw = swords[i];
            if (sw == null) continue;
            float angleDeg = Time.time * rotationSpeed + i * (360f / activeCount);
            float rad = angleDeg * Mathf.Deg2Rad;
            sw.transform.position = new Vector3(
                pivot.x + Mathf.Cos(rad) * rotationRadius,
                pivot.y + Mathf.Sin(rad) * rotationRadius,
                0f);
            sw.transform.eulerAngles = new Vector3(0f, 0f, angleDeg);
            sw.transform.localScale = new Vector3(
                baseScale.x * scaleMul,
                baseScale.y * scaleMul,
                baseScale.z * scaleMul);
        }
    }

    protected override void Shoot()
    {
        if (swordPrefab != null && swords.Count < 6)
        {
            var go = Instantiate(swordPrefab, transform.position, Quaternion.identity, transform);
            if (!go.TryGetComponent<Weapon_sword_item>(out var item))
                item = go.AddComponent<Weapon_sword_item>();
            item.owner = this;
            swords.Add(item);
        }
    }

    private Weapon_sword_item GetSword()
    {
        GameObject prefab = swordPrefab != null ? swordPrefab : Resources.Load<GameObject>("_other/playerweapon/sword/Sword_item");
        GameObject go = prefab != null ? Instantiate(prefab, transform.position, Quaternion.identity, transform) : new GameObject("SwordItem");
        if (prefab == null) go.transform.SetParent(transform, false);
        if (!go.TryGetComponent<Weapon_sword_item>(out var item))
            item = go.AddComponent<Weapon_sword_item>();
        item.owner = this;
        swords.Add(item);
        return item;
    }
}
