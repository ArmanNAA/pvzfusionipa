using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public class SuperLevatation : Zombie
{
    private const float ShotInterval = 2f;
    private const int ContactDamage = 10;
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();
    public GameObject LinePrefab;
    public ParticleSystem attrackParticle;

    private LineRenderer lineRenderer;

    protected override void Awake()
    {
        base.Awake();
        theStatus = (int)ZombieStatus.Flying;
        attributeCountDown = ShotInterval;
        if (shoot != null) shoot.gameObject.SetActive(false);
        SetAttackEmission(false);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying)
            return;

        if (theSpeed != 0f && !IsAwaitingVisibleEntrance && attributeCountDown > 0f)
        {
            attributeCountDown -= dt;
            if (attributeCountDown <= 0f) AttributeEvent();
        }

        if (lineRenderer != null && shoot != null)
            lineRenderer.SetPosition(0, shoot.position);
    }

    public virtual void AttributeEvent()
    {
        attributeCountDown = ShotInterval;
        if (GetPlant() == null)
            return;

        if (shoot != null) shoot.gameObject.SetActive(true);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
            AnimShoot();
        GameAPP.PlaySound(127, 0.4f, 1f);
    }

    public virtual void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying)
            return;

        Plant target = GetPlant();
        if (target == null)
        {
            if (shoot != null) shoot.gameObject.SetActive(false);
            return;
        }

        if (LinePrefab != null && shoot != null && board != null)
        {
            GameObject beam = Instantiate(LinePrefab, transform);
            var sorting = beam.GetComponentInChildren<SortingGroup>() ?? beam.AddComponent<SortingGroup>();
            sorting.sortAtRoot = true;
            sorting.sortingLayerName = $"particle{board.VisualRow(Mathf.Min(target.thePlantRow, theZombieRow))}";
            lineRenderer = beam.GetComponentInChildren<LineRenderer>();
            if (lineRenderer != null)
            {
                lineRenderer.SetPosition(0, shoot.position);
                lineRenderer.SetPosition(1, target.shadow != null ? target.shadow.transform.position : target.transform.position);
                StartCoroutine(LaserFade(lineRenderer, beam));
            }
            else
            {
                Destroy(beam);
            }
        }

        GameAPP.PlaySound(128, 0.3f, 1f);
        AffectPlant(target, theAttackDamage);
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision) { }

    public virtual Plant GetPlant()
    {
        Vector2 origin = Position + Vector2.up * 0.5f;
        var candidates = new List<Plant>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(origin, 4f, LayerMask.GetMask("Plant", "TorchWood")))
        {
            if (contact.TryGetComponent<Plant>(out var plant) && IsTarget(plant))
                candidates.Add(plant);
        }

        var layers = candidates.OrderBy(plant => plant.isPumpkin)
            .ThenBy(plant => plant.isFly)
            .ThenBy(plant => TypeMgr.IsPot(plant));
        return (Lawnf.TravelDebuff(22)
            ? layers.ThenBy(TargetDistanceSquared)
            : layers.ThenByDescending(TargetDistanceSquared))
            .FirstOrDefault();
    }

    private float TargetDistanceSquared(Plant plant)
    {
        Vector2 target = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
        return (target - Position).sqrMagnitude;
    }

    private bool IsTarget(Plant plant) =>
        plant != null && plant.board == board && plant.thePlantHealth > 0 && !TypeMgr.IsPickaxeStar(plant.thePlantType);

    private IEnumerator LaserFade(LineRenderer beam, GameObject beamObject)
    {
        yield return new WaitForSeconds(0.2f);
        float alpha = 1f;
        while (alpha > 0f && beam != null)
        {
            alpha = Mathf.Max(0f, alpha - 5f * Time.deltaTime);
            beam.startColor = beam.endColor = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }
        if (lineRenderer == beam)
        {
            lineRenderer = null;
            if (shoot != null) shoot.gameObject.SetActive(false);
        }
        if (beamObject != null) Destroy(beamObject);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || IsAwaitingVisibleEntrance)
            return;

        int column = Column;
        var targets = Lawnf.Get1x1Plants(column, theZombieRow);
        targets.RemoveAll(p => !IsTarget(p));
        SetAttackEmission(targets.Count != 0);
        if (targets.Count == 0)
            return;

        if (Lawnf.TravelDebuff(23))
            targets = Lawnf.Get3x3Plants(column, theZombieRow);
        foreach (Plant target in targets)
            if (target != null && target.thePlantHealth > 0) AffectPlant(target, ContactDamage);

        Vector2 current = Position;
        Vector2 center = new Vector2(Lawnf.GetBoxXFromColumn(column), current.y);
        Vector2 next = Vector2.MoveTowards(current, center, theSpeed * 0.6f * Time.fixedDeltaTime);
        AdjustPosition(new Vector3(next.x, next.y, shadow != null ? shadow.transform.position.z : transform.position.z));
    }

    private void AffectPlant(Plant target, int amount)
    {
        if (isMindControlled)
            target.Recover(amount);
        else
            target.TakeDamage(amount, (int)DamageType.Normal);
        target.FlashOnce();
    }

    private void SetAttackEmission(bool active)
    {
        if (attrackParticle == null) return;
        var emission = attrackParticle.emission;
        emission.enabled = active;
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }

    public override void DestoryZombie()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.Spawn(ParticleType.MachineExplode, (Vector3)Position + Vector3.up * 0.5f, 11);
        Destroy(gameObject);
    }
}
