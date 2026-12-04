using UnityEngine;

public class JigsawPrize : MonoBehaviour {
    private bool activated;
 
    public virtual void Active()
    {
        if (activated) return;
        activated = true;
        if (transform.childCount > 0) transform.GetChild(0).gameObject.SetActive(false);
        if (transform.childCount > 1) transform.GetChild(1).gameObject.SetActive(true);
        GameAPP.PlaySound(30);
        if (JigsawManager.Instance != null)
        {
            JigsawManager.Instance.SwitchJigs();
            JigsawManager.Instance.GetRandomShape();
        }
        Destroy(gameObject, 0.5f);
    }
}
