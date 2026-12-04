using System.Collections.Generic;
using UnityEngine;

public class ThornsAloes : Thrower
{
    public GameObject blackBall;
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot() { if (board == null) return null; int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); var _portGo = Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 0, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); return _portGo; }

    public override void InfluenceByIceShroom()
    {
        thePlantSpeed = Mathf.Max(0.5f, thePlantSpeed);
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    protected override Bullet Shoot1()
    {
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 180);
        Zombie tz = ThrowerSearchZombie();
        Bullet first = null;
        if (tz != null && CreateBullet.Instance != null)
        {
            Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"), new Vector3(0.4f, 0.4f, 0f));
            GameObject go = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, tz.gameObject, GetBulletType(), dmg, 1.8f, flightTime);
            if (go != null && go.TryGetComponent<Bullet>(out var b)) first = b;
        }
        var rowPlants = Lawnf.GetPlantsByRow(thePlantRow);
        if (rowPlants != null)
        {
            int healed = 0;
            foreach (var p in rowPlants)
            {
                if (p == null) continue;
                p.Recover(Mathf.Max(40, p.thePlantMaxHealth / 15));
                healed++;
                if (healed >= 3) break;
            }
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return first;
    }
}
