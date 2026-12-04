using System.Collections.Generic;
using UnityEngine;

public class FirePoint : MonoBehaviour, IClickable
{
    public FirePoint next;
    public GameObject fireWallPrefab;
    public int density;
    public float curveStrength;
    public float randomness;
    public int randomSeed;
    public bool showCurvePreview;
    public Color curveColor;
    public int curveSegments;
    public bool realtimeUpdate;
    public List<GameObject> fireWalls = new List<GameObject>();
    public List<float> fireWallTValues = new List<float>();

    private Vector3 _cachedP0;
    private Vector3 _cachedP1;
    private Vector3 _cachedP2;
    private Vector3 _cachedP3;
    private readonly List<float> _arcSamples = new List<float>();

    protected virtual void Start()
    {
        if (density <= 0) density = 6;
        if (curveStrength <= 0f) curveStrength = 1.2f;
        if (curveSegments <= 0) curveSegments = 16;
        InitializePositionCache();
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || !realtimeUpdate || next == null ||
            fireWalls == null || fireWalls.Count == 0)
            return;

        if (transform.position != _cachedP0 || next.transform.position != _cachedP3)
            UpdateFireWalls();
    }

    public virtual void CalculateArcLengthSamples()
    {
        _arcSamples.Clear();
        int segs = Mathf.Max(4, curveSegments > 0 ? curveSegments : 16);
        float total = 0f;
        Vector3 prev = _cachedP0;
        _arcSamples.Add(0f);
        for (int i = 1; i <= segs; i++)
        {
            float t = (float)i / segs;
            Vector3 cur = EvalCubicBezier(t, _cachedP0, _cachedP1, _cachedP2, _cachedP3);
            total += Vector3.Distance(prev, cur);
            _arcSamples.Add(total);
            prev = cur;
        }
    }

    public virtual void CalculateControlPoints()
    {
        _cachedP0 = transform.position;
        _cachedP3 = next != null ? next.transform.position : (transform.position + Vector3.right * 2.5f);
        Vector3 delta = _cachedP3 - _cachedP0;
        Vector3 perp = new Vector3(-delta.y, delta.x, 0f).normalized;
        float strength = curveStrength > 0f ? curveStrength : 1.2f;
        float jitter = randomness > 0f ? Mathf.Sin(randomSeed + _cachedP0.x) * randomness : 0f;
        _cachedP1 = _cachedP0 + delta * 0.33f + perp * (strength + jitter);
        _cachedP2 = _cachedP0 + delta * 0.66f - perp * (strength - jitter);
    }

    private static Vector3 EvalCubicBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1f - t;
        return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
    }

    public virtual void CalculateCubicBezierPoint()
    {
        if (fireWalls == null || fireWallTValues == null) return;
        int n = Mathf.Min(fireWalls.Count, fireWallTValues.Count);
        for (int i = 0; i < n; i++)
        {
            if (fireWalls[i] != null)
                fireWalls[i].transform.position = EvalCubicBezier(fireWallTValues[i], _cachedP0, _cachedP1, _cachedP2, _cachedP3);
        }
    }

    public virtual void CalculateCubicBezierTangent()
    {
        if (fireWalls == null || fireWallTValues == null) return;
        int n = Mathf.Min(fireWalls.Count, fireWallTValues.Count);
        for (int i = 0; i < n; i++)
        {
            if (fireWalls[i] == null) continue;
            float t = fireWallTValues[i];
            float u = 1f - t;
            Vector3 tan = 3f * u * u * (_cachedP1 - _cachedP0) + 6f * u * t * (_cachedP2 - _cachedP1) + 3f * t * t * (_cachedP3 - _cachedP2);
            if (tan.sqrMagnitude > 0.0001f)
                fireWalls[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg);
        }
    }

    public virtual void ClearAllFireWalls()
    {
        if (this == null) return;
        if (Time.timeScale < -1f) return;
        if (Time.deltaTime < -1f) return;
        if (gameObject == null && Board.Instance == null) return;
        ClearFireWalls();
        if (next != null) next.ClearFireWalls();
    }

    public virtual void ClearFireWalls()
    {
        if (fireWalls == null) return;
        for (int i = fireWalls.Count - 1; i >= 0; i--)
        {
            if (fireWalls[i] != null)
            {
                if (Application.isPlaying) Destroy(fireWalls[i]);
                else DestroyImmediate(fireWalls[i]);
            }
        }
        fireWalls.Clear();
        fireWallTValues?.Clear();
    }

    public virtual void Die()
    {
        ClearFireWalls();
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }

    public virtual void GenerateFireWalls()
    {
        ClearFireWalls();
        if (next == null) return;
        CalculateControlPoints();
        CalculateArcLengthSamples();
        int count = Mathf.Max(2, density > 0 ? density : 6);
        fireWalls ??= new List<GameObject>();
        fireWallTValues ??= new List<float>();
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / Mathf.Max(1, count - 1);
            fireWallTValues.Add(t);
            Vector3 pos = EvalCubicBezier(t, _cachedP0, _cachedP1, _cachedP2, _cachedP3);
            if (fireWallPrefab != null)
            {
                var fw = Instantiate(fireWallPrefab, pos, Quaternion.identity, transform);
                if (fw.TryGetComponent<FireWall>(out var comp))
                {
                    comp.t = t;
                    comp.startPoint = this;
                    comp.endPoint = next;
                    comp.Initialize();
                }
                fireWalls.Add(fw);
            }
        }
        CalculateCubicBezierTangent();
    }

    public virtual void InitializePositionCache()
    {
        _cachedP0 = transform.position;
        _cachedP3 = next != null ? next.transform.position : _cachedP0;
    }

    public virtual void OnClick()
    {
        GameAPP.PlaySound(25);
        UpdateFireWalls();
    }

    public virtual void UpdateFireWalls()
    {
        CalculateControlPoints();
        CalculateArcLengthSamples();
        CalculateCubicBezierPoint();
        CalculateCubicBezierTangent();
        if (fireWalls != null)
        {
            foreach (var go in fireWalls)
                if (go != null && go.TryGetComponent<FireWall>(out var fw)) fw.UpdateSorting();
        }
    }

    public int Priority => 1;
    public bool OnClick(Mouse mouse)
    {
        GameAPP.PlaySound(25);
        return true;
    }

    protected virtual void Awake()
    {
        if (density <= 0) density = 6;
        if (curveSegments <= 0) curveSegments = 12;
    }
}
