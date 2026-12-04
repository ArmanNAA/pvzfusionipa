using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine.Rendering;
using System.Collections.Generic;
using UnityEngine;

public class FumeSquash : FumeShroom
{
    public class SquashMotion {
        public Transform transform; public SpriteRenderer body; public SortingGroup sortingGroup;
        public int sortingLayer; public bool sortAtRoot; public Vector3 originalPosition; public Vector3 originalScale;
        public SquashMotion(GameObject squash) {
            if (squash != null) { transform = squash.transform; body = squash.GetComponent<SpriteRenderer>(); sortingGroup = squash.GetComponent<SortingGroup>(); originalPosition = transform.localPosition; originalScale = transform.localScale; }
        }
        public void ResetPose() { if (transform != null) { transform.localPosition = originalPosition; transform.localScale = originalScale; } }
    }

    private CancellationTokenSource _squashCts;
    public GameObject leftSquash;
    public GameObject rightSquash;
    public float squashDuration;
    public float jumpArcHeight;
    public float squashSpacing;
    public float squashRadius;

    private Vector3 _leftPos;
    private Vector3 _rightPos;
    private Vector3 _landingPos;
    private bool _movingSquashes;
    private float _squashT;

    protected override void Awake()
    {
        base.Awake();
        if (squashDuration <= 0f) squashDuration = 0.65f;
        if (jumpArcHeight <= 0f) jumpArcHeight = 1.6f;
        if (squashSpacing <= 0f) squashSpacing = 1.1f;
        if (squashRadius <= 0f) squashRadius = 2.0f;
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
        _landingPos = transform.position;
        ResetSquashes();
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_movingSquashes)
        {
            _squashT = Mathf.Clamp01(_squashT + Time.deltaTime / Mathf.Max(0.1f, squashDuration));
            SetSquashPositions();
            ApplySquashPositions();
            if (_squashT >= 1f)
            {
                _movingSquashes = false;
                AnimSquashEnd();
            }
        }
    }

    protected override GameObject FireShot()
    {
        Bullet b = Shoot1();
        return b != null ? b.gameObject : null;
    }

    public virtual void AnimJumpEnd()
    {
        UpdateLandingPosition();
        SetSquashPositions();
        ApplySquashPositions();
    }

    public virtual void AnimJumpStart()
    {
        ResetSquashes();
        SetSquashesActive();
        _movingSquashes = true;
        _squashT = 0f;
    }

    public virtual void AnimSquashEnd()
    {
        SetSquashPositions();
        ApplySquashPositions();
        float rad = squashRadius > 0f ? squashRadius : 2.0f;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 220);
        if (board != null)
        {
            foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
            {
                if (z != null && z.theStatus != 1 && Vector2.Distance(z.transform.position, _landingPos) <= rad)
                    z.TakeDamage(0, dmg);
            }
        }
        GameAPP.PlaySound(14);
    }

    public virtual void AnimSquashStart()
    {
        _squashCts?.Cancel();
        _squashCts?.Dispose();
        _squashCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
        UpdateLandingPosition();
        SquashUpdate(true, _squashCts.Token);
    }

    public virtual void ApplySquashPositions()
    {
        if (leftSquash != null) leftSquash.transform.position = _leftPos;
        if (rightSquash != null) rightSquash.transform.position = _rightPos;
    }

    public virtual void CheckSquashTarget()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        var nz = Lawnf.GetNearestZombie(transform.position, thePlantRow, 8f);
        if (nz != null) _landingPos = nz.transform.position;
    }

    public virtual void HideSquashes()
    {
        if (leftSquash != null) leftSquash.SetActive(false);
        if (rightSquash != null) rightSquash.SetActive(false);
        ResetSquashes();
    }

    public virtual void LateUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_movingSquashes)
        {
            UpdateLandingPosition();
            SetSquashPositions();
            ApplySquashPositions();
        }
    }

    public virtual void ResetSquashes()
    {
        float sp = squashSpacing > 0f ? squashSpacing : 1.1f;
        _leftPos = transform.position + new Vector3(-sp * 0.5f, 0f, 0f);
        _rightPos = transform.position + new Vector3(sp * 0.5f, 0f, 0f);
        _squashT = 0f;
        _movingSquashes = false;
        if (leftSquash != null) leftSquash.transform.position = _leftPos;
        if (rightSquash != null) rightSquash.transform.position = _rightPos;
    }

    public virtual void ReturnUpdate()
    {
        _squashT = 0f;
        _movingSquashes = false;
        ResetSquashes();
        HideSquashes();
    }

    public virtual void SetSquashPositions()
    {
        float sp = squashSpacing > 0f ? squashSpacing : 1.1f;
        float arc = Mathf.Sin(_squashT * Mathf.PI) * (jumpArcHeight > 0f ? jumpArcHeight : 1.6f);
        Vector3 center = Vector3.Lerp(transform.position, _landingPos, _squashT) + Vector3.up * arc;
        _leftPos = center + new Vector3(-sp * 0.5f, 0f, 0f);
        _rightPos = center + new Vector3(sp * 0.5f, 0f, 0f);
    }

    public virtual void SetSquashesActive()
    {
        bool active = board != null && GameAPP.theGameStatus == 0 && FindNearestZombieInRange(8f, false) != null;
        if (leftSquash != null) leftSquash.SetActive(active);
        if (rightSquash != null) rightSquash.SetActive(active);
    }

    public virtual Bullet Shoot1()
    {
        if (board == null) return null;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(169, transform.position, thePlantRow);
        GameAPP.PlaySound(58, 0.5f, 1f);
        SetSquashesActive();
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 90);
        foreach (var z in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (z != null && Lawnf.InLandStatus(z) && Mathf.Abs(z.transform.position.x - transform.position.x) <= 5f)
                z.TakeDamage(0, dmg);
        }
        GameAPP.PlaySound(Random.Range(72, 74), 0.5f, 1f);
        return null;
    }

    public virtual void StopSquashMovement()
    {
        _movingSquashes = false;
        _squashT = 0f;
        ResetSquashes();
    }

    public virtual void UpdateLandingPosition()
    {
        CheckSquashTarget();
        if (leftSquash != null && leftSquash.TryGetComponent<SortingGroup>(out var sgL))
        {
            sgL.sortAtRoot = true;
            sgL.sortingLayerName = $"plant{thePlantRow}";
        }
    }

    private void OnDestroy()
    {
        _squashCts?.Cancel();
        _squashCts?.Dispose();
        _squashCts = null;
    }

    public virtual async void SquashUpdate(bool squashing, CancellationToken token)
    {
        float dur = Mathf.Max(0.2f, squashDuration);
        float elapsed = 0f;
        while (elapsed < dur && !token.IsCancellationRequested)
        {
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || this == null) return;
            elapsed += Time.deltaTime;
            _squashT = Mathf.Clamp01(elapsed / dur);
            UpdateLandingPosition();
            SetSquashPositions();
            ApplySquashPositions();
        }
    }
}
