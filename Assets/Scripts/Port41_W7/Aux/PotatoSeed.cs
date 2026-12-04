using System.Collections;
using UnityEngine;

public class PotatoSeed : MonoBehaviour
{
    private float Vx;
    private float Vy;
    private float detaVy = -9.8f;
    public Board board;
    public int theRow;
    public int theColumn;

    protected virtual IEnumerator Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
        Vector3 dest = new Vector3(Lawnf.GetBoxXFromColumn(theColumn), Lawnf.GetBoxYFromRow(theRow), 0f);
        Vector2 v = Lawnf.CalculateProjectileWithSpeed(transform.position, dest, 6f);
        Vx = v.x; Vy = v.y;
        yield return new WaitForSeconds(0.55f);
        var planted = board?.createPlant.SetPlant(theColumn, theRow, (int)MixData.PlantType.PotatoMine, isFreeSet: true);
        if (planted != null && planted.TryGetComponent(out PotatoMine mine)) mine.SetAttributeCountdown(0.5f);
        Destroy(gameObject);
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        Vy += detaVy * Time.deltaTime;
        transform.position += new Vector3(Vx * Time.deltaTime, Vy * Time.deltaTime, 0f);
    }
}
