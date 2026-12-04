using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class UltimateMagnet : LanternMagnet
{
    private const float OrbitTime = 3f;
    private const float ProjectileSpeed = 20f;
    private const float TwoPi = 2f * Mathf.PI;

    private sealed class AttrackedBucket
    {
        public Bucket item;
        public float angle;
        public float elapsed;
        public Vector2 destination;
        public int damage;
    }

    private readonly List<AttrackedBucket> buckets = new List<AttrackedBucket>();
    private readonly List<AttrackedBucket> bullets = new List<AttrackedBucket>();
    private float nextAttraction;

    protected override bool UsesRegularAttraction => false;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var anchor = new GameObject("Shadow");
            anchor.transform.SetParent(transform, false);
        }
        base.Awake();
    }

    protected override void SetRange()
    {
        base.SetRange();
        if (Lawnf.TravelAdvanced(AdvBuff.电磁涡轮)) attrackRange *= 2f;
    }

    protected override void OnUpdate(float dt)
    {
        base.OnUpdate(dt);
        SetRange();
        nextAttraction -= dt;
        if (nextAttraction <= 0f)
        {
            nextAttraction = .5f;
            SearchZombieWithIron();
        }

        BucketsUpdate(dt);
        anim?.SetBool("attracking", buckets.Count != 0);
    }

    protected override void SearchZombieWithIron()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        bool wideAttraction = Lawnf.TravelAdvanced(AdvBuff.万磁王);
        int remaining = wideAttraction ? 3 : 1;

        Vector2 origin = (Vector2)transform.position + Vector2.up * .5f;
        var seen = new HashSet<Zombie>();
        Zombie firstTarget = null;
        foreach (var contact in Physics2D.OverlapCircleAll(origin, attrackRange, wideAttraction ? -1 : zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var zombie) && zombie.board == board &&
                zombie.Alive && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
                && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= rangeRow && seen.Add(zombie))
            {
                if (firstTarget == null) firstTarget = zombie;
                if (remaining > 0 && MoreAttrack(zombie)) remaining--;
                if (remaining == 0 && (!wideAttraction || firstTarget != null)) break;
                continue;
            }

            if (remaining == 0 || !wideAttraction || !contact.TryGetComponent<GridLadder>(out var ladder) ||
                ladder.board != board || Mathf.Abs(ladder.theItemRow - thePlantRow) > rangeRow)
                continue;
            if (CaptureArmor(null, BucketType.Ladder, ladder.transform.position, ladder.theItemRow) == null) continue;
            ladder.Die();
            if (--remaining == 0 && firstTarget != null) break;
        }

        if (wideAttraction && firstTarget != null)
            CaptureArmor(null, BucketType.Bucket, firstTarget.transform.position, firstTarget.theZombieRow);

        if (remaining < (wideAttraction ? 3 : 1))
            nextAttraction = wideAttraction ? .5f : Mathf.Max(.5f, attrackMaxTime);
    }

    protected override bool TryAttrackZombie(Zombie zombie) => MoreAttrack(zombie);

    protected virtual bool MoreAttrack(Zombie zombie)
    {
        if (zombie == null || !zombie.Alive || zombie.isMindControlled) return false;

        if (zombie.theSecondArmorType == 2 && zombie.theSecondArmorHealth > 0 && zombie.theSecondArmor != null)
        {
            BucketType type = zombie is LadderZombie ? BucketType.Ladder : BucketType.Door;
            if (CaptureArmor(zombie.theSecondArmor, type, zombie.theSecondArmor.transform.position, zombie.theZombieRow) == null)
                return false;
            if (zombie is LadderZombie ladder) ladder.LoseLadder();
            else zombie.TakeDamage((int)DamageType.Normal, zombie.theSecondArmorHealth);
            return true;
        }

        if ((zombie.theFirstArmorType == 2 || zombie is IronBalloonZombie && zombie.theFirstArmorType == 8) &&
            zombie.theFirstArmor != null && zombie.theFirstArmorHealth > 0)
        {
            BucketType type = zombie is ZombieFootball ? BucketType.Helmet : BucketType.Bucket;
            if (CaptureArmor(zombie.theFirstArmor, type, zombie.theFirstArmor.transform.position, zombie.theZombieRow) == null)
                return false;
            zombie.TakeDamage((int)DamageType.Shieldless, zombie.theFirstArmorHealth);
            return true;
        }

        int zombieType = zombie.theZombieType;
        if (zombieType is 202 or 204 or >= 303 and <= 306 or >= 315 and <= 317)
        {
            int amount = attackDamage * (Lawnf.TravelAdvanced(AdvBuff.万磁王) ? 3 : 1);
            zombie.TakeSourcedDamage(DamageType.Shieldless, amount, (MixData.PlantType)thePlantType);
            return true;
        }
        return false;
    }

    private Bucket CaptureArmor(GameObject armor, BucketType type, Vector3 position, int row)
    {
        string path = type switch
        {
            BucketType.Ladder => "items/Ladder",
            BucketType.Helmet => "items/Helmet",
            _ => "items/Bucket"
        };
        GameObject prefab = armor != null && armor.TryGetComponent<Bucket>(out _) ? armor : Resources.Load<GameObject>(path);
        if (prefab == null) return null;
        GameObject item = Instantiate(prefab, position, Quaternion.identity, board.transform);
        item.SetActive(true);
        if (item.TryGetComponent<Bucket>(out var bucket)) bucket.theBucketType = type;
        if (AttrackItem(item, row) != null) return bucket;
        Destroy(item);
        return null;
    }

    protected override Bucket AttrackItem(GameObject item, int row)
    {
        if (item == null || !item.TryGetComponent<Bucket>(out var bucket) || bucket.ultimag) return null;
        base.AttrackItem(item, row);
        bucket.ultimag = true;
        bucket.magnetShroom = this;
        bucket.enabled = false;
        foreach (var collider in item.GetComponentsInChildren<Collider2D>()) collider.enabled = false;

        float startAngle = buckets.Count > 0 ? buckets[0].angle : 0f;
        buckets.Add(new AttrackedBucket { item = bucket });
        for (int i = 0; i < buckets.Count; i++)
            buckets[i].angle = startAngle + i * TwoPi / buckets.Count;
        return bucket;
    }

    public virtual void BucketsUpdate() => BucketsUpdate(Time.deltaTime);

    private void BucketsUpdate(float dt)
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        Vector2 origin = (shoot != null ? shoot : transform).position;
        float speed = Mathf.Max(.1f, thePlantSpeed);
        for (int i = buckets.Count - 1; i >= 0; i--)
        {
            AttrackedBucket entry = buckets[i];
            if (entry.item == null) { buckets.RemoveAt(i); continue; }
            entry.elapsed += dt * speed;
            entry.angle += dt * TwoPi / OrbitTime;
            Vector2 orbit = origin + new Vector2(Mathf.Cos(entry.angle), Mathf.Sin(entry.angle));
            entry.item.transform.position = Vector3.Lerp(entry.item.transform.position,
                new Vector3(orbit.x, orbit.y, entry.item.transform.position.z), Mathf.Clamp01(dt * 10f));
            if (entry.elapsed < OrbitTime) continue;
            buckets.RemoveAt(i);
            Shoot(entry);
        }
        BulletUpdate(dt);
    }

    public virtual void Shoot()
    {
        if (buckets.Count == 0 || board == null) return;
        AttrackedBucket entry = buckets[0];
        buckets.RemoveAt(0);
        if (entry.item != null) Shoot(entry);
    }

    private void Shoot(AttrackedBucket entry)
    {
        Vector2 muzzle = (shoot != null ? shoot : transform).position;
        Vector2 origin = entry.item.transform.position;
        float bestDistance = float.PositiveInfinity;
        entry.destination = muzzle + Vector2.right * 10f;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (!CanHitUniqueZombie(target) && !TypeMgr.IsAirborneZombie(target)) continue;
            if (target == null || !target.Alive || target.isMindControlled || target.IsAwaitingVisibleEntrance ||
                !target.TryGetComponent<Collider2D>(out var collider) || !collider.enabled) continue;
            Vector2 center = collider.bounds.center;
            float distance = (center - origin).sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            entry.destination = center;
        }
        entry.damage = attackDamage;
        bullets.Add(entry);
    }

    public virtual void BulletUpdate() => BulletUpdate(Time.deltaTime);

    private void BulletUpdate(float dt)
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            AttrackedBucket shot = bullets[i];
            if (shot.item != null)
            {
                Transform projectile = shot.item.transform;
                Vector2 position = Vector2.MoveTowards(projectile.position, shot.destination, ProjectileSpeed * dt);
                projectile.position = new Vector3(position.x, position.y, projectile.position.z);
                if ((position - shot.destination).sqrMagnitude >= .25f) continue;
                int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(position.y) : thePlantRow;
                board.boardAction.CreateCherryExplode(position, Mathf.Clamp(row, 0, board.roadNum - 1),
                    CherryBombType.BulletAll, shot.damage, thePlantType);
                Destroy(shot.item.gameObject);
            }
            bullets.RemoveAt(i);
        }
    }

    public async void ShootingAttrackVoid()
    {
        int count = this.GetAttributeCount() + 1;
        var lifetime = this.GetCancellationTokenOnDestroy();
        for (int i = 0; i < count; i++)
        {
            if (await UniTask.Delay(200, cancellationToken: lifetime).SuppressCancellationThrow()
                || board == null || thePlantHealth <= 0) return;
            CaptureArmor(null, BucketType.Bucket, transform.position + Vector3.forward, thePlantRow);
        }
    }

    public override void AttributeEvent() { }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        foreach (var entry in buckets)
            if (entry.item != null) Destroy(entry.item.gameObject);
        foreach (var shot in bullets)
            if (shot.item != null) Destroy(shot.item.gameObject);
        buckets.Clear();
        bullets.Clear();
        EventManager.RemoveOwner(this);
        base.DieEventMustExecute(reason);
        MagnetSystem.MagnetSystemUpdate();
    }
}
