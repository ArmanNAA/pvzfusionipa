using UnityEngine;
using System.Collections;

public class FloatingFumeShroom : FumeShroom
{
    private const int SporeBullet = 263;
    private const int RainWaves = 3;
    private uint rainGeneration;

    public int RainCount = 12;
    public float RainDuration = 0.45f;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
    }

    protected override Bullet Shoot1()
    {
        if (board == null || !this.IsPlantActive()) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, Vector3.up * 0.5f);
        GameObject fume = ParticleManager.Instance?.Spawn((ParticleType)19, origin, thePlantRow);
        if (fume != null) fume.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        GameAPP.PlaySound(58);
        AttackZombie();
        StartSporeRain(origin.y);
        return null;
    }

    protected override void AttackZombie()
    {
        if (board == null) return;

        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        bool hit = false;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (!SearchUniqueZombie(target) || target.theZombieRow != thePlantRow
                || target.theStatus != (int)ZombieStatus.Flying) continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x <= originX || x >= originX + FumeRange) continue;

            DamageFumeTarget(target);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3));
    }

    private IEnumerator SporeRain(float startX, float cloudY, int row, int damage, uint generation)
    {
        int remaining = Mathf.Max(1, RainCount);
        int perWave = Mathf.CeilToInt(remaining / (float)RainWaves);
        float delay = Mathf.Max(0.03f, RainDuration) / RainWaves;
        float elapsed = 0f;
        for (int wave = 0; wave < RainWaves; wave++)
        {
            float waveTime = (wave + 1) * delay;
            while (elapsed < waveTime)
            {
                yield return null;
                if (GameAPP.theGameStatus == 0) elapsed += Time.deltaTime;
            }
            if (generation != rainGeneration || board == null) yield break;

            int count = Mathf.Min(perWave, remaining);
            for (int i = 0; i < count; i++)
            {
                float progress = Mathf.Clamp01(elapsed * Random.Range(1f, 3f) * 0.5f);
                float x = startX + Mathf.Lerp(0.35f, FumeRange - 0.15f, progress);
                if (x > (board.SceneLayout?.Bounds.xMax ?? CreateZombie.GetDefaultEntranceX(board))) continue;

                float ground = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row);
                float y = Mathf.Max(ground + 0.9f, cloudY + Random.Range(-0.08f, 0.08f));
                GameObject shot = Port41BulletHelper.SpawnBullet(x, y, row, SporeBullet,
                    (int)BulletMoveWay.Throw, damage, thePlantType);
                if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;
                bullet.Damage = damage;
                bullet.parentPlant = gameObject;
                bullet.originY = ground;
                bullet.Vx = 0f;
                bullet.Vy = -1.2f;
                bullet.g = 2.125f;
                bullet.StartCoroutine(FallUntilLanding(bullet));
            }
            remaining -= count;
        }
    }

    private static IEnumerator FallUntilLanding(Bullet bullet)
    {
        var movement = new MoveWay_throw { bullet = bullet };
        while (bullet != null && !bullet.hasHitTarget && !bullet.isLand)
        {
            yield return null;
            if (GameAPP.theGameStatus == 0) movement.PositionUpdate();
        }
        if (bullet != null && !bullet.hasHitTarget) bullet.HitLand();
    }

    public virtual void SporeRain()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, Vector3.up * 0.5f);
        StartSporeRain(origin.y);
    }

    private void StartSporeRain(float cloudY)
    {
        if (board == null || !isActiveAndEnabled || !this.IsPlantActive()
            || GameAPP.bulletPrefab[SporeBullet] == null) return;
        float startX = shadow != null ? shadow.transform.position.x : transform.position.x;
        StartCoroutine(SporeRain(startX, cloudY, thePlantRow, Mathf.Max(0, Mathf.RoundToInt(attackDamage * 0.25f)), rainGeneration));
    }

    private void OnDisable()
    {
        rainGeneration++;
        StopAllCoroutines();
    }

    protected override bool SearchUniqueZombie(Zombie target)
    {
        if (target == null || target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance)
            return false;
        return base.SearchUniqueZombie(target) || target.theStatus == (int)ZombieStatus.Flying;
    }
}
