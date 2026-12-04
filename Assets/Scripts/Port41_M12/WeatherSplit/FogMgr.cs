using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class FogMgr : MonoBehaviour
{
    public readonly List<FogBlock> fogs = new List<FogBlock>();

    public static FogMgr Instance;
    public float appearTime;

    public Board Board { get; private set; }
    private float restingX;

    private void Awake()
    {
        Instance = this;
        Board = GetComponentInParent<Board>();
        restingX = transform.position.x;
        GetComponentsInChildren(true, fogs);
    }

    public void Bind(Board board) => Board = board;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    public static void Blown(float duration = 30f) => EvolutionFogSystem.ClearFogTemporarily(duration);

    public IEnumerator MoveObject(Vector3 endPos, float speed)
    {
        Vector3 startPos = transform.position;
        float dist = Vector3.Distance(startPos, endPos);
        float moveTime = speed > 0.001f ? dist / speed : 0.25f;
        float elapsed = 0f;
        while (elapsed < moveTime)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, endPos, Mathf.Clamp01(elapsed / moveTime));
            yield return null;
        }
        transform.position = endPos;
    }

    private void Update()
    {
        if (Board == null || Board != global::Board.Instance || GameAPP.theGameStatus != 0) return;
        if (appearTime > 0f) appearTime = Mathf.Max(0f, appearTime - Time.deltaTime);
        bool blown = appearTime > 0f || EvolutionFogSystem.RemainingClearSeconds > 0f;
        Vector3 p = transform.position;
        p.x = Mathf.MoveTowards(p.x, restingX + (blown ? 10f : 0f), Time.deltaTime * 2f);
        transform.position = p;
    }
}
