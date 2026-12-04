using UnityEngine;

public class JackboxBomb : MonoBehaviour
{
    public int theRow;
    public int damageToPlant;
    public int damage;
    public Vector3 v;
    public bool isMindConrolled;
    public Board board;

    protected virtual void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        v.y -= 9.8f * Time.deltaTime;
        transform.position += v * Time.deltaTime;
        float gy = Mouse.Instance != null ? Mouse.Instance.GetLandY(transform.position.x, theRow) : -2f;
        if (transform.position.y <= gy)
        {
            Lawnf.ZombieExplode(transform.position, 2.2f, isMindConrolled ? Mathf.Max(300, damage) : Mathf.Max(150, damageToPlant), !isMindConrolled, isMindConrolled);
            Destroy(gameObject);
        }
    }
}
