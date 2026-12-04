using System.Collections;
using UnityEngine;
using PlantType = MixData.PlantType;

public class Hamburger : Shooter
{
    // Repeated peas retain the original draw weights.
    private static readonly int[][] ShotPools =
    {
        new[] { 0, 0, 0, 0, 39, 9 },
        new[] { 0, 0, 0, 0, 39, 9, 37, 55, 28 },
        new[] { 0, 0, 0, 0, 39, 9, 59, 86, 37, 55, 28 },
        new[] { 0, 0, 0, 0, 39, 9, 60, 15, 21, 24, 59, 86, 37, 55, 28 }
    };
    private static readonly PlantType[] StageIngredients =
    {
        PlantType.Cactus, PlantType.Melonpult, PlantType.WinterMelon
    };

    public GameObject r1;
    public GameObject r2;
    public GameObject r3;
    [SerializeField] private int stage;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        stage = Mathf.Clamp(stage, 0, StageIngredients.Length);
        if (stage > 0) UpdateStage(recover: false);
        else if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    public virtual void AddStage()
    {
        if (stage < StageIngredients.Length) AddStage(StageIngredients[stage]);
    }

    public bool AddStage(PlantType ingredient)
    {
        if (stage >= StageIngredients.Length || ingredient != StageIngredients[stage]) return false;
        stage++;
        UpdateStage(recover: true);
        return true;
    }

    public int GetMaxHealth(PlantType plantType)
    {
        float baseHealth = PlantDataManager.GetPlantData(plantType).plantHealth;
        return baseHealth > 0f ? Mathf.RoundToInt(baseHealth * (stage + 1)) : thePlantMaxHealth;
    }

    public virtual void GetMaxHealth()
    {
        thePlantMaxHealth = GetMaxHealth((PlantType)thePlantType);
    }

    private void UpdateStage(bool recover)
    {
        GetMaxHealth();
        if (recover) Recover(thePlantMaxHealth);
        thePlantAttackInterval = stage == 3 ? 2f : 2.5f;
        anim?.SetInteger("stage", stage);
        if (r1 != null) r1.SetActive(false);
        if (r2 != null) r2.SetActive(stage == 1);
        if (r3 != null) r3.SetActive(stage == 2);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        int[] pool = ShotPools[stage];
        int type = pool[Random.Range(0, pool.Length)];
        int damage = attackDamage + (stage == 1 ? 10 : stage >= 2 ? 20 : 0);
        if (type == 0)
        {
            int fire = Random.Range(0, 4);
            if (fire < 3)
            {
                type = (int)CreateBullet.BulletType.FirePea_yellow + fire;
                damage = 20 + 10 * fire;
            }
        }

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(.4f, .4f, 0f));
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x + .1f, origin.y, thePlantRow,
            type, (int)BulletMoveWay.MoveRight, damage, thePlantType);
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return shot != null ? shot.GetComponent<Bullet>() : null;
    }

    protected override Bullet Shoot2()
    {
        GameObject shot = stage > 0 ? AnimShoot() : null;
        return shot != null ? shot.GetComponent<Bullet>() : null;
    }

    public void AnimShoot2() => Shoot2();
    public void AnimShoot3() { if (stage > 1) AnimShoot(); }
    public void AnimShoot4() { if (stage > 2) AnimShoot(); }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        UpdateProduction(dt);
    }

    public override void ProducerUpdate() => UpdateProduction(Time.deltaTime);

    private void UpdateProduction(float dt)
    {
        if (thePlantProduceInterval <= 0f) return;
        thePlantProduceCountDown -= dt;
        if (thePlantProduceCountDown >= 0f) return;
        thePlantProduceCountDown = thePlantProduceInterval + Random.Range(-2, 3);
        SunBright();
        Invoke(nameof(ProduceSun), .5f);
    }

    public virtual void SunBright()
    {
        if (GameAPP.theGameStatus == 0 && isActiveAndEnabled)
            StartCoroutine(SunBrightRoutine());
    }

    private IEnumerator SunBrightRoutine()
    {
        for (float value = 4f; value > 1f; value -= .1f)
        {
            SetBrightness(gameObject, value);
            yield return new WaitForSeconds(.02f);
        }
        SetBrightness(gameObject, 1f);
    }

    public virtual void ProduceSun()
    {
        if (board == null || thePlantHealth <= 0) return;
        GameAPP.PlaySound(Random.Range(3, 5), .3f, 1f);
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, 0, 0);
    }
}
