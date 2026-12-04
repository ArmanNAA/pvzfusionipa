using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BulletType = CreateBullet.BulletType;
using PlantType = MixData.PlantType;

public partial class Bullet
{
    internal MonoBehaviour orbitOwner;
}

public class MagnetNut : WallNut
{
    private const float AttractRange = 2.2f;
    private const float OrbitRadius = 2f;
    private const float OrbitSpeed = 3f;
    private const float BulletLifetime = 20f;
    private const int UltimateSunBullet = 165;
    private const int RogueBullet = 245;
    private const int Stationary = -1;

    private sealed class CapturedBullet
    {
        public Bullet Bullet;
        public float Angle;
        public int FireLevel;
        public int OriginalMovement;
        public bool WasFreeAim;
        public Port41DirectionalBulletMover Mover;
    }

    private sealed class RogueConfig : GameLevel.RogueShooting.MagnetNut
    {
        internal RogueConfig() { }

        public override void ReinforcePlant(Plant plant)
        {
            if (plant is MagnetNut nut)
            {
                nut.maxBulletCount = 1000;
                nut.rogueAttackEnabled = true;
            }
        }
    }

    private readonly List<CapturedBullet> bullets = new List<CapturedBullet>();
    public readonly Dictionary<BulletType, long> gets = new Dictionary<BulletType, long>();
    private bool rogueAttackEnabled;
    private float rogueShotTime;

    public int maxBulletCount = 100;
    public int currentBulletCount => bullets.Count;
    public bool Full => currentBulletCount >= maxBulletCount;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
        var configs = GameLevel.RogueShooting.Config.configs;
        if (!configs.TryGetValue(PlantType.MagnetNut, out var config) || config == null
            || config.GetType() == typeof(GameLevel.RogueShooting.MagnetNut))
            configs[PlantType.MagnetNut] = new RogueConfig();
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        float dt = Time.deltaTime;
        float level = this.GetShootingLevel();
        float radius = OrbitRadius * (1f + level * 0.12f);
        float turn = OrbitSpeed * (1f + level * 0.8f) * dt / radius;
        Vector3 center = OrbitCenter();
        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            CapturedBullet captured = bullets[i];
            Bullet bullet = captured.Bullet;
            if (bullet == null || bullet.hasHitTarget || bullet.theMovingWay != Stationary
                || bullet.fireLevel != captured.FireLevel)
            {
                Release(captured);
                bullets.RemoveAt(i);
                continue;
            }
            if (bullet.theExistTime > BulletLifetime)
            {
                bullets.RemoveAt(i);
                bullet.orbitOwner = null;
                bullet.Die();
                continue;
            }

            captured.Angle += turn;
            Vector3 next = center + new Vector3(Mathf.Cos(captured.Angle), Mathf.Sin(captured.Angle), 0f) * radius;
            bullet.transform.position = Vector3.Lerp(bullet.transform.position, next, dt * 5f);
        }

        if (!rogueAttackEnabled || !this.IsPlantActive() || thePlantSpeed <= 0f) return;
        rogueShotTime -= dt * thePlantSpeed;
        if (rogueShotTime > 0f) return;
        rogueShotTime = 0.5f;
        ShootRogueBurst(center);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!Full && this.IsPlantActive()) SearchBullet();
    }

    public virtual void SearchBullet()
    {
        if (board == null || GameAPP.theGameStatus != 0 || Full) return;
        Vector3 center = OrbitCenter();
        int layers = LayerMask.GetMask("Bullet", "Default");
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, AttractRange, layers))
        {
            if (Full) break;
            Bullet bullet = hit.GetComponentInParent<Bullet>();
            if (bullet == null || !bullet.isActiveAndEnabled || bullet.hasHitTarget || bullet.orbitOwner != null
                || bullet.theBulletType == UltimateSunBullet
                || bullet.theMovingWay != (int)BulletMoveWay.MoveRight
                    && bullet.theMovingWay != (int)BulletMoveWay.MoveRight_threePeater) continue;

            Vector2 offset = bullet.transform.position - center;
            Capture(bullet, Mathf.Atan2(offset.y, offset.x));
            if ((int)bullet.fromType == thePlantType) continue;

            var type = (BulletType)bullet.theBulletType;
            gets.TryGetValue(type, out long count);
            gets[type] = count + 1;
            if (Lawnf.TravelAdvanced(AdvBuff.Shooting_磁坚诅咒))
            {
                this.AddShootingCurse(1);
                var travel = TravelMgr.Instance;
                if (this.GetShootingCurse() >= 5000 && travel != null
                    && travel.RemoveNormalBuff(AdvBuff.Shooting_磁坚诅咒))
                {
                    travel.GetNormalBuff(AdvBuff.Shooting_磁坚祝福);
                    InGameText.Instance.ShowText("磁力坚果的诅咒效果反转了", 3f, -400f);
                    GameAPP.PlaySound((int)SoundType.Diamond);
                }
            }
        }
    }

    private Vector3 OrbitCenter()
    {
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        position.y += 0.5f;
        position.z = 0f;
        return position;
    }

    private void Capture(Bullet bullet, float angle)
    {
        var mover = bullet.GetComponent<Port41DirectionalBulletMover>();
        bullets.Add(new CapturedBullet
        {
            Bullet = bullet,
            Angle = angle,
            FireLevel = bullet.fireLevel,
            OriginalMovement = bullet.theMovingWay,
            WasFreeAim = bullet.FreeAim,
            Mover = mover != null && mover.enabled ? mover : null,
        });
        if (mover != null) mover.enabled = false;
        if (bullet.TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
        bullet.orbitOwner = this;
        bullet.isZombieBullet = false;
        bullet.theMovingWay = Stationary;
        bullet.FreeAim = true;
        bullet.zombieBlockType = 0;
        if (bullet.TryGetComponent<SortingGroup>(out var sorting))
        {
            string layer = SortingLayer.NameToID("bullet11") != 0 ? "bullet11" : $"bullet{board.VisualRow(thePlantRow)}";
            sorting.sortingLayerName = layer;
        }
    }

    private void ShootRogueBurst(Vector3 center)
    {
        if (Full || Lawnf.TravelAdvanced(AdvBuff.Shooting_磁坚诅咒) || CreateBullet.Instance == null)
            return;

        int damage = this.GetPlantStatus() == (PlantStatus)25 ? 525 : 175;
        bool aura = Lawnf.TravelAdvanced(AdvBuff.Shooting_磁坚质变);
        for (int i = 0; i < 3; i++)
            ShootOrbitBullet(center, RogueBullet, damage, 2f * Mathf.PI * i / 3f, aura);

        if (!Lawnf.TravelAdvanced(AdvBuff.Shooting_磁坚祝福)) return;
        int mostCommon = RogueBullet;
        long highestCount = 0;
        foreach (var entry in gets)
        {
            if (entry.Value <= highestCount) continue;
            highestCount = entry.Value;
            mostCommon = (int)entry.Key;
        }
        ShootOrbitBullet(center, mostCommon, 175, Mathf.PI, false);
    }

    private void ShootOrbitBullet(Vector3 center, int type, int damage, float angle, bool aura)
    {
        GameObject shot = Port41BulletHelper.SpawnBullet(center.x, center.y, thePlantRow, type,
            (int)BulletMoveWay.MoveRight, damage, thePlantType);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        if (!Full) Capture(bullet, angle);
        if (aura)
        {
            bullet.theExistTime = 10f;
            if (bullet is Bullet_pierce pierce) pierce.maxDistinctHits = int.MaxValue;
        }
    }

    private static void Release(CapturedBullet captured)
    {
        Bullet bullet = captured.Bullet;
        if (bullet == null) return;
        bullet.orbitOwner = null;
        if (bullet.hasHitTarget || bullet.theMovingWay != Stationary) return;
        bullet.theMovingWay = captured.OriginalMovement;
        bullet.FreeAim = captured.WasFreeAim;
        bullet.StraightSpeed = 6f;
        if (captured.Mover != null) captured.Mover.enabled = true;
    }

    private void ReleaseBullets()
    {
        foreach (CapturedBullet captured in bullets) Release(captured);
        bullets.Clear();
    }

    private void OnDisable() => ReleaseBullets();

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        ReleaseBullets();
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
        base.DieEventMustExecute(reason);
    }
}
