using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class ShieldLichen : Lichen
{
    private bool zhanhou;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        attributeCountdown = 1f;
        zombieList.Clear();
        Vector2 center = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up * 0.7f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.isMindControlled
                || Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1 || !Lawnf.InPcLandStatus(zombie.theStatus)
                || zombieList.Contains(zombie)) continue;

            zombieList.Add(zombie);
            SummonWeapon(zombie);
        }

        if (zombieList.Count == 0) return;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
            AnimShoot();
    }

    public virtual async void SummonWeapon(Zombie zombie)
    {
        if (zombie == null || weapon == null) return;
        var token = this.GetCancellationTokenOnDestroy();
        GameObject copy = Instantiate(weapon, zombie.Position, Quaternion.identity, transform);
        var sorting = copy.GetComponent<SortingGroup>() ?? copy.AddComponent<SortingGroup>();
        sorting.sortAtRoot = true;
        sorting.sortingLayerName = $"bullet{board?.VisualRow(zombie.theZombieRow) ?? zombie.theZombieRow}";
        if (!zhanhou && copy.transform.childCount > 1)
        {
            Transform alternate = copy.transform.GetChild(1);
            if (alternate.TryGetComponent<Animator>(out var alternateAnimator)) Destroy(alternateAnimator);
            if (alternate.childCount > 0 && alternate.GetChild(0).TryGetComponent<Renderer>(out var renderer))
                renderer.enabled = true;
        }

        copy.SetActive(true);
        try
        {
            for (float remaining = 0.5f; remaining > 0f && copy != null && weapon != null;)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
                if (copy == null || weapon == null) break;
                if (GameAPP.theGameStatus != 0) continue;
                remaining -= Time.deltaTime;
                int count = Mathf.Min(2, Mathf.Min(copy.transform.childCount, weapon.transform.childCount));
                for (int i = 0; i < count; i++)
                {
                    Transform template = weapon.transform.GetChild(i);
                    Transform visual = copy.transform.GetChild(i);
                    visual.localPosition = template.localPosition;
                    visual.localScale = template.localScale;
                }
            }
        }
        finally
        {
            if (copy != null) Destroy(copy);
        }
    }

    protected override async void AnimShoot()
    {
        if (board == null || !this.IsPlantActive()) return;

        bool firstStrike = !zhanhou;
        int damage = firstStrike ? Lawnf.Multiply(attackDamage, 2.5f) : attackDamage;
        foreach (Zombie zombie in zombieList)
        {
            if (zombie == null || zombie.isMindControlled || !Lawnf.InPcLandStatus(zombie.theStatus)) continue;
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (PlantType)thePlantType);
            if (!firstStrike) continue;
            if (zombie is IRedSignal signal) signal.BreakDown(thePlantColumn, thePlantRow);
            zombie.Launch();
        }

        if (firstStrike)
        {
            if (await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow()) return;
            zhanhou = true;
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }
}
