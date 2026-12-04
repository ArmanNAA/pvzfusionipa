using System.Collections;
using UnityEngine;

public class FireLine : MonoBehaviour
{
    private const float FadeClipLength = 0.5666667f;
    private const float FadeTravelSpeed = 15f;
    private Animator[] segments;
    private Coroutine fading;
    private float elapsed;
    private int nextFade;
    private Board owner;

    public int theFireRow;
    public bool auto = true;

    protected virtual void Start()
    {
        if (segments == null) InitFireLine();
    }

    public virtual void Die() => gameObject.SetActive(false);

    public void Fade()
    {
        if (!gameObject.activeInHierarchy || fading != null) return;
        if (segments == null) InitFireLine();
        fading = StartCoroutine(Fading());
    }

    private IEnumerator Fading()
    {
        var interval = new WaitForSeconds(1f / FadeTravelSpeed);
        foreach (Animator segment in segments)
        {
            if (segment != null) segment.SetBool("fade", true);
            yield return interval;
        }
        yield return new WaitForSeconds(FadeClipLength);
        fading = null;
        Die();
    }

    public virtual void InitFireLine()
    {
        if (fading != null)
        {
            StopCoroutine(fading);
            fading = null;
        }

        gameObject.SetActive(true);
        elapsed = 0f;
        nextFade = 0;
        owner = GetComponentInParent<Board>();
        if (segments == null) segments = new Animator[transform.childCount];
        for (int i = 0; i < segments.Length; i++)
        {
            Transform child = transform.GetChild(i);
            if (owner != null && owner.boardTag.isRoof && Mouse.Instance != null)
            {
                Vector3 position = child.position;
                position.y = Mouse.Instance.GetLandY(position.x, theFireRow) + .5f;
                child.position = position;
            }
            child.gameObject.SetActive(true);
            if (child.TryGetComponent<Animator>(out var segment))
            {
                segments[i] = segment;
                segment.SetBool("fade", false);
                segment.Play("idle", 0, 0f);
                // The final fade key has a null sprite; resample idle when a pooled line reopens.
                segment.Update(0f);
            }
        }
    }

    protected virtual void FixedUpdate()
    {
        if (!auto || fading != null || GameAPP.theGameStatus != 0) return;
        elapsed += Time.fixedDeltaTime;
        if (elapsed > .4f && segments != null)
        {
            int due = (int)((elapsed - .4f) * FadeTravelSpeed);
            while (nextFade < segments.Length && nextFade <= due)
            {
                var segment = segments[nextFade++];
                if (segment != null) segment.SetBool("fade", true);
            }
        }
        if (elapsed > 4f) Die();
    }

    private void OnDestroy()
    {
        if (owner != null && theFireRow >= 0 && theFireRow < owner.fireLineArray.Length &&
            owner.fireLineArray[theFireRow] == gameObject)
            owner.fireLineArray[theFireRow] = null;
    }
}
