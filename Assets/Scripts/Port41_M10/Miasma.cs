using System.Collections.Generic;
using UnityEngine;

public class Miasma : MonoBehaviour
{
    private const int NormalLifetime = 6;
    private const int SniperLifetime = 15;
    private int zombieLayer;
    private float lifeTimer;
    private float totalLifeTimer = NormalLifetime;
    private Vector3 driftDirection;

    public static readonly List<Miasma> miasmas = new List<Miasma>();
    public float timer;
    public float maxTimer = 1f;
    public int theRow;
    public bool sniper;
    public bool big;
    public float range = 1f;
    public float dmgMultiplier = 1f;

    private void Awake() => zombieLayer = LayerMask.GetMask("Zombie");

    private void Start() => timer = maxTimer;

    private void OnEnable() => miasmas.Add(this);

    private void OnDisable() => miasmas.Remove(this);

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        float delta = Time.deltaTime;
        timer -= delta;
        if (timer <= 0f)
        {
            timer = maxTimer;
            if (!Tick()) return;
        }

        transform.position += driftDirection * (0.2f * delta);
        lifeTimer += delta;
        if (lifeTimer > totalLifeTimer) Destroy(gameObject);
    }

    private bool Tick()
    {
        Board board = Board.Instance;
        int garlicCount = 0;
        foreach (var plant in Lawnf.GetPlantsByRow(theRow))
        {
            switch ((MixData.PlantType)plant.thePlantType)
            {
                case MixData.PlantType.GarlicPea: garlicCount++; break;
                case MixData.PlantType.GarlicRepeater: garlicCount += 2; break;
                case MixData.PlantType.GarlicSplit:
                case MixData.PlantType.GarlicThreePeater: garlicCount += 3; break;
                case MixData.PlantType.GarlicGatling: garlicCount += 4; break;
            }
        }

        var hits = Physics2D.OverlapCircleAll(transform.position, range, zombieLayer);
        foreach (var collider in hits)
        {
            if (collider == null || !collider.TryGetComponent<Zombie>(out var zombie) ||
                zombie.theStatus == 1 ||
                (!sniper && zombie.theZombieRow != theRow) || !InLandStatus(zombie.theStatus))
                continue;

            if (zombie.theZombieType == (int)ZombieType.UltimateSwordZombie) return false;

            if (!sniper)
            {
                zombie.AddPoisonLevel();
                if (garlicCount > 0)
                    zombie.TakeSourcedDamage(DamageType.Shieldless, 20 * garlicCount, (MixData.PlantType)(-1));
                continue;
            }

            zombie.SetPoison(10f);
            if (zombie.PoisonLevel <= 0) zombie.TakeSourcedDamage(DamageType.Shieldless, 300, MixData.PlantType.GarlicSniper);
            else zombie.DamagedByPoison(dmgMultiplier);

            if (zombie.beforeDying || zombie.theHealth <= 0f)
            {
                SetMiasma(zombie.Position, zombie.theZombieRow, board, true, big);
                if (zombie.theHealth > 0f) zombie.theHealth = 0f;
            }
        }
        return true;
    }

    private static bool InLandStatus(int status)
    {
        // The two PC jump tables exclude the off-ground movement states.
        return status != 3 && status != 7 && status != 9 && status != 10 &&
               status != 12 && status != 13 && status != 16 && status != 20 &&
               status != 21 && status != 23 && status != 24 && status != 44;
    }

    public static Miasma SetMiasma(Vector2 position, int row, Board board, bool sniper = false, bool big = false)
    {
        if (board == null) return null;
        if (!sniper)
        {
            foreach (var existing in miasmas)
                if (existing != null && existing.theRow == row) return null;
        }
        else if (miasmas.Count > 30)
        {
            Miasma nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var existing in miasmas)
            {
                if (existing == null) continue;
                float distance = ((Vector2)existing.transform.position - position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = existing;
                nearestDistance = distance;
            }
            if (nearest != null)
            {
                nearest.range += 0.1f;
                nearest.dmgMultiplier += 0.1f;
            }
            return null;
        }

        ParticleType type = sniper ? ParticleType.Miasma2 : ParticleType.Miasma;
        GameObject prefab = GameAPP.particlePrefab[(int)type];
        if (prefab == null) return null;
        GameObject cloud = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (!cloud.TryGetComponent<Miasma>(out var miasma))
        {
            Destroy(cloud);
            return null;
        }

        miasma.theRow = row;
        miasma.sniper = sniper;
        miasma.totalLifeTimer = sniper ? SniperLifetime : NormalLifetime;
        if (sniper)
        {
            miasma.driftDirection = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f).normalized;
            if (big)
            {
                miasma.big = true;
                miasma.range = 2f;
                miasma.maxTimer *= 0.5f;
            }
        }
        return miasma;
    }
}
