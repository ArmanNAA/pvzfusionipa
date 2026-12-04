using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

public class Lichen : Plant
{
    public GameObject weapon;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var shadowObject = new GameObject("Shadow");
            shadowObject.transform.SetParent(transform, false);
        }
        base.Awake();
        attributeCountdown = 1f;
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        attributeCountdown = 1f;
        zombieList.Clear();
        Vector2 center = (Vector2)transform.position + Vector2.up * 0.7f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (hit == null || !hit.TryGetComponent<Zombie>(out var zombie) ||
                !Lawnf.InLandStatus(zombie) || Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1 ||
                zombieList.Contains(zombie)) continue;

            zombieList.Add(zombie);
            ShowWeapon(zombie).Forget();
        }

        if (zombieList.Count == 0) return;

        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
            AnimShoot();
    }

    public virtual void SummonWeapon()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Zombie zombie = FindNearestZombieInRange(2f);
        if (Lawnf.InLandStatus(zombie)) ShowWeapon(zombie).Forget();
    }

    private async UniTask ShowWeapon(Zombie zombie)
    {
        if (weapon == null || zombie == null) return;
        GameObject copy = Instantiate(weapon, zombie.Position, Quaternion.identity, zombie.transform);
        if (!copy.TryGetComponent<SortingGroup>(out var sortingGroup))
            sortingGroup = copy.AddComponent<SortingGroup>();
        sortingGroup.sortAtRoot = true;
        sortingGroup.sortingLayerName = $"bullet{zombie.theZombieRow}";
        copy.SetActive(true);
        var cancellationToken = this.GetCancellationTokenOnDestroy();

        try
        {
            float remaining = 0.5f;
            while (remaining > 0f && copy != null && weapon != null && isActiveAndEnabled)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                if (copy == null || weapon == null) break;
                if (GameAPP.theGameStatus != 0) continue;
                remaining -= Time.deltaTime;
                int childCount = Mathf.Min(2, Mathf.Min(copy.transform.childCount, weapon.transform.childCount));
                for (int index = 0; index < childCount; index++)
                {
                    Transform templateChild = weapon.transform.GetChild(index);
                    Transform copyChild = copy.transform.GetChild(index);
                    copyChild.localPosition = templateChild.localPosition;
                    copyChild.localScale = templateChild.localScale;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            if (copy != null) Destroy(copy);
        }
    }

    protected virtual void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        foreach (Zombie zombie in zombieList)
        {
            if (Lawnf.InLandStatus(zombie))
                zombie.TakeSourcedDamage(DamageType.Shieldless, attackDamage, (MixData.PlantType)thePlantType);
        }
        GameAPP.PlaySound(UnityEngine.Random.Range(0, 3), 0.5f, 1f);
    }
}
