using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Pumpiner : Plant
{
    public List<MixData.PlantType> contains = new List<MixData.PlantType>();
    public UnityEvent<PumpinerChestMenu> onOpenChest;
    public bool gambling;

    protected override void Start()
    {
        base.Start();
        Check();
    }

    protected virtual bool RejectsOccupiedCell => true;
    protected bool IsSuperRandom => board != null && board.boardTag.isHappyRandom;

    public virtual bool Add(MixData.PlantType thePlantType, bool ignoreStack = false, bool fromPumpiner = false)
    {
        if (gambling || board == null || (int)thePlantType < 0) return false;

        int currentCount = 0;
        var uniqueTypes = new HashSet<MixData.PlantType>();
        foreach (var stored in contains)
        {
            uniqueTypes.Add(stored);
            if (stored == thePlantType) currentCount++;
        }
        int uniqueCardLimit = IsSuperRandom ? 54 : 27;
        if (currentCount == 0 && uniqueTypes.Count >= uniqueCardLimit) return false;

        int baseLimit = IsSuperRandom ? 64 :
            32 >> Mathf.Clamp((int)TreasureData.GetCardLevel(thePlantType), 0, 5);
        int stackLimit = Lawnf.TravelAdvanced(AdvBuff.堆叠升级) ? baseLimit * 2 : baseLimit;
        if (!ignoreStack && currentCount >= stackLimit) return false;

        // The chest menu groups this list and removes one matching card per withdrawal.
        contains.Add(thePlantType);
        return true;
    }

    public virtual void Add() => SaveCard();

    public virtual void Check()
    {
        if (!RejectsOccupiedCell || board == null) return;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant == this || plant.thePlantHealth <= 0
                || plant.isPot || plant.isLily || plant.isFly)
                continue;

            Vector2 position = transform.position;
            Die(8);
            Lawnf.SetDroppedCard(position, (MixData.PlantType)thePlantType);
            InGameText.Instance?.ShowText("这个格子有植物了", 3f, -400f);
            return;
        }
    }

    public override bool OnClicked(Mouse mouse)
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || contains.Count == 0
            || Mouse.Instance?.theItemOnMouse != null)
            return false;

        if (UIResourcesLoader.Push<PumpinerChestMenu>(UIType.PumpinerChestMenu, out var menu) == null || menu == null)
            return false;

        menu.pumpiner = this;
        menu.InitPlants();
        Time.timeScale = 0f;
        onOpenChest?.Invoke(menu);
        return true;
    }

    public bool SaveCard(CardUI card)
    {
        if (!(card is DroppedCard dropped) || !dropped.isAvailable || !dropped.gameObject.activeInHierarchy
            || !Add((MixData.PlantType)dropped.theSeedType, fromPumpiner: dropped.fromPumpiner))
            return false;

        GameAPP.PlaySound(22, 0.5f, 1f);
        return true;
    }

    public virtual void SaveCard()
    {
        Mouse mouse = Mouse.Instance;
        if (mouse == null || !(mouse.theCardOnMouse is DroppedCard dropped) || !SaveCard(dropped)) return;

        dropped.Consume();
        Destroy(mouse.theItemOnMouse);
        mouse.ClearItemOnMouse();
    }

    internal virtual bool TryTakeCard(MixData.PlantType type) => contains.Remove(type);
}
