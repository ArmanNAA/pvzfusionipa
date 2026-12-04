using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public class Pickaxe_a : Zombie
{
    protected SortingGroup textGroup;
    protected float progress;
    protected float digSpeed = 40f;
    private Plant digTarget;

    public TextMeshPro progressText;

    protected override void Awake()
    {
        base.Awake();
        if (progressText != null)
        {
            textGroup = progressText.GetComponent<SortingGroup>();
            if (textGroup != null) textGroup.sortAtRoot = true;
            progressText.gameObject.SetActive(false);
        }
    }

    protected override void Update()
    {
        base.Update();
        ZombieUpdate();
    }

    public virtual void CancelAttack()
    {
        theAttackTarget = null;
        isAttacking = false;
        anim?.SetBool("isAttacking", false);
        ClearDigProgress();
    }

    private void ClearDigProgress()
    {
        digTarget = null;
        progress = 0f;
        if (progressText != null) progressText.gameObject.SetActive(false);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void ZombieUpdate()
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (theAttackTarget == null || !theAttackTarget.TryGetComponent<Plant>(out var plant) || plant.thePlantHealth <= 0)
        {
            ClearDigProgress();
            return;
        }

        if (digTarget != plant)
        {
            digTarget = plant;
            progress = 0f;
        }
        if (plant.thePlantType == (int)MixData.PlantType.BedRockTallNut)
            progress = 0f;
        else
            progress += Time.deltaTime * digSpeed * 50f;

        if (progressText != null)
        {
            progressText.gameObject.SetActive(true);
            if (textGroup != null)
                textGroup.sortingLayerName = $"bullet{board?.VisualRow(plant.thePlantRow) ?? plant.thePlantRow}";
            progressText.text = $"{100f * progress / plant.thePlantHealth:F0}%";
            Vector3 foot = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
            progressText.transform.position = foot + Vector3.up * 0.5f;
        }
        if (progress > plant.thePlantHealth)
        {
            plant.Die();
            CancelAttack();
        }
    }
}
