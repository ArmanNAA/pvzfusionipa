using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class UltimateSwordZombie : Zombie
{
    public GameObject hammerPrefab;
    public GameObject glovePrefab;
    public GameObject shovelPrefab;
    public Transform center1;

    private bool wudi;
    private readonly List<PlantType> shovelPlants = new List<PlantType>();
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        if (theHealth <= 0f)
        {
            if (theStatus == 45)
            {
                theHealth = 1f;
                wudi = true;
                anim?.SetTrigger("to2");
                Explode();
                attributeCountDown = 15f;
                foreach (var s in changeSprites)
                    if (s != null) Lawnf.ChangeSprite(5f, 10f, s.gameObject);
            }
            else if (theStatus == 46)
            {
                theHealth = 1f;
                wudi = true;
                anim?.SetTrigger("to3");
                Explode();
                attributeCountDown = 15f;
                foreach (var s in changeSprites)
                    if (s != null) Lawnf.ChangeSprite(1f, 10f, s.gameObject);
            }
            else if (theStatus == 47)
            {
                theHealth = 1f;
                wudi = true;
                anim?.SetTrigger("to4");
                Explode();
                attributeCountDown = 15f;
            }
            else
            {
                wudi = false;
            }
        }
        base.Update();
    }

    public override void AddPoisonLevel() { }

    public virtual void AnimHammer()
    {
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake(0.12f);
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p != null && Mathf.Abs(p.thePlantRow - theZombieRow) <= 1 && Vector2.Distance(p.transform.position, transform.position) <= 2.2f)
            {
                if (p.TryGetPumpkin(out var pumpkin)) pumpkin.FlashOnce();
                p.FlashOnce();
                p.TakeDamage(400);
            }
        }
    }

    public virtual void AttributeEvent()
    {
        switch (theStatus)
        {
            case 45:
                UseHammer();
                attributeCountDown = 3f;
                break;
            case 46:
                UseGlove();
                attributeCountDown = 4f;
                break;
            case 47:
                UseShovel();
                attributeCountDown = 5f;
                break;
            case 48:
                UseShovel();
                UseHammer();
                UseGlove();
                attributeCountDown = 5f;
                break;
            default:
                return;
        }
        anim?.SetTrigger("skill");
    }

    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true) { }

    public virtual void Explode()
    {
        StartCoroutine(Exploding());
    }

    public virtual IEnumerator Exploding()
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 center = center1 != null ? (Vector2)center1.position : Position;
            Vector2 pos = center + new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0f, 0.2f));
            Lawnf.ZombieExplode(pos, 2.5f, 1800, true, false);
            yield return new WaitForSeconds(0.2f);
        }
    }

    public override void Garliced(bool playSound = false, bool certainRow = false) { }

    public virtual void GetDamage()
    {
        if (theHealth <= 0) return;
        if (theHealth < theMaxHealth * 0.4f && anim != null) anim.SetTrigger("to2");
    }

    public override void ChangeRow(int targetRow) { }

    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public override void RealKnockBack(float x) { }

    public override void SetMindControl(bool mustControl = false) { }

    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void SetFreeze(float time) { }

    public override void SetPoison(float time = 10f) { }

    private DelayAction GetDelayAction()
    {
        if (board == null) return null;
        return board.GetComponent<DelayAction>() ?? board.gameObject.AddComponent<DelayAction>();
    }

    public virtual void UseGlove()
    {
        if (board == null) return;
        var delay = GetDelayAction();
        for (int row = 0; row < board.roadNum; row++)
        {
            Zombie best = null;
            float maxX = float.MinValue;
            foreach (var z in Lawnf.GetZombiesByRow(row))
            {
                if (z != null && !z.isMindControlled && z.theStatus != 1 &&
                    !TypeMgr.IsBossZombie(z.theZombieType) && !TypeMgr.IsAirborneZombie(z) &&
                    z.transform.position.x > maxX)
                {
                    maxX = z.transform.position.x;
                    best = z;
                }
            }
            if (best == null) continue;
            float targetX = Mathf.Max(-6f, best.transform.position.x - 2.5f);
            Mouse.Instance?.MoveZombie(best, targetX, row, true);
            if (glovePrefab != null)
            {
                var glove = Instantiate(glovePrefab, best.transform.position, Quaternion.identity, board.transform);
                if (delay != null) delay.SetAction(() => { if (glove != null) Destroy(glove); }, 0.5f);
                else Destroy(glove, 0.5f);
            }
            GameAPP.PlaySound(23, 0.5f, 1f);
        }
    }

    public virtual void UseHammer()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var delay = GetDelayAction();
        for (int row = 0; row < board.roadNum; row++)
        {
            Plant best = null;
            int maxCol = int.MinValue;
            foreach (var p in Lawnf.GetPlantsByRow(board, row))
            {
                if (p != null && p.thePlantHealth > 0 && p.thePlantColumn > maxCol)
                {
                    maxCol = p.thePlantColumn;
                    best = p;
                }
            }
            if (best == null) continue;
            GameObject hammer = hammerPrefab != null
                ? Instantiate(hammerPrefab, best.transform.position, Quaternion.identity, board.transform)
                : null;
            int damage = Mathf.Max(600, theAttackDamage);
            Plant captured = best;
            System.Action hit = () =>
            {
                if (hammer != null) Destroy(hammer);
                if (captured != null)
                {
                    if (captured.TryGetPumpkin(out var pumpkin))
                    {
                        pumpkin.TakeDamage(damage);
                        pumpkin.FlashOnce();
                    }
                    else
                    {
                        captured.TakeDamage(damage);
                        captured.FlashOnce();
                    }
                    GameAPP.PlaySound(64, 0.5f, 1f);
                }
            };
            if (delay != null) delay.SetAction(hit, 0.2f);
            else hit();
        }
    }

    public virtual void UseShovel()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Plant best = null;
        float bestCost = -1f;
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p == null || p.thePlantHealth <= 0) continue;
            float cost = PlantDataManager.GetPlantData(p.thePlantType).cardPrice;
            if (cost > bestCost)
            {
                bestCost = cost;
                best = p;
            }
        }
        if (best == null) return;
        GameObject shovel = shovelPrefab != null
            ? Instantiate(shovelPrefab, best.transform.position, Quaternion.identity, board.transform)
            : null;
        var delay = GetDelayAction();
        Plant captured = best;
        System.Action hit = () =>
        {
            if (shovel != null) Destroy(shovel);
            if (captured != null)
            {
                shovelPlants.Add((PlantType)captured.thePlantType);
                captured.Die(7);
                GameAPP.PlaySound(23, 0.5f, 1f);
            }
        };
        if (delay != null) delay.SetAction(hit, 0.2f);
        else hit();
    }

    protected override void Start()
    {
        base.Start();
        if (anim != null) anim.Play("enter");
        theStatus = 45;
        if (board != null && Mouse.Instance != null)
        {
            float x = Mouse.Instance.GetBoxXFromColumn(Mathf.Max(0, board.columnNum - 3));
            float y = Mouse.Instance.GetLandY(x, theZombieRow);
            AdjustPosition(new Vector3(x, y, 0f));
        }
        if (Hammer.Instance != null) Hammer.Instance.gameObject.SetActive(false);
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        Explode();
        foreach (var pt in shovelPlants)
            Lawnf.SetDroppedCard(Position, (MixData.PlantType)pt, 0);
        if (Hammer.Instance != null) Hammer.Instance.gameObject.SetActive(true);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null || wudi) return;
        base.BodyTakeDamage(theDamage);
        if (changeSprites != null && changeSprites.Count > 0)
        {
            foreach (var part in changeSprites)
                if (part != null) Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), part.gameObject);
        }
        else
        {
            Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
        }
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var z) &&
            z.isMindControlled && z.theZombieRow == theZombieRow && z.theStatus != 10)
        {
            z.Die();
        }
    }
}
