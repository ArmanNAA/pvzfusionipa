using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class UltimateSunflower : Producer
{
    public GameObject blink;

    public override bool SuperSkill()
    {
        if (board == null || blink == null) return false;
        CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * .75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66);
        bool release = blink.activeSelf;
        blink.SetActive(!release);
        if (release && this.GetAttributeCount() >= attackDamage)
        {
            Shoot(this.GetAttributeCount());
            this.SetAttributeCount(0);
            InitText();
        }
        return true;
    }

    protected override void ProduceSun()
    {
        if (board == null) return;
        CreateParticle.SetParticle(63, shadow.transform.position, thePlantRow);
        GameAPP.PlaySound(Random.Range(3, 5), .3f, 1f);
        GameAPP.PlaySound(61);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.BigSun, 0);
        Transform muzzle = transform.Find("Shoot") ?? transform;
        ConsumeBullets(muzzle, bullet =>
        {
            var go = CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 2, bullet.transform.position, true);
            if (go == null) return;
            if (!go.TryGetComponent<CoinSun>(out var sun)) sun = go.AddComponent<CoinSun>();
            sun.BindGardenDrop(board, 5, SunAction);
            sun.theMoveType = 2;
            sun.followValue = bullet.Damage;
            sun.target = muzzle;
        });
    }

    internal static int ConsumeBullets(Transform muzzle, Action<Bullet> onBullet = null)
    {
        var consumed = new HashSet<Bullet>();
        foreach (var hit in Physics2D.OverlapCircleAll(muzzle.position, 2f, LayerMask.GetMask("Bullet")))
        {
            var bullet = hit.GetComponentInParent<Bullet>();
            if (bullet == null || bullet.isZombieBullet || bullet.theBulletType == 165 || !consumed.Add(bullet)) continue;
            ParticleManager.Instance?.SetParticle(33, bullet.transform.position, bullet.theBulletRow);
            onBullet?.Invoke(bullet);
            bullet.Die();
        }
        return consumed.Count;
    }

    public void SunAction(int value)
    {
        if (board == null || blink == null) return;
        this.AddAttributeCount(blink.activeSelf ? 2 * value : value);
        if (!blink.activeSelf && this.GetAttributeCount() >= attackDamage)
        {
            this.AddAttributeCount(-attackDamage);
            Shoot(attackDamage);
        }
        bool upgraded = Lawnf.TravelUltimate(39);
        int maximum = attackDamage * (upgraded ? 12 : 4);
        if (this.GetAttributeCount() > maximum)
        {
            this.SetAttributeCount(maximum);
            board.GetSun(upgraded ? 45 : 15);
        }
        InitText();
    }

    public void Shoot(int damage)
    {
        Vector3 pos = (transform.Find("Shoot") ?? transform).position + new Vector3(Random.Range(-.5f, .5f), Random.Range(-.5f, .5f));
        var go = CreateBullet.Instance?.SetBullet(pos.x, pos.y, thePlantRow, 165, 0);
        if (go != null && go.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            if (bullet is Bullet_ultimateSun sun) sun.raised = Lawnf.TravelUltimate(38);
        }
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
