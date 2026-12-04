using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class IFVIronPuff : IronPuff
{
    public Transform shoot_pult;
    public Transform shoot_sniper;
    public SortingGroup heart;
    public Transform pult;
    private Zombie airTarget;
    private Zombie sniperTarget;
    private float sniperTimer;
    private float pultTimer;

    protected override void Awake()
    {
        base.Awake();
        if (heart != null) heart.gameObject.SetActive(false);
        sniperTimer = Random.Range(.5f, 3f);
        pultTimer = Random.Range(.5f, 3f);
    }

    protected override void OnUpdate()
    {
        base.OnUpdate();
        if (board == null || !this.IsPlantActive()) return;
        PultUpdate();
        float elapsed = Time.deltaTime * thePlantSpeed;
        sniperTimer -= elapsed;
        if (sniperTimer < 0f)
        {
            sniperTimer = thePlantAttackInterval * 3f * Random.Range(.95f, 1.05f);
            if (Lawnf.TravelAdvanced(24)) sniperTimer *= 2.5f;
            sniperTarget = SniperSearch();
            if (sniperTarget != null) anim.SetTrigger("shoot2");
        }
        pultTimer -= elapsed;
        if (pultTimer < 0f)
        {
            pultTimer = thePlantAttackInterval * 2f * Random.Range(.95f, 1.05f);
            if (airTarget != null) anim.SetTrigger("shoot3");
        }
    }

    protected override Bullet Shoot1()
    {
        if (shoot == null || board == null) return null;
        var shot = Port41BulletHelper.SpawnBullet(shoot.position.x, shoot.position.y, thePlantRow, 90, 0, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        GameAPP.PlaySound(Random.Range(3, 5), .5f);
        return bullet;
    }

    public void AnimShoot2() => Shoot2();

    protected override Bullet Shoot2()
    {
        sniperTarget = SniperSearch();
        if (sniperTarget == null || shoot_sniper == null) return null;
        var hit = sniperTarget.GetComponent<Collider2D>();
        Vector2 target = hit.bounds.center;
        ParticleManager.Instance?.SetParticle((ParticleType)18, target, sniperTarget.theZombieRow);
        this.AddAttributeCount(1);
        bool boosted = Lawnf.TravelAdvanced(24);
        bool critical = this.GetAttributeCount() >= 6 || boosted;
        if (critical) this.SetAttributeCount(0);
        var type = critical ? DamageType.MaxDamage : DamageType.Shieldless;
        int damage = critical ? 1000000 : attackDamage * 5;
        sniperTarget.TakeSourcedDamage(type, damage, (MixData.PlantType)thePlantType);
        Vector2 origin = shoot_sniper.position;
        int pierce = this.GetShootingLevel();
        Vector2 direction = (target - origin).normalized;
        if (Lawnf.TravelAdvanced(12011))
            StartCoroutine(Ricochet(origin, direction, pierce));
        else
        {
            DrawBeam(origin, origin + direction * 50f);
            foreach (var ray in Physics2D.RaycastAll(origin, direction, 50f, zombieLayer))
            {
                if (!ray.collider.TryGetComponent<Zombie>(out var targetZombie) || !CanSnipe(targetZombie)) continue;
                HitWithBeam(targetZombie, ray.point, damage, type);
                if (--pierce == 0) break;
            }
        }
        GameAPP.PlaySound(40, .2f);
        if (boosted && Random.Range(0, 3) == 0) anim.SetTrigger("shoot2");
        return null;
    }

    public void AnimShoot3()
    {
        if (shoot_pult == null || board == null) return;
        var shot = Port41BulletHelper.SpawnBullet(shoot_pult.position.x, shoot_pult.position.y, thePlantRow,
            116, (int)BulletMoveWay.Track, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        bullet.zombie = airTarget == null ? null : airTarget.gameObject;
        bullet.transform.rotation = shoot_pult.rotation;
        bullet.StraightSpeed *= 2.5f;
        GameAPP.PlaySound(Random.Range(3, 5), .5f);
    }

    private void PultUpdate()
    {
        if (!CanHitAir(airTarget))
            airTarget = Lawnf.GetAllZombies(board).Find(CanHitAir);
        if (heart != null)
        {
            heart.gameObject.SetActive(airTarget != null);
            if (airTarget != null)
            {
                heart.transform.position = airTarget.GetComponent<Collider2D>().bounds.center;
                heart.sortingLayerName = $"bullet{board.VisualRow(thePlantRow)}";
            }
        }
        if (pult == null || shoot_pult == null) return;
        float angle = 45f;
        if (airTarget != null)
        {
            var direction = airTarget.GetComponent<Collider2D>().bounds.center - shoot_pult.position;
            angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }
        float z = Mathf.LerpAngle(pult.eulerAngles.z, angle, Time.deltaTime * 7f);
        pult.rotation = Quaternion.Euler(0, 0, z);
    }

    private bool CanHitAir(Zombie target) => target != null && target.TryGetComponent<Collider2D>(out var hit)
        && hit.enabled && !target.isMindControlled && target.theZombieRow == thePlantRow
        && target.theStatus == (int)ZombieStatus.Flying && target.Position.x > shadow.transform.position.x
        && target.Position.x < CreateZombie.GetDefaultEntranceX(board);

    private static bool CanSnipe(Zombie target) => target != null && !target.isMindControlled && !target.beforeDying
        && target.TryGetComponent<Collider2D>(out var hit) && hit.enabled &&
        target.theStatus is not (1 or 12 or 21 or 23 or 24 or 44);

    private Zombie SniperSearch()
    {
        Zombie best = null;
        float distance = float.PositiveInfinity;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (!CanSnipe(target)) continue;
            float range = (target.Position - (Vector2)shadow.transform.position).sqrMagnitude;
            if (range >= distance) continue;
            distance = range;
            best = target;
        }
        return best;
    }

    private IEnumerator Ricochet(Vector2 start, Vector2 direction, int pierce)
    {
        Rect bounds = board.SceneLayout?.Bounds ?? Rect.MinMaxRect(Lawnf.GetBoxXFromColumn(0) - .675f,
            Lawnf.GetBoxYFromRow(board.roadNum - 1) - .8f,
            Lawnf.GetBoxXFromColumn(board.columnNum - 1) + .675f, Lawnf.GetBoxYFromRow(0) + .8f);
        int hits = 0;
        for (int bounce = 0; bounce <= pierce + 2; bounce++)
        {
            float dx = Mathf.Abs(direction.x) < .0001f ? float.PositiveInfinity
                : ((direction.x > 0 ? bounds.xMax : bounds.xMin) - start.x) / direction.x;
            float dy = Mathf.Abs(direction.y) < .0001f ? float.PositiveInfinity
                : ((direction.y > 0 ? bounds.yMax : bounds.yMin) - start.y) / direction.y;
            float extent = Mathf.Min(50f, dx, dy);
            if (extent <= 0f) yield break;
            Vector2 end = start + extent * direction;
            foreach (var ray in Physics2D.RaycastAll(start, direction, extent, zombieLayer))
            {
                if (!ray.collider.TryGetComponent<Zombie>(out var zombie) || !CanSnipe(zombie)) continue;
                hits++;
                float scale = Mathf.Clamp(1f - .1f * (hits - pierce), .1f, 1f);
                HitWithBeam(zombie, ray.point, (int)(5f * attackDamage * scale), DamageType.Shieldless);
            }
            DrawBeam(start, end);
            if (extent >= 50f) yield break;
            direction = Vector2.Reflect(direction, dx <= dy ? Vector2.right : Vector2.up);
            start = end + direction * .01f;
            yield return null;
        }
    }

    private void HitWithBeam(Zombie zombie, Vector2 position, int damage, DamageType type)
    {
        zombie.TakeSourcedDamage(type, damage, (MixData.PlantType)thePlantType);
        ParticleManager.Instance?.SetParticle((ParticleType)18, position, zombie.theZombieRow);
    }

    private void DrawBeam(Vector2 from, Vector2 to)
    {
        var node = new GameObject("IFV sniper beam");
        node.transform.SetParent(board.transform, false);
        var line = node.AddComponent<LineRenderer>();
        line.sharedMaterial = Resources.Load<Material>("plants/electriconion/electirc_repeat");
        line.sortingLayerName = "particle11";
        line.sortingOrder = 30000;
        line.numCapVertices = 10;
        line.textureMode = LineTextureMode.Tile;
        line.widthMultiplier = .25f;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        StartCoroutine(FadeBeam(line));
        Destroy(node, 1f);
    }

    private static IEnumerator FadeBeam(LineRenderer line)
    {
        for (float alpha = 1f; line != null && alpha > 0f; alpha -= 5f * Time.deltaTime)
        {
            line.startColor = line.endColor = new Color(.8f, .8f, .8f, .8f * alpha);
            yield return null;
        }
        if (line != null) Destroy(line.gameObject);
    }
}
