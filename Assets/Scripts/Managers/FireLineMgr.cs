using UnityEngine;

public class FireLineMgr : MonoBehaviour
{
	private float fadeTime;

	public bool isMgr;

	private readonly Animator[] fireArray = new Animator[15];
	private Board owner;
	private int segmentCount;
	private int nextFade;

	private float speed = 15f;

	public int theFireRow = -1;

	private void Start()
	{
		owner = GetComponentInParent<Board>();
		segmentCount = Mathf.Min(fireArray.Length, transform.childCount);
		for (int i = 0; i < segmentCount; i++)
			fireArray[i] = transform.GetChild(i).GetComponent<Animator>();
	}

	private void Update()
	{
		fadeTime += speed * Time.deltaTime;
		if (fadeTime > speed * 0.4f)
		{
			int due = (int)(fadeTime - speed * 0.4f);
			while (nextFade < segmentCount && nextFade <= due)
			{
				Animator segment = fireArray[nextFade++];
				if (segment != null) segment.SetTrigger("fade");
			}
		}
		if (fadeTime > speed * 2f && isMgr)
		{
			Die();
		}
	}

	private void Die()
	{
		Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		var lines = owner != null ? owner.fireLineArray : null;
		if (isMgr && lines != null && theFireRow >= 0 && theFireRow < lines.Length && lines[theFireRow] == gameObject)
			lines[theFireRow] = null;
	}
}
