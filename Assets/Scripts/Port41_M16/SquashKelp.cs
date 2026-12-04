using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class SquashKelp : Tanglekelp
{
    private bool grabRunning;

    protected override void GrabPrepare()
    {
        base.GrabPrepare();
        if (TargetZombie.TryGetComponent(out SortingGroup zombieGroup) && grab.TryGetComponent(out SortingGroup plantGroup))
            plantGroup.sortingOrder = zombieGroup.sortingOrder + 1;

        foreach (var parameter in anim.parameters)
        {
            if (parameter.name != "down" || parameter.type != AnimatorControllerParameterType.Trigger) continue;
            anim.SetTrigger(parameter.nameHash);
            break;
        }
    }

    protected override void Grab()
    {
        if (grabRunning || TargetZombie == null) return;
        grabRunning = true;
        StartCoroutine(Moving());
    }

    protected void AnimSquash()
    {
        foreach (var contact in Physics2D.OverlapCircleAll(shadow.transform.position, 1f, zombieLayer))
        {
            if (contact.TryGetComponent(out Zombie target) && target.board == board
                && target.theZombieRow == thePlantRow && !target.isMindControlled)
                target.TakeSourcedDamage(DamageType.MaxDamage, this.ScaleMaLiangDamage(600), (MixData.PlantType)thePlantType);
        }
    }

    protected override IEnumerator Moving()
    {
        Zombie target = TargetZombie;
        if (target != null && target.TryGetComponent(out SortingGroup group))
        {
            group.sortingOrder = -1;
            group.sortingLayerID = 0;
        }

        for (float elapsed = 0f; elapsed < 0.5f; elapsed += Time.deltaTime)
        {
            grab.transform.position += Vector3.down * Time.deltaTime;
            yield return null;
        }

        if (target != null && target.theStatus != (int)ZombieStatus.Dying)
        {
            var origin = target.shadow.transform.position;
            target.Die(2);
            CreateParticle.SetParticle(32, origin, thePlantRow);
            AdvantureMission.TryAddCount((AdvantureLevel)28);
        }
        ReleaseGrab();
        grabRunning = false;
        this.SetPlantStatus(PlantStatus.Default);
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() >= 3)
        {
            GameAPP.PlaySound(24);
            SetWaterSplat(shadow.transform.position, Vector2.one * 0.4f);
            Die();
        }
    }
}
