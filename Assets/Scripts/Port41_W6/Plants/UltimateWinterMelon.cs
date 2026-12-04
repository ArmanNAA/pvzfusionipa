using System.Collections.Generic;
using UnityEngine;

public class UltimateWinterMelon : Shooter
{
    public GameObject stage2;
    public GameObject stage3_1;
    public GameObject stage3_2;
    public bool summoning;

    protected override void Start()
    {
        base.Start();
        UpdateStage();
    }

    public override void OnCreate(int theColumn, int theRow) => PotEffects.MelonPotEffect(this);
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) => PotEffects.MelonPotEffect(this);

    private bool CheckZombie(Zombie target) => target != null && target.shadow != null && !target.isMindControlled
        && !target.beforeDying && !target.IsAwaitingVisibleEntrance && Lawnf.InPcLandStatus(target.theStatus);

    protected override GameObject SearchZombie()
    {
        Vector2 origin = shoot != null ? shoot.position : transform.position;
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (Zombie candidate in Lawnf.GetAllZombies(board))
        {
            if (!CheckZombie(candidate)) continue;
            float d = ((Vector2)candidate.shadow.transform.position - origin).sqrMagnitude;
            if (d >= distance) continue;
            nearest = candidate;
            distance = d;
        }
        return nearest != null ? nearest.gameObject : null;
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
        anim?.SetBool("shooting", SearchZombie() != null);
    }

    protected override Bullet Shoot1()
    {
        var enemy = SearchZombie();
        if (enemy == null) return null;
        var shot = FireMelon(enemy.GetComponent<Zombie>());
        if (this.GetAttributeFloat() > 0f) ExtraShoot();
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    public void ExtraShoot()
    {
        List<Zombie> targets = Lawnf.GetAllZombies(board);
        targets.RemoveAll(z => !CheckZombie(z));
        if (targets.Count > 0) FireMelon(targets[Random.Range(0, targets.Count)]);
    }

    private Bullet FireMelon(Zombie target)
    {
        Vector3 origin = shoot != null ? shoot.position : transform.position;
        var go = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, target.theZombieRow, target.gameObject,
            176, attackDamage, 1.8f, 1f);
        if (go == null || !go.TryGetComponent<Bullet_winterMelon_ultimate>(out var melon)) return null;
        melon.Damage = attackDamage;
        melon.fromType = (MixData.PlantType)thePlantType;
        melon.parentPlant = gameObject;
        return melon;
    }

    public override bool OnClicked(Mouse mouse)
    {
        TrySummon();
        return true;
    }

    public void TrySummon()
    {
        if (UltimateWinterCloud.Instance != null || summoning || this.GetAttributeCount() <= 50) return;
        summoning = true;
        anim?.SetTrigger("summon");
    }

    public void AnimSummon()
    {
        if (!summoning || board == null) return;
        bool sputter = Lawnf.Get1x1Plants(thePlantColumn, thePlantRow).Exists(p => p != null && p.thePlantType == (int)MixData.PlantType.MelonPot);
        UltimateWinterCloud.SetCloud(sputter);
        if (UltimateWinterCloud.Instance != null) UltimateWinterCloud.Instance.theStatus = this.GetPlantStatus();
        this.AddAttributeCount(-30);
        UpdateStage();
    }

    public void UpdateStage()
    {
        int count = this.GetAttributeCount();
        var state = count > 60 ? PlantStatus.UltimateWinterMelon_starOcean
            : count > 30 ? PlantStatus.UltimateWinterMelon_starCloud : PlantStatus.UltimateWinterMelon_starDust;
        this.SetPlantStatus(state);
        stage2?.SetActive(count > 30);
        stage3_1?.SetActive(count > 60);
        stage3_2?.SetActive(count > 60);
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
