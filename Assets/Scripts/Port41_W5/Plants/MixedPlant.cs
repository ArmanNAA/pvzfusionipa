using System.Collections.Generic;
using UnityEngine;

public class MixedPlant : Plant
{
    protected override void Awake()
    {
        base.Awake();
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
        CreateAnim(board, thePlantColumn, thePlantRow, (MixData.PlantType)thePlantType);
    }

    public override void TakeDamage(int damage) { }

    public override void Crashed() { }

    public void CreateAnim(Board targetBoard, int col, int row, MixData.PlantType pt)
    {
        if (GameAPP.theGameStatus != 0 || CreatePlant.Instance == null) return;
        var preview = CreatePlant.Instance.CreatePlantPreview(pt);
        if (preview != null)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            preview.transform.position = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.8f;
            preview.transform.localScale = Vector3.one * 0.8f;
            Destroy(preview, 1.0f);
        }
    }
    public virtual void CreateAnim()
    {
        if (GameAPP.theGameStatus != 0) return;
        CreateAnim(board, thePlantColumn, thePlantRow, (MixData.PlantType)thePlantType);
    }
    public System.Collections.IEnumerator FusionAnimation(System.Collections.Generic.List<GameObject> materials, Vector2 centerPos, MixData.PlantType resultPlant, Board targetBoard, int column, int row)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            if (materials != null)
            {
                foreach (var m in materials)
                    if (m != null) m.transform.position = Vector3.Lerp(m.transform.position, centerPos, Time.deltaTime * 10f);
            }
            yield return null;
        }
        if (materials != null)
        {
            foreach (var m in materials)
                if (m != null) Object.Destroy(m);
        }
        if (targetBoard != null && targetBoard.createPlant != null)
        {
            ParticleManager.Instance?.SetParticle(11, centerPos, Mathf.Clamp(row, 0, 11));
            targetBoard.createPlant.SetPlant(column, row, (int)resultPlant, isFreeSet: true);
        }
    }
}
