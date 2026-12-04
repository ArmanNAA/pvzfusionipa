using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class DragonPot : CherryPot
{
    private const float nomalAdd = 0.3f;
    private const float cherrySpeedBonus = 0.1f;
    public SortingGroup head;
    public float damageUpdater;
    public float jalaCD;
    public float cherryCD;
    private readonly HashSet<Plant> buffedPlants = new HashSet<Plant>();

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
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
        if (Lawnf.TravelAdvanced(20)) thePlantSpeed = Mathf.Min(4f, thePlantSpeed + 0.5f);
        if (head != null) head.enabled = true;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        cherryCD = Mathf.Max(0f, cherryCD - Time.deltaTime);
    }

    private async void AddSpeed(Plant plant, float value, int during)
    {
        if (plant == null) return;
        var token = plant.GetCancellationTokenOnDestroy();
        int seconds = Lawnf.TravelAdvanced(36) ? during * 2 : during;
        float previousSpeed = plant.thePlantSpeed;
        plant.AddSpeed(value);
        float delta = plant.thePlantSpeed - previousSpeed;
        if (await UniTask.Delay(System.TimeSpan.FromSeconds(seconds), cancellationToken: token)
            .SuppressCancellationThrow()) return;
        if (plant != null && plant.thePlantHealth > 0) plant.AddSpeed(-delta);
    }
    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        ClearDamageBonus();
        Lawnf.SetDroppedCard(transform.position, 0);
    }
    public override void InfluenceByJalapeno()
    {
        if (board == null || jalaCD > 0f) return;
        jalaCD = .2f;
        var fire = PlantMixTreeManager.GetTree((MixData.PlantType)16);
        var pea = PlantMixTreeManager.GetTree((MixData.PlantType)0);
        var mushroom = PlantMixTreeManager.GetTree((MixData.PlantType)14);
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant == this || plant.isPot || plant.isPumpkin || plant.isFly) continue;
            var type = (MixData.PlantType)plant.thePlantType;
            if ((int)type is 927 or 946 || fire?.CanMixInto(type) != true) continue;
            if (pea?.CanMixInto(type) == true || mushroom?.CanMixInto(type) == true)
                plant.StartCoroutine(JalaPot.TemporarySpeed(plant, .05f, 5f));
            plant.Recover(thePlantMaxHealth / 3);
        }
    }
    public override void OnCreate(int theColumn, int theRow)
    {
        if (board != null) board.EnsureGridSystem();
    }
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        ClearDamageBonus();
        if (board != null) board.EnsureGridSystem();
        UpdateDamage();
    }
    protected override void OnUpdate()
    {
        jalaCD = Mathf.Max(0f, jalaCD - Time.deltaTime);
        damageUpdater -= Time.deltaTime;
        if (damageUpdater > 0f) return;
        damageUpdater = 1f;
        UpdateDamage();
    }
    public virtual async void PierdUpdate()
    {
        var token = this.GetCancellationTokenOnDestroy();
        while (!token.IsCancellationRequested && this != null)
        {
            if (await UniTask.Delay(6000, cancellationToken: token).SuppressCancellationThrow()) return;
            if (board == null || GameAPP.theGameStatus != 0) continue;
            int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 900);
            new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: dmg);
            new BoardAction(board).CreateFireLine(thePlantRow, dmg);
        }
    }
    public override void RecoverAll()
    {
        RecoverAll(true);
    }

    public virtual void UpdateDamage()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        buffedPlants.RemoveWhere(plant =>
        {
            if (plant == null) return true;
            if (plant.thePlantColumn == thePlantColumn && plant.thePlantRow == thePlantRow) return false;
            plant.ModifyDamage(PlantDamageAdder.DragonPot, 0f);
            return true;
        });

        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (!CanReceiveRecovery(plant) || plant == this || plant.isPot || buffedPlants.Contains(plant)) continue;
            var type = (MixData.PlantType)plant.thePlantType;
            bool doubleRecipe = type == MixData.PlantType.CherryJalapeno || CanMixFrom(MixData.PlantType.CherryJalapeno, plant);
            bool singleRecipe = type is MixData.PlantType.CherryBomb or MixData.PlantType.Jalapeno
                || CanMixFrom(MixData.PlantType.CherryBomb, plant) || CanMixFrom(MixData.PlantType.Jalapeno, plant);
            if (!doubleRecipe && !singleRecipe) continue;
            plant.ModifyDamage(PlantDamageAdder.DragonPot, doubleRecipe ? 2f * nomalAdd : nomalAdd);
            buffedPlants.Add(plant);
        }
    }

    private void ClearDamageBonus()
    {
        foreach (var plant in buffedPlants)
            if (plant != null) plant.ModifyDamage(PlantDamageAdder.DragonPot, 0f);
        buffedPlants.Clear();
    }

    public override void RecoverAll(bool real)
    {
        if (board == null || GameAPP.theGameStatus != 0 || cherryCD > 0f) return;
        cherryCD = 0.2f;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (!CanReceiveRecovery(plant) || plant.thePlantType == (int)MixData.PlantType.UltimateChomper ||
                !CanMixFrom(MixData.PlantType.CherryBomb, plant)) continue;

            if (CanMixFrom(MixData.PlantType.Peashooter, plant) || CanMixFrom(MixData.PlantType.ThreePeater, plant))
                AddSpeed(plant, cherrySpeedBonus, 5);
            plant.Recover(thePlantMaxHealth / 3);
        }
    }
}
