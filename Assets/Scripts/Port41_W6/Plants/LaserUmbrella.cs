using System.Collections.Generic;
using UnityEngine;

public class LaserUmbrella : LanternUmbrella
{
    public GameObject theLightPrefab;
    public GameObject ballPrefab;
    public GameObject lightBall;
    public bool main;
    public int maxTarget;

    private readonly List<Plant> _connectedPlants = new List<Plant>();
    private readonly List<Zombie> _trackedZombies = new List<Zombie>();
    private readonly List<GameObject> _channelObjects = new List<GameObject>();
    private GameObject _connectBeam;
    private float _beamAttackTimer;
    private float _beamHealTimer;

    protected override void Awake()
    {
        base.Awake();
        if (maxTarget <= 0) maxTarget = 3;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        CreateChannel();
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        UpdateLight();
        HealUpdate();
        SearchZombieUpdate();
        _beamAttackTimer += Time.deltaTime;
        if (_beamAttackTimer >= 0.5f)
        {
            _beamAttackTimer = 0f;
            AttackZombie();
        }
    }

    public virtual void AddPlant()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        _connectedPlants.Clear();
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p != this && p.thePlantHealth > 0 && !_connectedPlants.Contains(p))
            {
                _connectedPlants.Add(p);
                if (p is LaserUmbrella other) Connected(other);
            }
        }
    }

    public virtual void AddZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        _trackedZombies.Clear();
        int cap = maxTarget > 0 ? maxTarget : 3;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z == null || z.theStatus == 1 || z.isMindControlled) continue;
            if (Vector2.Distance(z.transform.position, transform.position) <= 5.5f)
            {
                _trackedZombies.Add(z);
                if (_trackedZombies.Count >= cap) break;
            }
        }
        CreateChannel();
    }

    public virtual void AttackZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 45);
        bool hit = false;
        for (int i = _trackedZombies.Count - 1; i >= 0; i--)
        {
            var z = _trackedZombies[i];
            if (z == null || z.theStatus == 1) { _trackedZombies.RemoveAt(i); continue; }
            z.TakeDamage(0, dmg);
            hit = true;
        }
        if (hit) GameAPP.PlaySound((int)SoundType.Laser);
    }

    public virtual void CheckPlant()
    {
        for (int i = _connectedPlants.Count - 1; i >= 0; i--)
        {
            var p = _connectedPlants[i];
            if (p == null || p.thePlantHealth <= 0 || Vector2.Distance(p.transform.position, transform.position) > 3.2f)
                _connectedPlants.RemoveAt(i);
        }
    }

    public virtual void CheckZombie()
    {
        for (int i = _trackedZombies.Count - 1; i >= 0; i--)
        {
            var z = _trackedZombies[i];
            if (z == null || z.theStatus == 1 || Vector2.Distance(z.transform.position, transform.position) > 6.0f)
                _trackedZombies.RemoveAt(i);
        }
    }

    public virtual void Connected(Plant target = null)
    {
        if (target == null)
        {
            foreach (var p in _connectedPlants)
            {
                if (p is LaserUmbrella lu) { target = lu; break; }
            }
        }
        if (target == null) return;
        if (_connectBeam == null)
        {
            _connectBeam = new GameObject("connect");
            _connectBeam.transform.SetParent(transform, false);
            var lr = _connectBeam.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.08f;
            lr.sortingLayerName = $"particle{Mathf.Clamp(thePlantRow, 0, 5)}";
        }
        var line = _connectBeam.GetComponent<LineRenderer>();
        if (line != null)
        {
            line.SetPosition(0, transform.position);
            line.SetPosition(1, target.transform.position);
        }
    }

    public virtual void CreateChannel()
    {
        if (_channelObjects.Count == 0 && theLightPrefab != null)
        {
            var go = Instantiate(theLightPrefab, transform.position, Quaternion.identity, transform);
            _channelObjects.Add(go);
        }
        if (lightBall == null && ballPrefab != null)
        {
            lightBall = Instantiate(ballPrefab, transform.position + Vector3.up * 0.4f, Quaternion.identity, transform);
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EvolutionFogSystem.UnregisterLightPlant(this);
        foreach (var go in _channelObjects)
            if (go != null) Destroy(go);
        _channelObjects.Clear();
    }

    public virtual void DisConnected()
    {
        _connectedPlants.Clear();
        if (_connectBeam != null)
        {
            if (Application.isPlaying) Destroy(_connectBeam);
            else DestroyImmediate(_connectBeam);
            _connectBeam = null;
        }
    }

    public virtual void Explode()
    {
        CreateParticle.SetParticle(100, transform.position, thePlantRow);
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, Lawnf.TravelAdvanced(23) ? 600 : 300);
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 2.8f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
                z.TakeDamage(0, dmg);
        }
    }

    public virtual void HealUpdate()
    {
        SearchPlant();
        _beamHealTimer += Time.deltaTime;
        if (_beamHealTimer >= 1.0f)
        {
            _beamHealTimer = 0f;
            foreach (var p in _connectedPlants)
                if (p != null && p.thePlantHealth > 0) p.Recover(Mathf.Max(10, p.thePlantMaxHealth / 40));
        }
    }

    protected override void OnFixedUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (board.bulletArray != null)
        {
            for (int i = 0; i < board.bulletArray.Count; i++)
            {
                var bGo = board.bulletArray[i];
                if (bGo == null || !bGo.TryGetComponent<Bullet>(out var b) || !b.isZombieBullet) continue;
                if (Vector2.Distance(b.transform.position, transform.position) <= 1.8f)
                {
                    b.Die();
                }
            }
        }
    }

    public virtual void SearchPlant()
    {
        if (this == null) return;
        _connectedPlants.Clear();
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
        if (p != null && p != this) AddPlant();
        }
    }

    public virtual void SearchZombieUpdate()
    {
        _trackedZombies.Clear();
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && Lawnf.InLandStatus(z) && Vector2.Distance(z.transform.position, transform.position) <= 6f)
                _trackedZombies.Add(z);
        }
    }

    public virtual void UpdateLight()
    {
        CheckZombie();
        CheckPlant();
        if (_connectBeam != null && _connectedPlants.Count > 0)
            Connected(_connectedPlants[0]);
        else if (_connectBeam != null)
            DisConnected();
    }

    public virtual void InitChannel()
    {
        CreateChannel();
        SearchPlant();
    }

    protected override void PlantShootUpdate()
    {
        SearchZombieUpdate();
        AttackZombie();
    }
}
