using System.Collections.Generic;
using UnityEngine;

public class UltimateIceDoom : Plant
{
    private int _dmg = 1800;

    public GameObject targetPrefab;
    public List<GameObject> bodies;
    public GameObject portalIn;
    public GameObject portalOut;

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
    }

    public virtual void AnimPortal()
    {
        Explode(thePlantColumn, thePlantRow);
    }
    public virtual void AnimPreExplode()
    {
        GameAPP.PlaySound(39);
    }
    public override void AttributeEvent()
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40); Transform _portTr = transform.Find("Shoot") ?? transform.Find("shoot"); Vector3 _portOrig = _portTr != null ? _portTr.position : (transform.position + new Vector3(0.45f, 0.35f, 0f)); Port41BulletHelper.SpawnBullet(_portOrig.x, _portOrig.y, thePlantRow, 1, 0, _portDmg); GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f); } }
    }
    public virtual void Explode(int theColumn, int theRow)
    {
        if (board != null)
        {
            new BoardAction(board).SetDoom(theColumn, theRow, true, true, transform.position, 3600);
        }
        var rowZ = Lawnf.GetZombiesByRow(theRow);
        if (rowZ != null && rowZ.Count > 0 && rowZ[0] != null)
        {
            Lawnf.SetDroppedCard(rowZ[0].transform.position, (MixData.PlantType)thePlantType, 0);
        }
        ParticleManager.Instance?.SetParticle(85, transform.position, 11);
        if (Lawnf.TravelUltimate(40) && portalIn != null && portalOut != null)
        {
            portalIn.SetActive(true);
            portalOut.SetActive(true);
        }
        Die();
    }
    public virtual void LevelUp()
    {
        UpdateSprite();
    }
    public override bool OnCrash()
    {
        Explode(thePlantColumn, thePlantRow);
        return true;
    }
    public virtual void SetTarget(int theColumn, int theRow)
    {
        this.SetAttributeCountdown(0f);
        GameAPP.PlaySound(95, 0.5f, 1f);
        float x = Lawnf.GetBoxXFromColumn(theColumn);
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : Lawnf.GetBoxYFromRow(theRow);
        transform.position = new Vector3(x, y, transform.position.z);
        ParticleManager.Instance?.SetParticle(85, transform.position, 11);
    }
    public virtual void TryUseCard()
    {
        UpdateSprite();
    }
    public virtual void UpdateSprite()
    {
        Lawnf.ChangeSprite(thePlantHealth, Mathf.Max(1f, thePlantMaxHealth), gameObject);
    }

    public virtual void ActionOnZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) return;
        zombie.SetFreeze(4.0f);
        zombie.TakeDamage(3, _dmg > 0 ? _dmg : 1800);
    }
}

