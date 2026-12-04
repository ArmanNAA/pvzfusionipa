using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public partial class Plant : MonoBehaviour
{
    public float theFreezeCountDown;
    internal int firstFusionParent = -1;
    internal int secondFusionParent = -1;
    public bool isCaltrop => TypeMgr.IsCaltrop(thePlantType);
    public Team Team => Team.Player;
    public int theStatus => thePlantHealth <= 0 ? 1 : 0;
    public bool IsCrashedState => isCrashed;
    internal bool IsRetiring => retirementStarted;
    public bool HasBuff(EffectType buff) => this.GetEffects().ContainsKey(buff);
    public bool TryGetPumpkin(out Plant pumpkin)
    {
        pumpkin = GetProtectingPumpkin();
        return pumpkin != null;
    }
    public bool CanHitUniqueZombie(Zombie zombie) => SearchUniqueZombie(zombie);
    public virtual void TakeDamage(int damage, int damageType) => TakeDamage(damage);
    protected Zombie currentCrashAttacker;
    public void Crashed(Zombie attacker)
    {
        Zombie previous = currentCrashAttacker;
        currentCrashAttacker = attacker;
        try { Crashed(); }
        finally { currentCrashAttacker = previous; }
    }

    internal Plant GetProtectingPumpkin()
    {
        var gridSystem = board?.gridSystem;
        if (gridSystem == null) return null;

        var onTile = gridSystem.GetGrid(thePlantColumn, thePlantRow)?.GetPlantsOnLayer(PlaceRule.Layer.Pumpkin);
        if (onTile != null)
            foreach (var pumpkin in onTile)
                if (pumpkin != null && pumpkin.thePlantHealth > 0)
                    return pumpkin;

        if (thePlantColumn <= 1) return null;
        var leftTile = gridSystem.GetGrid(thePlantColumn - 1, thePlantRow)?.GetPlantsOnLayer(PlaceRule.Layer.Pumpkin);
        if (leftTile != null)
            foreach (var pumpkin in leftTile)
                if (pumpkin != null && pumpkin.thePlantHealth > 0 && pumpkin.thePlantType == (int)MixData.PlantType.BigPumpkin)
                    return pumpkin;

        return null;
    }

    private readonly Dictionary<PlantSpeedAdder, float> _speedAdders = new Dictionary<PlantSpeedAdder, float>();
    private readonly Dictionary<PlantDamageAdder, TemporaryDamage> temporaryDamage = new();

    private sealed class TemporaryDamage
    {
        internal readonly float Amount;
        internal TemporaryDamage(float amount) { Amount = amount; }
    }

    public void AddSpeed(float value)
    {
        float drawing = this.GetExtraState().maLiangSpeedMultiplier;
        thePlantSpeed = Mathf.Clamp(thePlantSpeed / drawing + value, .1f, 8f) * drawing;
        if (anim != null) anim.speed = thePlantSpeed;
    }

    public void AddSpeed(PlantSpeedAdder index, float value, float? max = null)
    {
        float next = (_speedAdders.TryGetValue(index, out float prev) ? prev : 0f) + value;
        if (max.HasValue && next > max.Value) next = max.Value;
        _speedAdders[index] = next;
        float mult = 1f;
        foreach (var kv in _speedAdders) mult += kv.Value;
        thePlantSpeed = Mathf.Clamp(mult, .1f, 8f) * this.GetExtraState().maLiangSpeedMultiplier;
        if (anim != null) anim.speed = thePlantSpeed;
    }

    public void AdjustDamage()
    {
        var state = this.GetExtraState();
        state.useAdjustDamageFormula = true;
        state.resolvedAttackDamage = null;
    }

    public void AdjustPosition(Vector3 targetPosition)
    {
        transform.position = targetPosition;
        if (shadow != null) shadow.transform.position = new Vector3(targetPosition.x, targetPosition.y, shadow.transform.position.z);
    }

    public void AdjustPositionY(float y) => AdjustPosition(new Vector3(transform.position.x, transform.position.y + y, transform.position.z));
    public void AdjustY(float y) => AdjustPositionY(y);

    protected bool CheckJackbox()
    {
        if (TypeConfiguration.HasPlantCategory(thePlantType, PlantCategory.UncrashablePlants)) return true;
        if (board?.gridSystem != null)
        {
            var g = board.gridSystem.GetGrid(thePlantColumn, thePlantRow);
            if (g != null)
            {
                foreach (var p in g.plants)
                {
                    if (p != null && TypeConfiguration.HasPlantCategory(p.thePlantType, PlantCategory.MagnetPlants))
                    {
                        if (MagnetSystem.GetPlants(p).Count > 1) return true;
                    }
                }
            }
        }
        return false;
    }

    public virtual void Connected(Plant plant)
    {
        if (plant == null) return;
        if (Lawnf.TravelAdvanced(AdvBuff.磁力护盾))
            ModifyDamage(PlantDamageAdder.Connect, 0.25f, false);
    }

    protected void CreateCannonTarget(Mouse mouse)
    {
        if (mouse != null && board != null) mouse.BeginPlantTarget(this);
    }

    public virtual void SetTargetByMouse(Mouse mouse) { }

    protected virtual void DecreaseHealth(int value)
    {
        thePlantHealth = Mathf.Max(0, thePlantHealth - Mathf.Max(0, value));
        UpdateText();
        if (thePlantHealth <= 0) Die(0);
    }

    private bool FindPineFunrce()
    {
        foreach (var plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant.board != board) continue;
            if (plant is AdvancedFurnuce || (plant.thePlantType == (int)MixData.PlantType.PineFurnace
                && plant.thePlantColumn == thePlantColumn && plant.thePlantRow == thePlantRow))
                return true;
        }
        return false;
    }

    protected virtual int GetDamage(int damage) => ComputeBaseIncomingDamage(damage);

    public virtual void GetShield(float value) => EvoCompatExtensions.GetShield(this, value);

    public virtual void InfluenceByIceShroom() { }
    public virtual void InfluenceByJalapeno() { }

    public void InitText()
    {
        RefreshWheatTint();
        UpdateText();
        if (board != null && board.showPlantHealth > 0)
        {
            var tmp = GetComponentInChildren<TextMeshPro>(true);
            if (tmp != null) tmp.text = $"{thePlantHealth}/{thePlantMaxHealth}";
        }
        OnAfterInitText();
    }

    protected virtual bool Instead(int theDamage)
    {
        var status = Lawnf.GetCrackStatus(thePlantHealth - theDamage, Mathf.Max(1, thePlantMaxHealth));
        if (status == CrackStatus.Bad && Lawnf.TravelAdvanced(AdvBuff.强心针))
        {
            return InsteadRecover();
        }
        return false;
    }

    private bool InsteadRecover()
    {
        if (thePlantHealth >= thePlantMaxHealth) return false;
        Recover(Mathf.Max(5, thePlantMaxHealth / 20));
        return true;
    }

    public void ModifyDamage(PlantDamageAdder index, float value, bool add = false, float? max = null)
        => EvoCompatExtensions.ModifyDamage(this, index, value, add, max);

    public virtual void ModifyHealth(PlantHealthAdder index, float value, bool add = false)
    {
        var pd = PlantDataManager.GetPlantData((MixData.PlantType)thePlantType);
        if (pd.plantHealth > 0f) this.GetExtraState().baseMaxHealth = Mathf.RoundToInt(pd.plantHealth);
        EvoCompatExtensions.ModifyHealth(this, index, value, add);
        UpdateText();
    }

    public async UniTask ModifyScaleAsync(float target, float timer)
    {
        Vector3 startScale = transform.localScale;
        Vector3 endScale = Vector3.one * Mathf.Max(0.1f, target);
        float dur = Mathf.Max(0.01f, timer);
        float elapsed = 0f;
        while (elapsed < dur && this != null)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, endScale, Mathf.Clamp01(elapsed / dur));
            await UniTask.Yield();
        }
        if (this != null) transform.localScale = endScale;
    }

    public void ModifySpeed(PlantSpeedAdder index, float value)
    {
        _speedAdders[index] = value;
        float mult = 1f;
        foreach (var kv in _speedAdders) mult += kv.Value;
        thePlantSpeed = Mathf.Clamp(mult, .1f, 8f) * this.GetExtraState().maLiangSpeedMultiplier;
        if (anim != null) anim.speed = thePlantSpeed;
    }

    public void ModifyTempDamage(PlantDamageAdder index, float value, float during, bool stack = true)
    {
        if (stack && temporaryDamage.TryGetValue(index, out var previous)) value += previous.Amount;
        var effect = new TemporaryDamage(value);
        temporaryDamage[index] = effect;
        ModifyDamage(index, value, false);
        ExpireTemporaryDamage(index, effect, during).Forget();
    }

    private async UniTask ExpireTemporaryDamage(PlantDamageAdder index, TemporaryDamage effect, float during)
    {
        if (await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(.1f, during)),
            cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow()) return;
        if (temporaryDamage.TryGetValue(index, out var active) && ReferenceEquals(active, effect))
        {
            temporaryDamage.Remove(index);
            ModifyDamage(index, 0f, false);
        }
    }

    public void MoveBox(int theColumn, int theRow)
    {
        int originalColumn = thePlantColumn, originalRow = thePlantRow;
        thePlantColumn = Mathf.Clamp(theColumn, 0, 9);
        thePlantRow = Mathf.Clamp(theRow, 0, 5);
        if (Mouse.Instance != null)
        {
            float x = Mouse.Instance.GetBoxXFromColumn(thePlantColumn);
            float y = Mouse.Instance.GetLandY(x, thePlantRow);
            MovePosition(new Vector2(x, y));
        }
        if (originalColumn != thePlantColumn || originalRow != thePlantRow)
            OnMove(originalColumn, originalRow, thePlantColumn, thePlantRow);
    }

    private void MovePosition(Vector2 position)
    {
        Vector3 target = new Vector3(position.x, position.y, transform.position.z);
        Vector3 step = Vector3.MoveTowards(transform.position, target, Time.deltaTime * 12f * Mathf.Max(0.1f, Time.timeScale));
        AdjustPosition(step);
    }

    private void PositionUpdate() => AdjustPosition(transform.position);

    protected virtual Zombie SearchBoss()
    {
        if (board?.zombieArray == null) return null;
        foreach (var go in board.zombieArray)
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && TypeMgr.IsBossZombie(z.theZombieType))
                return z;
        return null;
    }

    protected bool SearchGoldMagnet()
    {
        if (board?.plantArray == null) return false;
        foreach (var go in board.plantArray)
            if (go != null && go.TryGetComponent<Plant>(out var p) && p.thePlantHealth > 0 && p.thePlantType == 1041)
                return true;
        return false;
    }

    private void SetAttributeCountdownValue(float value) => attributeCountdown = Mathf.Max(0f, value);

    // PC v4.2 uses this color in its Wheat material.
    private static readonly Color WheatTint = new Color32(249, 209, 150, 255);
    private List<(SpriteRenderer renderer, Color original)> wheatSpriteColors;

    public void SetWheat()
    {
        isFromWheat = true;
        RefreshWheatTint();
    }

    private void LateUpdate() => RefreshWheatTint();

    private void RefreshWheatTint()
    {
        bool tint = isFromWheat && GameAPP.config?.wheatColor == true;
        if (wheatSpriteColors == null)
        {
            if (!tint) return;
            wheatSpriteColors = new List<(SpriteRenderer, Color)>();
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (shadow == null || !renderer.transform.IsChildOf(shadow.transform))
                    wheatSpriteColors.Add((renderer, renderer.color));
            }
        }

        for (int i = 0; i < wheatSpriteColors.Count; i++)
        {
            var (renderer, original) = wheatSpriteColors[i];
            if (renderer == null) continue;
            Color current = renderer.color;
            original.a = current.a;
            if (current == original * WheatTint)
            {
                if (!tint) renderer.color = original;
            }
            else if (tint)
            {
                wheatSpriteColors[i] = (renderer, current);
                renderer.color = current * WheatTint;
            }
        }

        if (!tint) wheatSpriteColors = null;
    }

    protected virtual bool Shootable() => GameAPP.theGameStatus == 0 && thePlantHealth > 0;
    public virtual bool SuperSkill()
    {
        if (flashCountDown > 0f || board == null || shadow == null) return false;
        CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * .75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66);
        if (anim != null)
        {
            foreach (var parameter in anim.parameters)
                if (parameter.name == "super" && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    anim.SetTrigger(parameter.nameHash);
                    break;
                }
        }
        return true;
    }

    public void TryBeActive(bool force = false)
    {
        if (!force && GameAPP.theGameStatus != 0) return;
        if (FindPineFunrce()) return;
        if (board != null && GameAPP.particlePrefab[11] != null)
        {
            UnityEngine.Object.Instantiate(GameAPP.particlePrefab[11], transform.position, Quaternion.identity, board.transform);
        }
        if (anim != null) anim.speed = Mathf.Max(0.1f, thePlantSpeed);
        FlashOnce();
        UpdateText();
    }

    public bool TryProtectByCaltropPumpkin(Zombie attacker)
    {
        if (board == null || this is not (Caltrop or CaltropPot or CornCaltrop or CaltropNut)) return false;

        foreach (var protector in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (protector == null || protector.board != board || protector.retirementStarted
                || protector.thePlantHealth <= 0 || protector.thePlantType != (int)MixData.PlantType.CaltropPumpkin)
                continue;

            protector.Crashed(attacker);
            return true;
        }
        return false;
    }

    internal void TakeSharedTallNutDamage(int damage)
    {
        bool wasRedirected = receivingRedirectedDamage;
        receivingRedirectedDamage = true;
        try
        {
            TakeDamage(damage, (int)DamageType.UltimateTallNutAll);
        }
        finally
        {
            receivingRedirectedDamage = wasRedirected;
        }
        FlashOnce();
    }

    protected virtual void UpdateAttackCountDown()
    {
        if (thePlantAttackCountDown <= 0f) return;
        UpdateAttackCountDown(Time.deltaTime);
        thePlantAttackCountDown = Mathf.Max(0f, thePlantAttackCountDown);
    }

    private void UpdateStarIcon()
    {
        int lvl = this.GetLevel();
        var icon = transform.Find("StarIcon");
        if (icon != null) icon.gameObject.SetActive(lvl > 0);
        UpdateText();
    }

    public bool Upgrade(int targetLevel, bool free = false, bool abyss = false)
    {
        bool ok = EvoCompatExtensions.Upgrade(this, targetLevel, free, abyss);
        if (ok)
        {
            float scale = 1f + 0.08f * Mathf.Clamp(this.GetLevel(), 0, 3);
            transform.localScale = new Vector3(scale, scale, 1f);
            UpdateStarIcon();
            if (!free && InGameText.Instance != null) InGameText.Instance.EnableText($"Lv.{this.GetLevel()}", 1.5f);
        }
        return ok;
    }

    public virtual bool UseItem(BucketType type, Bucket bucket)
    {
        if (board == null) return false;
        if (!board.boardTag.isShooting)
        {
            if (Bucket.Recipes.TryGetValue((thePlantType, type), out int result))
            {
                var pos = shadow != null ? shadow.transform.position : transform.position;
                Die((int)DieReason.ByMix);
                if (board.createPlant.SetPlant(thePlantColumn, thePlantRow, result, isFreeSet: true) == null)
                    Lawnf.SetDroppedCard(pos + Vector3.up * .5f, (MixData.PlantType)result);
            }
            else
            {
                if (thePlantType is not (935 or 940 or 942 or 943 or 945 or 957 or 961 or 976 or 985 or 986 or 991 or
                    1020 or 1028 or 1029 or (>= 1094 and <= 1099) or 1129 or 1152 or 1159 or 1160 or 1169 or
                    1208 or 1210 or 1211 or 1215 or 1253 or 1306 or 1315 or 1316 or 1490 or 1491)) return false;
                bool half = type == BucketType.Bucket && thePlantType is 1029 or 1097 or 935;
                Recover(half ? thePlantMaxHealth / 2 : type == BucketType.Helmet && thePlantType == 1028 ? thePlantMaxHealth : 500);
            }
        }
        if (bucket != null) Destroy(bucket.gameObject);
        return true;
    }
}
