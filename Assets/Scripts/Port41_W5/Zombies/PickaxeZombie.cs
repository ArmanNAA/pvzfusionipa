using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering;

public class PickaxeZombie : ConeZombie
{
    public Transform pickaxe;
    public Transform hat;
    public TextMeshPro progressText;
    public int pickaxeType;
    private SortingGroup textGroup;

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

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CancelAttack()
    {
        this.GetExtraState().digProgress = 0f;
        if (progressText != null) progressText.gameObject.SetActive(false);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void ChangeStatus()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public float GetLevelSpeed(int health)
    {
        if (pickaxeType == 0) return health <= 16000 ? 50f : 10f;
        if (pickaxeType == 1) return health <= 4000 ? 50f : 10f;
        return 10f;
    }
    public virtual void GetLevelSpeed()
    {
        if (GameAPP.theGameStatus != 0) return;
        this.GetExtraState().digSpeed = GetLevelSpeed((int)theHealth);
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
    protected override void ZombieUpdate(float dt)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        var st = this.GetExtraState();
        if (theAttackTarget != null && theAttackTarget.TryGetComponent<Plant>(out var pl))
        {
            st.digProgress = Mathf.Min(1f, st.digProgress + GetLevelSpeed((int)theHealth) * 0.01f * dt);
            if (progressText != null)
            {
                progressText.gameObject.SetActive(true);
                progressText.text = $"{Mathf.RoundToInt(st.digProgress * 100f)}%";
                progressText.transform.position = pl.transform.position + new Vector3(0f, 0.5f, 0f);
            }
            if (textGroup != null) textGroup.sortingLayerName = $"zombie{theZombieRow}";
        }
        else if (progressText != null)
        {
            progressText.gameObject.SetActive(false);
        }
    }
}
