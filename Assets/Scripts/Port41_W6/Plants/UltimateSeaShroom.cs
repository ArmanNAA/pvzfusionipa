using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class UltimateSeaShroom : Shooter
{
    public enum Status { Default, Ice, Hypno, Doom }
    public List<GameObject> heads;
    public List<GameObject> tentacles;
    public List<GameObject> iceTentacles;
    public Status status;
    public Transform stem;
    public SortingGroup g;

    protected override void Awake()
    {
        base.Awake();
        SetAttributeCountdown(15f);
        if (stem != null && stem.TryGetComponent(out g)) g.sortAtRoot = true;
    }

    public override void AttributeEvent()
    {
        if (board == null || shadow == null) return;
        anim.SetTrigger("shoot2");
        SetAttributeCountdown(status == Status.Hypno ? 25f : 15f);
        Vector2 center = (Vector2)shadow.transform.position + Vector2.one;
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(6f, 3f), 0f, zombieLayer))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.theZombieRow != thePlantRow ||
                !Lawnf.InLandStatus(zombie) || zombie.isMindControlled) continue;
            if (stem != null) stem.position = zombie.Position;
            anim.SetTrigger("knockback");
            if (g != null) g.sortingLayerName = $"bullet{board.VisualRow(thePlantRow)}";
            break;
        }
    }

    public void AnimKnockBack()
    {
        if (stem == null) return;
        foreach (var hit in Physics2D.OverlapCircleAll(stem.position, 1f, zombieLayer))
        {
            if (!hit.TryGetComponent<Zombie>(out var target) || target.theZombieRow != thePlantRow ||
                !Lawnf.InLandStatus(target)) continue;
            target.KnockBack(3f);
            target.SetGrap(15f);
        }
    }

    protected override Bullet Shoot1()
    {
        if (board == null || shoot == null) return null;
        var first = FireSeaBullet(shoot.position);
        GameAPP.PlaySound(57, .5f);
        if (Lawnf.TravelUltimate(45))
        {
            FireSeaBullet(shoot.position + Vector3.right * .5f);
            FireSeaBullet(shoot.position - Vector3.right * .5f);
        }
        return first;
    }

    private Bullet FireSeaBullet(Vector3 origin)
    {
        var unit = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow, 182, 0);
        if (unit == null || !unit.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.parentPlant = gameObject;
        bullet.fromType = (PlantType)thePlantType;
        return bullet;
    }

    protected override Bullet Shoot2()
    {
        if (tentacles == null || tentacles.Count <= (int)status || shoot2 == null || board == null) return null;
        var prefab = tentacles[(int)status];
        if (prefab == null) return null;
        var unit = Instantiate(prefab, shoot2.position, Quaternion.identity, board.transform);
        if (unit.TryGetComponent<Tentacle>(out var grabber))
            grabber.Configure(this, (int)status, shadow.transform.position + new Vector3(2f, 2f));
        if (unit.TryGetComponent<SortingGroup>(out var layer)) layer.sortingLayerName = "particle11";
        UpdateText();
        if (status == Status.Doom) ChangeStatus((PlantType)19, false);
        return null;
    }

    public void AnimShoot2() => Shoot2();

    public bool TryUseCard(PlantType seed)
    {
        if ((int)seed is not (8 or 10 or 11)) return false;
        ChangeStatus(seed);
        return true;
    }

    public void ChangeStatus(PlantType seed, bool eat = true)
    {
        switch ((int)seed)
        {
            case 8: status = Status.Hypno; Recover(1000); break;
            case 10: status = Status.Ice; Recover(1000); break;
            case 11: status = Status.Doom; Recover(1000); break;
            case 19: status = Status.Default; break;
        }
        if (iceTentacles != null)
            foreach (var tip in iceTentacles) if (tip != null) tip.SetActive(status == Status.Ice);
        if (heads != null)
            for (int i = 0; i < heads.Count; i++) if (heads[i] != null) heads[i].SetActive(i == (int)status);
        if (!eat) return;
        if (attributeCountdown > 1.5f) SetAttributeCountdown(1.5f);
        GameAPP.PlaySound(62, .5f);
        EatSeaShroom(5);
    }

    public void EatSeaShroom(int count)
    {
        this.AddAttributeCount(count);
        UpdateText();
        if (status != Status.Ice || board == null) return;
        foreach (var plant in Lawnf.GetPlantsByRow(thePlantRow))
            if (plant != null && plant != this) plant.GetShield(300f);
    }

    protected override int GetDamage(int damage)
    {
        if (this.GetAttributeCount() <= 0)
            return base.GetDamage(Mathf.Min(status == Status.Ice ? 20 : 200, damage));
        this.AddAttributeCount(-1);
        return 1;
    }

    protected override bool Instead(int damage)
    {
        if (status == Status.Hypno && board != null)
        {
            foreach (var zombie in Lawnf.GetAllZombies(board))
            {
                if (zombie == null || !zombie.isMindControlled || zombie.beforeDying || zombie.theStatus == 1) continue;
                zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (PlantType)thePlantType);
                return true;
            }
        }
        return base.Instead(damage);
    }

    public override void TakeDamage(int damage)
    {
        if (damage > 0 && !Instead(damage)) base.TakeDamage(GetDamage(damage));
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
