using System.Collections.Generic;
using UnityEngine;

public class DeathChomper : Plant
{
    // Keep the inherited field key from the original iOS prefab.
    [SerializeField] public float swallowMaxCountDown = 40f;

    private bool pendingBite;

    protected override void Start()
    {
        base.Start();
        this.SetPlantStatus(PlantStatus.Chomper_bite);
        this.SetAttributeCountdown(15f);
        anim?.Play("rest");
    }

    public override void AttributeEvent()
    {
        this.SetPlantStatus(PlantStatus.Default);
        anim?.SetTrigger("recover");
    }

    private void OnMouseDown()
    {
        if (Mouse.Instance != null && Mouse.Instance.theItemOnMouse == null
            && !TouchSkillRouter.ModalOpen && !TouchSkillRouter.IsPointerOverUI(-1, Input.mousePosition, out _))
            Bite();
    }

    public void Bite()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || this.GetPlantStatus() != PlantStatus.Default)
            return;

        this.SetPlantStatus(PlantStatus.Chomper_bite);
        this.SetAttributeCountdown(1f);
        pendingBite = true;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("bite");
        else
            AnimBite();
    }

    public void AnimBite()
    {
        if (!pendingBite || board == null || !this.IsPlantActive()) return;
        pendingBite = false;
        GameAPP.PlaySound(49, 0.5f, 1f);

        int nextColumn = thePlantColumn + 1;
        int columns = board.SceneLayout?.Columns ?? board.boxType.GetLength(0);
        var action = board.boardAction;
        if (nextColumn < columns)
        {
            var plants = Lawnf.Get1x1Plants(nextColumn, thePlantRow);
            plants.RemoveAll(plant => IsProtected(plant) || plant.thePlantType == thePlantType);
            KillPlants(plants);
            action.SetDoom(nextColumn, thePlantRow, false, damage: attackDamage, fromType: thePlantType);
        }

        this.SetPlantStatus(PlantStatus.Chomper_bite);
        this.SetAttributeCountdown(30f);
        action.CreateFireLine(thePlantRow, damage: attackDamage, fromType: thePlantType);
        Transform attackOrigin = transform.Find("Shoot");
        DeathMine.SetVo(this, attackOrigin != null ? attackOrigin.position : transform.position);
    }

    private static bool IsProtected(Plant plant)
    {
        return plant == null || plant.isFly || TypeMgr.IsLily(plant) || TypeMgr.IsPot(plant)
            || TypeMgr.DoubleBoxPlants(plant.thePlantType) || plant.thePlantType == 254;
    }

    public static void KillPlants(List<Plant> plants)
    {
        if (plants == null) return;
        foreach (Plant plant in plants)
        {
            if (plant == null) continue;
            Vector3 cardPosition = (plant.shadow != null ? plant.shadow.transform.position : plant.transform.position) + Vector3.up * 0.5f;
            var type = (MixData.PlantType)plant.thePlantType;
            bool cursed = plant.GetEffects().ContainsKey(EffectType.Curse);
            plant.Die();
            if (Random.Range(0, 2) == 0 || cursed || Lawnf.TravelAdvanced(28))
                Lawnf.SetDroppedCard(cardPosition, type);
        }
    }
}
