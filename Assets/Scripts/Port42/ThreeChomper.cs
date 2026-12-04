using UnityEngine;

public class ThreeChomper : Chomper
{
    public readonly float[] digestion = new float[3];
    private readonly Zombie[] targets = new Zombie[3];
    private readonly bool[] largeMeals = new bool[3];
    private Zombie combinedTarget;

    private static readonly string[] headLayers = { "head0", "head1", "head2" };
    private static readonly string[] biteParameters = { "bite0", "bite1", "bite2" };
    private static readonly string[] chewParameters = { "chew0", "chew1", "chew2" };
    private static readonly string[] swallowParameters = { "swallow0", "swallow1", "swallow2" };
    private static readonly string[] mealParameters = { "largeMeal0", "largeMeal1", "largeMeal2" };

    private float BiteRange => Mathf.Max(5.1f, ChompRange);

    protected override float UpgradedDigestionTime(int level) => 30f;

    public float Digestion(int head) => digestion[head];

    public bool HasLargeMeal(int head) => largeMeals[head];

    private bool Ready(int head)
    {
        if (anim == null) return false;
        int layer = anim.GetLayerIndex(headLayers[head]);
        if (layer < 0) return false;
        if (digestion[head] > 0f || targets[head] != null) return false;
        if (anim.IsInTransition(layer)) return false;
        return anim.GetCurrentAnimatorStateInfo(layer).IsName("idle");
    }

    private bool Small(Zombie zombie)
    {
        if (zombie == null) return false;
        return !TypeMgr.IsGargantuar(zombie.theZombieType)
            && zombie.theStatus != (int)ZombieStatus.Pol_run
            && zombie.theStatus != (int)ZombieStatus.Pol_jump;
    }

    private bool InFront(Zombie zombie, float range)
    {
        if (zombie == null) return false;
        float zx = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
        float px = shadow != null ? shadow.transform.position.x : transform.position.x;
        return zx >= px - 0.35f && zx <= px + range;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive() && anim != null && anim.speed > 0f)
            ChomperSearchZombie();
    }

    private bool CanReachRow(int head, int row)
    {
        return row == thePlantRow || row == thePlantRow - 1 + head;
    }

    public override void ChomperSearchZombie(Collider2D collision = null)
    {
        if (!this.IsPlantActive() || isCrashed || board == null || board.zombieArray == null || combinedTarget != null)
            return;

        if (Ready(0) && Ready(1) && Ready(2))
        {
            Zombie bestLarge = null;
            float bestX = float.PositiveInfinity;
            foreach (GameObject item in board.zombieArray)
            {
                if (item == null || !item.TryGetComponent<Zombie>(out var z) || !CanBiteTarget(z)) continue;
                if (Small(z) || TypeMgr.IsBossZombie(z.theZombieType)) continue;
                if (Mathf.Abs(z.theZombieRow - thePlantRow) > 1) continue;
                if (!InFront(z, BiteRange)) continue;

                float zx = z.shadow != null ? z.shadow.transform.position.x : z.transform.position.x;
                if (bestLarge == null || zx < bestX)
                {
                    bestLarge = z;
                    bestX = zx;
                }
            }

            if (bestLarge != null)
            {
                combinedTarget = bestLarge;
                if (anim != null)
                {
                    for (int h = 0; h < 3; h++)
                        anim.SetTrigger(biteParameters[h]);
                }
                return;
            }
        }

        for (int head = 0; head < 3; head++)
        {
            if (!Ready(head)) continue;

            Zombie bestSmall = null;
            float bestX = float.PositiveInfinity;
            foreach (GameObject item in board.zombieArray)
            {
                if (item == null || !item.TryGetComponent<Zombie>(out var z) || !CanBiteTarget(z)) continue;
                if (!Small(z) || !CanReachRow(head, z.theZombieRow)) continue;
                if (!InFront(z, BiteRange)) continue;

                float zx = z.shadow != null ? z.shadow.transform.position.x : z.transform.position.x;
                if (bestSmall == null || zx < bestX)
                {
                    bestSmall = z;
                    bestX = zx;
                }
            }

            if (bestSmall != null)
            {
                targets[head] = bestSmall;
                if (anim != null)
                    anim.SetTrigger(biteParameters[head]);
            }
        }
    }

    public void BiteHeadEvent(int head)
    {
        if (isCrashed || board == null) return;

        if (combinedTarget != null)
        {
            Zombie target = combinedTarget;
            combinedTarget = null;
            if (CanBiteTarget(target) && !TypeMgr.IsBossZombie(target.theZombieType) && InFront(target, BiteRange + 0.5f))
            {
                target.Die(2);
                for (int h = 0; h < 3; h++)
                    BeginDigestion(h, true);
                GameAPP.PlaySound(49, 0.5f, 1f);
            }
            return;
        }

        if (head < 0 || head >= targets.Length) return;
        Zombie headTarget = targets[head];
        targets[head] = null;
        if (headTarget != null && CanBiteTarget(headTarget) && Small(headTarget)
            && CanReachRow(head, headTarget.theZombieRow) && InFront(headTarget, BiteRange + 0.5f))
        {
            headTarget.Die(2);
            BeginDigestion(head, false);
            GameAPP.PlaySound(49, 0.5f, 1f);
        }
    }

    private void BeginDigestion(int head, bool large)
    {
        digestion[head] = swallowMaxCountDown;
        largeMeals[head] = large;
        if (anim != null)
        {
            anim.SetBool(chewParameters[head], true);
            anim.SetBool(mealParameters[head], large);
        }
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (!this.IsPlantActive() || isCrashed) return;

        float workRate = hoverGardenPlant != null ? hoverGardenPlant.WorkRate : 1f;
        float delta = dt * thePlantSpeed * workRate;
        for (int h = 0; h < 3; h++)
        {
            if (digestion[h] > 0f)
            {
                digestion[h] = Mathf.Max(0f, digestion[h] - delta);
                if (digestion[h] <= 0f)
                    FinishDigest(h);
            }
        }
    }

    private void FinishDigest(int head)
    {
        largeMeals[head] = false;
        if (anim != null)
        {
            anim.SetBool(chewParameters[head], false);
            anim.SetBool(mealParameters[head], false);
            anim.ResetTrigger(biteParameters[head]);
            anim.SetTrigger(swallowParameters[head]);
        }
    }

    public override void BiteEvent()
    {
    }

    public override void AttributeEvent()
    {
    }

    public void SwallowAllHeads()
    {
        for (int h = 0; h < 3; h++)
        {
            digestion[h] = 0f;
            FinishDigest(h);
        }
    }
}
