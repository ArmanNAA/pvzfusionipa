using System.Collections;
using TMPro;
using UnityEngine;

public class ZumaPrize : PrizeMgr
{
    private bool zumaClicked;
    private bool zumaLand;
    private Vector3 zumaStartPos;

    public bool fake;

    private IEnumerator AnimateZumaReward()
    {
        Vector3 p0 = transform.localPosition;
        Vector3 s0 = transform.localScale;
        Vector3 p1 = new Vector3(10f, -3f, p0.z);
        Vector3 s1 = Vector3.one * 0.5f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 1.2f;
            transform.localPosition = Vector3.Lerp(p0, p1, Mathf.Clamp01(t));
            transform.localScale = Vector3.Lerp(s0, s1, Mathf.Clamp01(t));
            yield return null;
        }
        GoBack();
    }

    protected virtual void Click(Vector2 screenPosition)
    {
        var camera = Camera.main;
        if (zumaClicked || camera == null) return;
        RaycastHit2D[] hits = Physics2D.RaycastAll(camera.ScreenToWorldPoint(screenPosition), Vector2.zero);
        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject == gameObject)
            {
                zumaClicked = true;
                zumaLand = true;
                GameAPP.PlaySound(84);
                if (GameAPP.music != null) GameAPP.music.Stop();
                if (GameAPP.musicDrum != null) GameAPP.musicDrum.Stop();
                if (transform.childCount > 1) transform.GetChild(1).gameObject.SetActive(true);
                StartCoroutine(AnimateZumaReward());
                break;
            }
        }
    }

    public new void GoBack()
    {
        if (SaveInfo.Instance != null) SaveInfo.Instance.SavePlayerData();
        if (GameAPP.board != null) Destroy(GameAPP.board);
        UIMgr.EnterMainMenu();
        Destroy(gameObject);
    }

    protected virtual void Update()
    {
        if (!zumaLand)
        {
            transform.Translate(Vector3.down * (Time.deltaTime * 1.5f));
            if (zumaStartPos == Vector3.zero) zumaStartPos = transform.position;
            if (transform.position.y < zumaStartPos.y - 0.5f) zumaLand = true;
        }
        if (zumaClicked) return;
        int touchCount = M16WorldPointer.TouchCount;
        for (int i = 0; i < touchCount && !zumaClicked; i++)
        {
            var touch = M16WorldPointer.GetTouch(i);
            if (touch.phase == TouchPhase.Began)
                Click(touch.position);
        }
        if (M16WorldPointer.TryGetMouseDown(out var mousePosition))
            Click(mousePosition);
    }
}
