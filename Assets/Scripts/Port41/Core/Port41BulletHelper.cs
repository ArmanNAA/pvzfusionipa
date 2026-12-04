using UnityEngine;

public static class Port41BulletHelper
{
    public static GameObject SpawnBullet(float x, float y, int row, int bulletType, int movingWay, int damage = -1, int fromPlantType = -1)
    {
        if (Board.Instance == null || CreateBullet.Instance == null)
        {
            return null;
        }
        if (bulletType >= 0)
        {
            GameObject prefab = GameAPP.bulletPrefab[bulletType];
            if (prefab != null)
            {
                Bullet prefabBullet = prefab.GetComponent<Bullet>();
                if (prefabBullet != null)
                {
                    GameObject go = Object.Instantiate(prefab, new Vector3(x, y, 1f), Quaternion.identity, CreateBullet.Instance.transform);
                    go.name = prefab.name;
                    Bullet b = go.GetComponent<Bullet>();
                    b.theBulletType = bulletType;
                    b.theBulletRow = row;
                    b.theMovingWay = movingWay;
                    if (fromPlantType >= 0)
                        b.fromType = (MixData.PlantType)fromPlantType;
                    if (damage > 0)
                    {
                        b.theBulletDamage = damage;
                    }
                    else if (Port41ContentBootstrap.TryGetBulletDefaultDamage(bulletType, out int defDmg))
                    {
                        b.theBulletDamage = defDmg;
                    }
                    CreateBullet.Instance.SetLayer(row, go);
                    RegisterBulletInBoard(b);
                    return go;
                }
            }
        }

        int safeType = (bulletType >= 0 && GameAPP.bulletPrefab[bulletType] != null) ? bulletType : 0;
        GameObject stdGo = CreateBullet.Instance.SetBullet(x, y, row, safeType, movingWay);
        if (stdGo != null && stdGo.TryGetComponent<Bullet>(out var sb))
        {
            if (damage > 0) sb.theBulletDamage = damage;
            if (fromPlantType >= 0) sb.fromType = (MixData.PlantType)fromPlantType;
        }
        return stdGo;
    }

    public static GameObject SpawnLobbedBullet(float x, float y, int row, GameObject targetZombie, int bulletType, int damage = -1, float arcHeight = 1.6f, float flightTime = 0.8f, int fromPlantType = -1)
    {
        GameObject go = SpawnBullet(x, y, row, bulletType, -1, damage, fromPlantType);
        if (go == null)
        {
            return null;
        }
        if (go.TryGetComponent<Bullet>(out var b))
        {
            b.theMovingWay = -1;
            b.zombie = targetZombie;
        }
        Port41LobbedBulletMover mover = go.GetComponent<Port41LobbedBulletMover>();
        if (mover == null)
        {
            mover = go.AddComponent<Port41LobbedBulletMover>();
        }
        Vector3 targetPos = new Vector3(x + 6f, Mouse.Instance != null ? Mouse.Instance.GetBoxYFromRow(row) + 0.35f : y, 1f);
        if (targetZombie != null && targetZombie.TryGetComponent<Zombie>(out var tz) && tz.shadow != null)
        {
            targetPos = new Vector3(tz.shadow.transform.position.x, tz.shadow.transform.position.y + 0.35f, 1f);
        }
        else if (targetZombie != null)
        {
            targetPos = new Vector3(targetZombie.transform.position.x, targetZombie.transform.position.y + 0.35f, 1f);
        }
        mover.InitArc(new Vector3(x, y, 1f), targetPos, targetZombie, arcHeight, flightTime);
        return go;
    }

    public static GameObject SpawnDirectionalBullet(float x, float y, int row, Vector2 direction, int bulletType, int damage = -1, float speed = 6f, bool rotateRoot = false)
    {
        GameObject go = SpawnBullet(x, y, row, bulletType, -1, damage);
        if (go == null)
        {
            return null;
        }
        if (go.TryGetComponent<Bullet>(out var b))
        {
            b.theMovingWay = -1;
        }
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        Port41DirectionalBulletMover mover = go.GetComponent<Port41DirectionalBulletMover>();
        if (mover == null)
        {
            mover = go.AddComponent<Port41DirectionalBulletMover>();
        }
        mover.direction = dir;
        mover.speed = speed;
        if (rotateRoot)
        {
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
            Transform sh = go.transform.Find("Shadow");
            if (sh != null)
            {
                sh.rotation = Quaternion.identity;
            }
        }
        return go;
    }

    public static void MakeSplitBounceLeft(GameObject bulletObj, float leftEdgeX = -8.5f)
    {
        if (bulletObj == null)
        {
            return;
        }
        if (bulletObj.TryGetComponent<Bullet>(out var b))
        {
            b.theMovingWay = -1;
        }
        Port41SplitReverseMover mover = bulletObj.GetComponent<Port41SplitReverseMover>();
        if (mover == null)
        {
            mover = bulletObj.AddComponent<Port41SplitReverseMover>();
        }
        mover.leftEdgeX = leftEdgeX;
        mover.goingLeft = true;
        bulletObj.transform.localScale = new Vector3(-Mathf.Abs(bulletObj.transform.localScale.x), bulletObj.transform.localScale.y, bulletObj.transform.localScale.z);
    }

    public static Vector3 GetShootOrigin(Transform root, Transform explicitShoot, Vector3 fallbackOffset)
    {
        if (explicitShoot != null)
        {
            return explicitShoot.position;
        }
        Transform found = FindChildRecursive(root, "Shoot");
        if (found != null)
        {
            return found.position;
        }
        return root.position + fallbackOffset;
    }

    public static Transform FindChildRecursive(Transform root, string targetName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c.name == targetName)
            {
                return c;
            }
            Transform r = FindChildRecursive(c, targetName);
            if (r != null)
            {
                return r;
            }
        }
        return null;
    }

    private static void RegisterBulletInBoard(Bullet bullet)
    {
        if (bullet != null) bullet.TrackOnBoard(Board.Instance);
    }
}

public class Port41SplitReverseMover : MonoBehaviour
{
    public bool goingLeft = true;
    public float speed = 6f;
    public float leftEdgeX = -8.5f;

    private Bullet _bullet;

    private void Awake()
    {
        _bullet = GetComponent<Bullet>();
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0)
        {
            return;
        }
        if (goingLeft)
        {
            transform.Translate(speed * Time.deltaTime * Vector3.left);
            if (transform.position.x <= leftEdgeX)
            {
                goingLeft = false;
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
                if (_bullet != null)
                {
                    _bullet.theMovingWay = 0;
                }
                Destroy(this);
            }
        }
    }
}

public class Port41LobbedBulletMover : MonoBehaviour
{
    private static readonly RaycastHit2D[] FragmentContacts = new RaycastHit2D[32];
    private Vector3 _startPos;
    private Vector3 _targetPos;
    private GameObject _targetZombie;
    private float _arcHeight = 1.6f;
    private float _flightTime = 0.8f;
    private float _elapsed;
    private bool _landed;
    private Collider2D _col;
    private Bullet _bullet;
    private float _maxWorldY = float.MaxValue;
    private bool _fragmentFlight;
    private Vector2 _fragmentVelocity;
    private Vector2 _fragmentAcceleration;
    private BoxCollider2D _fragmentBox;

    public void InitArc(Vector3 startPos, Vector3 targetPos, GameObject targetZombie, float arcHeight, float flightTime)
    {
        _fragmentFlight = false;
        _startPos = startPos;
        _targetPos = targetPos;
        _targetZombie = targetZombie;
        _arcHeight = Mathf.Max(0.5f, arcHeight);
        _flightTime = Mathf.Max(0.25f, flightTime);
        _elapsed = 0f;
        _landed = false;
        _col = GetComponent<Collider2D>();
        _bullet = GetComponent<Bullet>();
        if (_col != null)
        {
            _col.enabled = false;
        }
        var camera = Camera.main;
        _maxWorldY = camera != null
            ? camera.ViewportToWorldPoint(new Vector3(0.5f, 0.94f, 10f)).y
            : float.MaxValue;
    }

    internal void GetArcKinematics(out Vector2 velocity, out Vector2 acceleration)
    {
        float progress = Mathf.Clamp01(_elapsed / _flightTime);
        velocity = (Vector2)(_targetPos - _startPos) / _flightTime;
        velocity.y += 4f * _arcHeight * (1f - 2f * progress) / _flightTime;
        acceleration = Vector2.down * (8f * _arcHeight / (_flightTime * _flightTime));
    }

    internal void InitFragmentFlight(Bullet bullet, Vector2 velocity, Vector2 acceleration)
    {
        _fragmentFlight = true;
        _bullet = bullet;
        _startPos = transform.position;
        _fragmentVelocity = velocity;
        _fragmentAcceleration = acceleration;
        _elapsed = 0f;
        _landed = false;
        _col = GetComponent<Collider2D>();
        _fragmentBox = _col as BoxCollider2D;
        if (_col != null) _col.enabled = false;
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || _landed)
        {
            return;
        }
        if (_fragmentFlight)
        {
            UpdateFragmentFlight();
            return;
        }
        if (_targetZombie != null && _targetZombie.TryGetComponent<Zombie>(out var z)
            && z.theStatus != 1 && !z.IsAwaitingVisibleEntrance && z.shadow != null)
        {
            _targetPos = new Vector3(z.shadow.transform.position.x, z.shadow.transform.position.y + 0.35f, 1f);
        }
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _flightTime);
        Vector3 flat = Vector3.Lerp(_startPos, _targetPos, t);
        float arc = _arcHeight * 4f * t * (1f - t);
        float clampedY = Mathf.Min(flat.y + arc, Mathf.Max(flat.y, _maxWorldY));
        transform.position = new Vector3(flat.x, clampedY, 1f);

        if (_bullet != null && _bullet.shadow != null)
        {
            _bullet.shadow.transform.position = new Vector3(flat.x, flat.y - 0.35f, 1f);
        }
        if (_col != null && t >= 0.80f && !_col.enabled)
        {
            _col.enabled = true;
        }
        if (_elapsed >= _flightTime + 0.08f)
        {
            _landed = true;
            Zombie target = _targetZombie != null ? _targetZombie.GetComponent<Zombie>() : null;
            if (_bullet != null)
                _bullet.ResolveLobbedImpact(target);
            Destroy(this);
        }
    }

    private void UpdateFragmentFlight()
    {
        Vector2 previous = transform.position;
        _elapsed += Time.deltaTime;
        Vector2 next = (Vector2)_startPos + _fragmentVelocity * _elapsed
            + _fragmentAcceleration * (0.5f * _elapsed * _elapsed);
        int row = _bullet.theBulletRow;
        float ground = FragmentGroundY(next.x, row);
        bool lands = _fragmentVelocity.y + _fragmentAcceleration.y * _elapsed < 0f && next.y <= ground + 0.5f;
        if (lands)
        {
            float startHeight = previous.y - FragmentGroundY(previous.x, row);
            float endHeight = next.y - ground;
            next = Vector2.Lerp(previous, next, Mathf.InverseLerp(startHeight, endHeight, 0.5f));
            ground = FragmentGroundY(next.x, row);
        }

        Zombie target = FindFragmentContact(previous, ref next);
        transform.position = new Vector3(next.x, next.y, _startPos.z);
        if (_bullet.shadow != null)
        {
            Transform shadow = _bullet.shadow.transform;
            shadow.position = new Vector3(next.x, ground, shadow.position.z);
        }
        if (target == null && !lands) return;

        _landed = true;
        _bullet.ResolveLobbedImpact(target);
        Destroy(this);
    }

    private Zombie FindFragmentContact(Vector2 previous, ref Vector2 next)
    {
        if (_fragmentBox == null) return null;

        Vector2 offset = transform.TransformVector(_fragmentBox.offset);
        Vector3 scale = transform.lossyScale;
        Vector2 size = Vector2.Scale(_fragmentBox.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
        Vector2 travel = next - previous;
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(_bullet.zombieLayer);
        int count = Physics2D.BoxCast(previous + offset, size, transform.eulerAngles.z, travel.normalized,
            filter, FragmentContacts, travel.magnitude);
        Zombie closest = null;
        float closestDistance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D contact = FragmentContacts[i];
            if (contact.distance >= closestDistance || !BulletHitFilter.TryResolveZombie(contact.collider, out var target)
                || !Lawnf.InPcLandStatus(target.theStatus) || !BulletHitFilter.CanHitZombie(_bullet, target)) continue;

            closest = target;
            closestDistance = contact.distance;
        }
        System.Array.Clear(FragmentContacts, 0, count);
        if (closest != null) next = previous + travel.normalized * closestDistance;
        return closest;
    }

    private static float FragmentGroundY(float x, int row)
    {
        return Board.Instance?.SceneLayout?.HeightAtX(row, x) ?? Lawnf.GetBoxYFromRow(row);
    }
}

public class Port41DirectionalBulletMover : MonoBehaviour
{
    public Vector2 direction = Vector2.right;
    public float speed = 6f;

    private Bullet _bullet;
    private float _life;

    private void Awake()
    {
        _bullet = GetComponent<Bullet>();
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0)
        {
            return;
        }
        if (_bullet != null && (_bullet.theMovingWay == 2 || _bullet.theMovingWay == 6))
        {
            Destroy(this);
            return;
        }
        _life += Time.deltaTime;
        if (_life > 8f)
        {
            if (_bullet != null) _bullet.Die();
            else Destroy(gameObject);
            return;
        }
        Vector3 delta = (Vector3)(direction.normalized * (speed * Time.deltaTime));
        transform.position += delta;
        if (_bullet != null && _bullet.shadow != null)
        {
            _bullet.shadow.transform.position = new Vector3(transform.position.x, transform.position.y - 0.55f, 1f);
        }
    }
}
