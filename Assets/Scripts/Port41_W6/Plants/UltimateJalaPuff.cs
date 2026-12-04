using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UltimateJalaPuff : UltimateJalapeno
{
    public GameObject shieldPrefab;
    private SortingGroup shield;
    private int shieldRow;
    private Plant protectedPlant;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(0);
        attributeCountdown = 0.5f;
    }

    protected override void Start()
    {
        if (shieldPrefab != null && board != null)
        {
            shield = Instantiate(shieldPrefab, board.transform).GetComponent<SortingGroup>();
            UdpateSheildPosition();
        }
        base.Start();
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 0.5f;
        if (shield == null) return;
        int damage = attackDamage / 6;
        var enemies = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(shield.transform.position, shield.transform.localScale.x, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.theZombieRow != shieldRow
                || zombie.isMindControlled || !Lawnf.InPcLandStatus(zombie.theStatus) || !enemies.Add(zombie)) continue;
            zombie.TakeSourcedDamage(DamageType.MaxDamage, damage, (MixData.PlantType)thePlantType);
            if (protectedPlant != null) protectedPlant.Recover(damage / 10);
        }
        if (enemies.Count > 0) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    protected override void OnFixedUpdate() => UdpateSheildPosition();

    public override async void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
        if (await UniTask.Yield(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow())
            return;
        UdpateSheildPosition();
    }

    public void UdpateSheildPosition()
    {
        if (shield == null) return;
        Plant owner = protectedPlant != null ? protectedPlant : this;
        shieldRow = owner.thePlantRow;
        shield.sortingLayerName = "particle" + board.VisualRow(shieldRow);
        shield.transform.position = owner.shadow.transform.position + Vector3.up * (owner == this ? 0.2f : 0.4f);
        shield.transform.localScale = Vector3.one * (owner == this ? 0.7f : 1f);
    }

    public override bool OnClicked(Mouse mouse)
    {
        if (mouse == null) return false;
        CreateCannonTarget(mouse);
        return true;
    }

    public override void SetTargetByMouse(Mouse mouse)
    {
        foreach (Plant plant in Lawnf.Get1x1Plants(mouse.theMouseColumn, mouse.theMouseRow))
        {
            if (plant.isLily || plant.isFly || plant.isPot || plant.isPumpkin || plant.thePlantType == thePlantType
                || plant.jalaPuffProtector != null) continue;
            DontSet();
            protectedPlant = plant;
            plant.jalaPuffProtector = this;
            UdpateSheildPosition();
            break;
        }
    }

    public void DontSet()
    {
        if (protectedPlant != null) protectedPlant.jalaPuffProtector = null;
        protectedPlant = null;
        UdpateSheildPosition();
    }

    public override void RecoverAll(Plant dyingPlant)
    {
        if (dyingPlant == null) return;
        Rescue(dyingPlant, dyingPlant.thePlantMaxHealth);
        this.AddAttributeCount(-1);
        InitText();
        BurnRow(dyingPlant);
    }

    public override void OnDeath() => BurnRow(this);

    private void BurnRow(Plant plant)
    {
        if (board == null) return;
        board.boardAction.CreateFireLine(plant.thePlantRow, attackDamage, fix: true, fromType: thePlantType);
        board.boardAction.CreateFreeze(plant.shadow.transform.position, 4f);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        base.DieEventMustExecute(reason);
        DontSet();
        if (shield != null) Destroy(shield.gameObject);
    }
}
