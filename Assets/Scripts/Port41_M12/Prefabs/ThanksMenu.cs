using System.Collections.Generic;
using UnityEngine;

public class ThanksMenu : MonoBehaviour
{
    public List<Collider2D> collider2Ds = new List<Collider2D>();
    public CanvasGroup canvasGroup;
    public int uIType;
    public bool _interactable = true;

    private void Update()
    {
        if (!_interactable) return;
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            GameAPP.PlaySound(19);
            UIMgr.EnterMainMenu();
            Destroy(gameObject);
        }
    }
}
