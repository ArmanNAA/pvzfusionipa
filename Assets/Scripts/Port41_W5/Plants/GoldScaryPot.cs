using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class GoldScaryPot : Plant
{
    private readonly List<PlantType> storedPlants = new List<PlantType>();
    private bool ultimate;
    private bool opened;

    public bool CanStore => !opened && this.GetAttributeCount() < 3;

    public bool TryEatPlant(PlantType type)
    {
        if (!CanStore) return false;
        storedPlants.Add(type);
        if (Lawnf.IsUltiPlant(type)) ultimate = true;
        else this.AddAttributeCount(Lawnf.IsBasicPlant((int)type) ? 1 : Lawnf.IsSuperPlant((int)type) ? 3 : 2);
        InitText();
        anim?.SetTrigger("get");
        GameAPP.PlaySound(56);
        return true;
    }

    public override bool OnClicked(Mouse mouse)
    {
        Hit();
        return true;
    }

    public override bool OnCrash()
    {
        Hit();
        return true;
    }

    public void Hit()
    {
        if (opened || board == null) return;
        opened = true;
        var go = GridItem.Spawn(thePlantColumn, thePlantRow, (int)GridItemType.ScaryPot_gold);
        if (go != null && go.TryGetComponent<ScaryPot>(out var pot))
        {
            int count = this.GetAttributeCount();
            if (ultimate || count > 0)
            {
                var choices = GameAPP.plantPrefab.GetRegisteredIds();
                choices.RemoveAll(id => TypeMgr.IsWaterPlant(id) || TypeMgr.FlyingPlants(id) || TypeMgr.IsPot(id)
                    || (ultimate ? !Lawnf.IsUltiPlant(id) || !board.boardTag.isSuperRandom && board.createPlant.LimTravel(id)
                        : count == 1 ? !Lawnf.IsBasicPlant(id) : count == 2 ? !Lawnf.IsSecondPlant(id) : !Lawnf.IsSuperPlant(id)));
                pot.thePlantType = choices.Count > 0 ? choices[Random.Range(0, choices.Count)] : (int)PlantType.Present;
                pot.theZombieType = -1;
            }
            pot.Hitted();
        }
        Die();
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
