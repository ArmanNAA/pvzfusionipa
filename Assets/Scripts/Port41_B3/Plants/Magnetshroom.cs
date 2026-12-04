using System.Collections;
using UnityEngine.Rendering;
using UnityEngine;

public class Magnetshroom : Plant
{
    protected BucketType attrackType;
    protected LayerMask magnetLayer;
    public GameObject obj;
    public float duration = 15f;
    public Vector2 targetPosition;
    public GameObject targetItem;
    protected float attrackRange = 4.2f;
    protected float attrackMaxTime = 15f;
    protected float rangeRow = 1f;

    private float _digestTimer;
    protected virtual bool UsesRegularAttraction => true;

    protected override void Update()
    {
        base.Update();
        if (!UsesRegularAttraction || GameAPP.theGameStatus != 0)
        {
            return;
        }
        if (_digestTimer > 0f)
        {
            _digestTimer -= Time.deltaTime;
            if (_digestTimer <= 0f && anim != null)
            {
                anim.SetTrigger("recover");
            }
            return;
        }
        MagnetUpdate();
    }

    private void MagnetUpdate()
    {
        if (Board.Instance == null || Board.Instance.zombieArray == null)
        {
            return;
        }
        Zombie target = null;
        float bestDist = float.MaxValue;
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (z.isMindControlled || z.theStatus == 1 || z.theStatus == 3 || z.theStatus == 9) continue;
            if (Mathf.Abs(z.theZombieRow - thePlantRow) > rangeRow) continue;
            bool hasMetal = (z.theSecondArmor != null && z.theSecondArmorType == 2 && z.theSecondArmorHealth > 0)
                         || HasAttractableFirstArmor(z);
            if (!hasMetal) continue;
            float d = Vector2.Distance(transform.position, item.transform.position);
            if (d <= attrackRange && d < bestDist)
            {
                bestDist = d;
                target = z;
            }
        }
        if (target != null)
        {
            _digestTimer = attrackMaxTime;
            if (anim != null) anim.SetTrigger("attrack");
            if (target.theSecondArmor != null && target.theSecondArmorType == 2 && target.theSecondArmorHealth > 0)
            {
                target.TakeDamage(0, target.theSecondArmorHealth);
            }
            else if (HasAttractableFirstArmor(target))
            {
                target.TakeDamage(4, target.theFirstArmorHealth);
            }
            GameAPP.PlaySound(Random.Range(14, 16));
        }
    }

    public override void AttributeEvent()
    {
        var group = MagnetSystem.GetPlants(this);
        foreach (var p in group)
        {
            if (p is MagnetBox mb) mb.AddMagnet(attrackType, null);
        }
        if (anim != null) anim.Play("recover");
    }

    protected override void Awake()
    {
        base.Awake();
        magnetLayer = LayerMask.GetMask("Zombie");
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (anim != null && anim.speed <= 0f) anim.speed = 1f;
    }

    protected virtual void SearchZombieWithIron()
    {
        if (this == null) return;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, attrackRange))
        {
        if (col != null && col.TryGetComponent<Zombie>(out var z) && TryAttrackZombie(z)) break;
        }
    }

    protected virtual bool TryAttrackZombie(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1) return false;
        if (Mathf.Abs(zombie.theZombieRow - thePlantRow) > rangeRow) return false;
        if (zombie.theSecondArmor != null && zombie.theSecondArmorType == 2 && zombie.theSecondArmorHealth > 0)
        {
            if (zombie is LadderZombie lz) lz.LoseLadder();
            else if (zombie is IronGargantuar ig) ig.LoseIronHead();
            targetItem = zombie.theSecondArmor;
            zombie.TakeDamage(0, zombie.theSecondArmorHealth);
            AttrackItem(targetItem, zombie.theZombieRow);
            return true;
        }
        if (HasAttractableFirstArmor(zombie))
        {
            targetItem = zombie.theFirstArmor;
            zombie.TakeDamage(4, zombie.theFirstArmorHealth);
            AttrackItem(targetItem, zombie.theZombieRow);
            return true;
        }
        return false;
    }

    private static bool HasAttractableFirstArmor(Zombie zombie)
    {
        return zombie.theFirstArmor != null && zombie.theFirstArmorHealth > 0 &&
            (zombie.theFirstArmorType == 2 || (zombie.theFirstArmorType == 8 && zombie is IronBalloonZombie));
    }

    protected virtual Bucket AttrackItem(GameObject item, int theRow)
    {
        if (item == null) return null;
        attributeCountdown = attrackMaxTime;
        _digestTimer = attrackMaxTime;
        GameAPP.PlaySound(83, 0.5f, 1f);
        StartCoroutine(MoveObject(item, transform.position, 0.45f));
        return null;
    }

    protected virtual void ChangeLayer()
    {
        if (this == null) return;
        if (targetItem != null && targetItem.TryGetComponent<SortingGroup>(out var sg))
        {
        sg.sortingLayerName = $"plant{thePlantRow}";
        sg.sortingOrder = baseLayer + 5;
        }
    }

    protected virtual void MoveIronItem()
    {
        if (targetItem != null)
        {
            targetItem.transform.position = Vector3.Lerp(targetItem.transform.position, transform.position, Time.deltaTime * 6f);
        }
    }

    protected virtual IEnumerator MoveObject(GameObject obj, Vector2 targetPosition, float duration)
    {
        if (obj == null) yield break;
        Vector2 startPos = obj.transform.position;
        float elapsed = 0f;
        float dur = Mathf.Max(0.1f, duration);
        while (elapsed < dur && obj != null)
        {
            obj.transform.position = Vector2.Lerp(startPos, targetPosition, elapsed / dur);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (obj != null) obj.transform.position = targetPosition;
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (this == null) return;
        if (targetItem != null)
        {
            if (thePlantType != 1102 && targetItem.TryGetComponent<Bucket>(out var bucket))
                bucket.DropFromMagnet();
            else
                Destroy(targetItem);
            targetItem = null;
        }
    }
}
