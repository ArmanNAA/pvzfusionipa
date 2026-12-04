using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ThreeMagnetshroom : Magnetshroom
{
    internal static int NetworkWeight(Board board, IReadOnlyList<Plant> plants)
    {
        int count = 0;
        bool magneticTechnology = Lawnf.TravelAdvanced(AdvBuff.磁能科技);
        foreach (Plant plant in plants)
        {
            if (plant == null || plant.board != board || plant.thePlantHealth <= 0) continue;
            count += plant.thePlantType == (int)MixData.PlantType.ThreeMagnetshroom ? 3 : 1;
            if (magneticTechnology && plant.thePlantType is 911 or 922 or 935 or 976)
                count++;
        }
        return count;
    }

    private sealed class Hand
    {
        public readonly Transform grip;
        public readonly int coolingParameter;
        public readonly int attractTrigger;
        public readonly int throwTrigger;
        public Bucket item;
        public Zombie target;
        public Vector3 pullStart;
        public int? armorHealth;
        public float heldFor;
        public float cooldown;
        public bool throwing;

        public bool CanAttract => item == null && cooldown <= 0f && !throwing;

        public Hand(Transform grip, string side)
        {
            this.grip = grip;
            coolingParameter = Animator.StringToHash(side + "Cooling");
            attractTrigger = Animator.StringToHash(side + "Attract");
            throwTrigger = Animator.StringToHash(side + "Throw");
        }
    }

    private const float handCooldown = 10f;
    private const float pullDuration = 0.3f;
    private const float holdDuration = 1f;
    public const float throwReleaseTime = 0.24f;

    private Hand leftHand;
    private Hand rightHand;
    private Hand attractingHand;

    protected override bool UsesRegularAttraction => false;

    protected override void Awake()
    {
        base.Awake();
        leftHand = new Hand(transform.Find("Pos/LeftHand/Grip"), "Left");
        rightHand = new Hand(transform.Find("Pos/RightHand/Grip"), "Right");
    }

    private bool TryGetFreeSlot(out Hand hand)
    {
        hand = null;
        if (targetItem == null && attributeCountdown <= 0f)
            return true;

        if (leftHand != null && leftHand.CanAttract)
            hand = leftHand;
        else if (rightHand != null && rightHand.CanAttract)
            hand = rightHand;
        return hand != null;
    }

    private void ThreeMagnetUpdate()
    {
        if (!this.IsPlantActive() || isCrashed || board == null || board.isScaredyDream)
            return;

        if (!TryGetFreeSlot(out _))
            return;

        Vector2 origin = (Vector2)(shadow != null ? shadow.transform.position : transform.position) + Vector2.up * 0.5f;
        Collider2D[] cols = Physics2D.OverlapCircleAll(origin, attrackRange);
        for (int i = 0; i < cols.Length; i++)
        {
            Collider2D col = cols[i];
            if (col == null) continue;
            if (!TryGetFreeSlot(out Hand slot)) return;

            if (col.TryGetComponent<Zombie>(out var zombie))
            {
                if (zombie.theStatus == (int)ZombieStatus.Dying || zombie.isMindControlled || zombie.beforeDying)
                    continue;
                if (Mathf.Abs(zombie.theZombieRow - thePlantRow) > rangeRow)
                    continue;

                attractingHand = slot;
                try
                {
                    if (TryAttractZombieForSlot(zombie, slot))
                        continue;
                }
                finally
                {
                    attractingHand = null;
                }
            }
            else if (col.TryGetComponent<Bucket>(out var bucket) && !bucket.disappear && bucket.enabled && bucket.magnetShroom == null)
            {
                if (slot != null)
                {
                    HoldIron(slot, bucket.gameObject, null);
                }
                else
                {
                    targetItem = bucket.gameObject;
                    if (anim != null) anim.SetTrigger("attrack");
                    base.AttrackItem(bucket.gameObject, thePlantRow);
                }
            }
        }
    }

    private bool TryAttractZombieForSlot(Zombie zombie, Hand slot)
    {
        if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1) return false;
        if (Mathf.Abs(zombie.theZombieRow - thePlantRow) > rangeRow) return false;

        if (zombie.theSecondArmor != null && zombie.theSecondArmorType == 2 && zombie.theSecondArmorHealth > 0)
        {
            int armorHp = zombie.theSecondArmorHealth;
            Vector3 pos = zombie.theSecondArmor.transform.position;
            BucketType bType = zombie is LadderZombie ? BucketType.Ladder : BucketType.Door;
            if (zombie is LadderZombie lz) lz.LoseLadder();
            else if (zombie is IronGargantuar ig) ig.LoseIronHead();

            if (slot != null)
            {
                GameObject spawned = SpawnBucketVisual(bType, pos);
                zombie.TakeDamage(0, armorHp);
                if (spawned != null) HoldIron(slot, spawned, armorHp);
                return spawned != null;
            }
            targetItem = zombie.theSecondArmor;
            zombie.TakeDamage(0, armorHp);
            if (anim != null) anim.SetTrigger("attrack");
            base.AttrackItem(targetItem, zombie.theZombieRow);
            return true;
        }

        if (zombie.theFirstArmor != null && zombie.theFirstArmorHealth > 0 &&
            (zombie.theFirstArmorType == 2 || (zombie.theFirstArmorType == 8 && zombie is IronBalloonZombie)))
        {
            int armorHp = zombie.theFirstArmorHealth;
            Vector3 pos = zombie.theFirstArmor.transform.position;
            BucketType bType = zombie is BucketZombie ? BucketType.Bucket
                : zombie is IronBalloonZombie ? BucketType.IronHead
                : BucketType.Helmet;

            if (slot != null)
            {
                GameObject spawned = SpawnBucketVisual(bType, pos);
                zombie.TakeDamage(4, armorHp);
                if (spawned != null) HoldIron(slot, spawned, armorHp);
                return spawned != null;
            }
            targetItem = zombie.theFirstArmor;
            zombie.TakeDamage(4, armorHp);
            if (anim != null) anim.SetTrigger("attrack");
            base.AttrackItem(targetItem, zombie.theZombieRow);
            return true;
        }

        return false;
    }

    private GameObject SpawnBucketVisual(BucketType bucketType, Vector3 position)
    {
        string path = bucketType switch
        {
            BucketType.Helmet => "items/Helmet",
            BucketType.Jackbox => "items/Jackbox",
            BucketType.Ladder => "items/Ladder",
            BucketType.IronHead => "items/IronHead",
            BucketType.Door => "items/Door",
            _ => "items/Bucket",
        };
        GameObject prefab = Resources.Load<GameObject>(path) ?? Resources.Load<GameObject>("items/Bucket");
        if (prefab == null) return null;
        return Instantiate(prefab, position, Quaternion.identity, board != null ? board.transform : null);
    }

    protected override Bucket AttrackItem(GameObject item, int theRow)
    {
        if (attractingHand != null)
            return HoldIron(attractingHand, item, null);
        return base.AttrackItem(item, theRow);
    }

    private Bucket HoldIron(Hand hand, GameObject item, int? armorHealth)
    {
        if (hand == null || item == null) return null;

        Bucket bucket = item.GetComponent<Bucket>();
        if (bucket == null) bucket = item.AddComponent<Bucket>();
        bucket.magnetShroom = this;
        bucket.enabled = false;

        if (item.TryGetComponent<Collider2D>(out var col))
            col.enabled = false;

        string layerName = $"plant{thePlantRow}";
        if (item.TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = layerName;
            sg.sortingOrder = baseLayer + 30;
        }
        else if (item.TryGetComponent<Renderer>(out var rend))
        {
            rend.sortingLayerName = layerName;
            rend.sortingOrder = baseLayer + 30;
        }

        if (hand.grip != null)
            bucket.transform.SetParent(hand.grip, true);

        hand.pullStart = bucket.transform.localPosition;
        hand.item = bucket;
        hand.armorHealth = armorHealth;
        hand.heldFor = 0f;
        hand.cooldown = handCooldown;

        if (anim != null)
        {
            anim.SetBool(hand.coolingParameter, true);
            anim.SetTrigger(hand.attractTrigger);
        }
        GameAPP.PlaySound(83, 0.5f, 1f);
        return bucket;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        if (!this.IsPlantActive() || isCrashed || board == null || board.isScaredyDream)
            return;

        if (targetItem != null && attributeCountdown <= 0f)
        {
            Destroy(targetItem);
            targetItem = null;
        }

        ThreeMagnetUpdate();
        UpdateHand(leftHand, dt);
        UpdateHand(rightHand, dt);
    }

    private void UpdateHand(Hand hand, float dt)
    {
        if (hand == null) return;
        if (hand.cooldown > 0f)
            hand.cooldown = Mathf.Max(0f, hand.cooldown - dt);

        if (hand.item != null)
        {
            if (hand.heldFor < pullDuration)
            {
                float u = Mathf.Clamp01((hand.heldFor + dt) / pullDuration);
                hand.item.transform.localPosition = Vector3.Lerp(hand.pullStart, Vector3.zero, u);
            }
            hand.heldFor += dt;
            if (!hand.throwing && hand.heldFor >= holdDuration - throwReleaseTime)
            {
                hand.target = FindThrowTarget();
                if (hand.target != null)
                {
                    hand.throwing = true;
                    if (anim != null)
                        anim.SetTrigger(hand.throwTrigger);
                }
            }
        }
        else if (hand.cooldown <= 0f && !hand.throwing && anim != null)
        {
            anim.SetBool(hand.coolingParameter, false);
        }
    }

    private Zombie FindThrowTarget()
    {
        if (board == null || board.zombieArray == null) return null;
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        Zombie best = null;
        float bestDistSq = float.MaxValue;

        foreach (GameObject item in board.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (!ThreeMagnetIron.CanTarget(z, board, origin.x)) continue;

            Vector3 zPos = z.shadow != null ? z.shadow.transform.position : z.transform.position;
            float distSq = (zPos - origin).sqrMagnitude;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = z;
            }
        }
        return best;
    }

    public void AnimThrowLeft() => ReleaseIron(leftHand);
    public void AnimThrowRight() => ReleaseIron(rightHand);
    public void AnimFinishLeftThrow() { if (leftHand != null) leftHand.throwing = false; }
    public void AnimFinishRightThrow() { if (rightHand != null) rightHand.throwing = false; }

    private void ReleaseIron(Hand hand)
    {
        if (hand == null || !hand.throwing || hand.item == null || isCrashed || board == null || board.isScaredyDream)
            return;

        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        Zombie throwTarget = ThreeMagnetIron.CanTarget(hand.target, board, originX) ? hand.target : FindThrowTarget();
        if (throwTarget == null) return;

        Bucket bucket = hand.item;
        hand.item = null;
        hand.target = null;

        ThreeMagnetIron iron = bucket.gameObject.GetComponent<ThreeMagnetIron>();
        if (iron == null) iron = bucket.gameObject.AddComponent<ThreeMagnetIron>();
        int dmg = hand.armorHealth ?? attackDamage;
        iron.Launch(bucket, board, throwTarget, originX, dmg, Team.Player);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        DropHandIron(leftHand);
        DropHandIron(rightHand);
        base.DieEventMustExecute(reason);
    }

    private void DropHandIron(Hand hand)
    {
        if (hand == null) return;
        if (hand.item != null)
        {
            hand.item.magnetShroom = null;
            hand.item.DropFromMagnet();
            hand.item = null;
        }
        hand.target = null;
        hand.throwing = false;
        if (anim != null)
            anim.ResetTrigger(hand.throwTrigger);
    }
}
