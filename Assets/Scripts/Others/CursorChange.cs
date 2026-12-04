using UnityEngine;

public class CursorChange : MonoBehaviour
{
	private static Texture2D curDefault;

	private static Texture2D curClick;

	public static void SetDefaultCursor()
	{
#if UNITY_IOS && !UNITY_EDITOR
		return;
#else
		curDefault = Resources.Load<Texture2D>("image/CursorDefault");
		Cursor.SetCursor(curDefault, Vector2.zero, CursorMode.Auto);
#endif
	}

	public static void SetClickCursor()
	{
#if UNITY_IOS && !UNITY_EDITOR
		return;
#else
		curClick = Resources.Load<Texture2D>("image/CursorClick");
		Cursor.SetCursor(curClick, new Vector2(5f, 0f), CursorMode.Auto);
#endif
	}
}
