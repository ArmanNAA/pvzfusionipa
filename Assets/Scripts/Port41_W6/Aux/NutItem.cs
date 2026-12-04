using UnityEngine.Rendering;
using UnityEngine;
using System.Collections;

public class NutItem : MonoBehaviour
{
    private float timer;
    private float speed = 6f;
    private bool hasLanded;

    public Transform mask;
    public Transform head;
    public Board board;
    public GameObject shockWave;
    public SpriteRenderer sprit;
    public int damage;

    protected virtual void Start()
    {
        if (board == null) board = Board.Instance;
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
        if (TryGetComponent<SortingGroup>(out var sg))
            sg.sortingLayerName = "particle5";
        transform.position = new Vector3(Lawnf.GetBoxXFromColumn(Lawnf.GetColumnFromX(transform.position.x)), Lawnf.GetBoxYFromRow(2), transform.position.z);
    }
    public virtual IEnumerator Explode()
    {
        yield return new WaitForSeconds(0.15f);
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null && Lawnf.InLandStatus(z) && Vector2.Distance(z.transform.position, transform.position) <= 3.5f)
                z.TakeDamage(10, Mathf.Max(500, damage));
        }
        Destroy(gameObject);
    }
    public virtual IEnumerator FinalExplode()
    {
        yield return new WaitForSeconds(0.25f);
        if (Board.Instance != null)
        {
            Lawnf.ZombieExplode(transform.position, 3.0f, damage > 0 ? damage * 2 : 1800, false, true);
        }
        Destroy(gameObject);
    }
    public virtual void HitLandEvent()
    {
        if (hasLanded) return;
        hasLanded = true;
        if (board != null)
        {
            for (int r = 0; r < Mathf.Max(1, board.roadNum); r++)
                new BoardAction(board).CreateFireLine(r, Mathf.Max(300, damage));
        }
        if (shockWave != null)
        {
            shockWave.SetActive(true);
            shockWave.transform.localScale = Vector3.one * 1.5f;
        }
        StartCoroutine(Explode());
    }
    public virtual IEnumerator Move(Transform targetTransform, Vector3 direction, float moveSpeed)
    {
        Transform tr = targetTransform != null ? targetTransform : transform;
        float t = 0.8f;
        float spd = moveSpeed > 0f ? moveSpeed : 6f;
        while (t > 0f && tr != null)
        {
            tr.position += direction.normalized * spd * Time.deltaTime;
            t -= Time.deltaTime;
            yield return null;
        }
    }

    public virtual void Move()
    {
        if (gameObject.activeInHierarchy) StartCoroutine(Move(transform, Vector3.right, speed));
    }

    public virtual void PlayEatSound()
    {
        GameAPP.PlaySound(8);
    }

    protected virtual void Awake()
    {
        if (shockWave != null) shockWave.SetActive(false);
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || hasLanded) return;
        timer += Time.deltaTime;
        transform.Translate(Vector3.down * (speed * Time.deltaTime), Space.World);
        if (timer >= 0.45f) HitLandEvent();
    }

    protected virtual void FixedUpdate()
    {
        if (GameAPP.theGameStatus == 0 && !hasLanded) timer += Time.fixedDeltaTime * 0.25f;
    }
}
