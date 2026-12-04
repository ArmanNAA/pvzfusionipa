using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public class BigSword : MonoBehaviour
{
    public Vector2 targetPosition;
    public bool land;
    public Plant plant;
    public Action<Vector2> onLand;
    private float moveSpeed = 20f;
    private float existTimer;
    private SpriteRenderer swordRenderer;

    protected virtual void Awake()
    {
        if (transform.childCount > 0)
            swordRenderer = transform.GetChild(0).GetComponent<SpriteRenderer>();
    }

    protected virtual void Start()
    {
        AttackZombies();
    }

    public virtual void AttackZombies()
    {
        var targets = new List<Zombie>();
        foreach (var zombie in Lawnf.GetAllZombies(plant != null ? plant.board : Board.Instance))
        {
            if (zombie != null && !zombie.isMindControlled)
                targets.Add(zombie);
        }

        if (targets.Count > 0)
        {
            var zombie = targets[Random.Range(0, targets.Count)];
            targetPosition = zombie.transform.position;
        }
        else if (plant != null)
        {
            targetPosition = (Vector2)plant.transform.position + new Vector2(Random.Range(-6f, 6f), Random.Range(-3f, 3f));
        }
        else
        {
            targetPosition = new Vector2(transform.position.x, 0f);
        }
        targetPosition += new Vector2(Random.Range(-2f, 2f), Random.Range(-1f, 1f));

        if (TryGetComponent<SortingGroup>(out var sorting))
        {
            int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(targetPosition.y) : (plant != null ? plant.thePlantRow : 0);
            sorting.sortingLayerName = $"bullet{row}";
        }
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (!land)
        {
            Vector2 delta = targetPosition - (Vector2)transform.position;
            transform.position += (Vector3)(delta.normalized * (moveSpeed * Time.deltaTime));
            moveSpeed -= Physics2D.gravity.y * Time.deltaTime;
            transform.rotation = Lawnf.GetRotateFromSpeed(delta);
            if (transform.position.y <= targetPosition.y)
            {
                land = true;
                onLand?.Invoke(transform.position);
                if (transform.childCount > 1)
                {
                    var dirt = transform.GetChild(1);
                    dirt.gameObject.SetActive(true);
                    dirt.rotation = Quaternion.identity;
                }
                StartCoroutine(Enumerator());
            }
        }
        existTimer += Time.deltaTime;
        if (existTimer > 10f) Destroy(gameObject);
    }

    public virtual IEnumerator Enumerator()
    {
        yield return new WaitForSeconds(1f);
        float timer = 0.5f;
        while (timer > 0f)
        {
            if (GameAPP.theGameStatus == 0)
            {
                timer -= Time.deltaTime;
                if (swordRenderer != null)
                    swordRenderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer * 2f));
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
