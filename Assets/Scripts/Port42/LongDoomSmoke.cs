using System.Collections.Generic;
using UnityEngine;

internal sealed class LongDoomSmoke : MonoBehaviour
{
	private struct Puff
	{
		public Transform transform;
		public SpriteRenderer renderer;
		public float age;
		public float phase;
	}

	private static Sprite cloud;
	private static Sprite[] nativeClouds;

	private readonly List<Puff> puffs = new List<Puff>();
	private Transform anchor;
	internal float WorldHeight = 0.8f;
	internal float Spread = 0.3f;
	internal float PuffScale = 1f;
	internal float RiseDistance = 0.85f;
	internal int Order = 50;

	internal static LongDoomSmoke Attach(Transform parent, Transform anchor, float spread)
	{
		GameObject go = new GameObject("RisingDoomSmoke");
		go.transform.SetParent(parent, false);
		LongDoomSmoke smoke = go.AddComponent<LongDoomSmoke>();
		smoke.anchor = anchor;
		smoke.Spread = spread;
		return smoke;
	}

	private void Start()
	{
		if (nativeClouds == null)
		{
			List<Sprite> loaded = new List<Sprite>();
			Sprite[] all = Resources.LoadAll<Sprite>("plants/caltrop/longdoomcaltrop");
			for (int i = 0; i < all.Length; i++)
			{
				Sprite s = all[i];
				if (s != null && int.TryParse(s.name, out int idx) && idx >= 1 && idx <= 5)
					loaded.Add(s);
			}
			nativeClouds = loaded.ToArray();
		}

		if (cloud == null)
		{
			Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
			tex.wrapMode = TextureWrapMode.Clamp;
			for (int y = 0; y < 32; y++)
			{
				float dy = (y - 15.5f) / 15.5f;
				for (int x = 0; x < 32; x++)
				{
					float dx = (x - 15.5f) / 15.5f;
					float dist = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
					float smooth = 1f - (3f * dist * dist - 2f * dist * dist * dist);
					tex.SetPixel(x, y, new Color(1f, 1f, 1f, smooth * 0.55f));
				}
			}
			tex.Apply();
			cloud = Sprite.Create(tex, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 32f);
		}

		for (int i = 0; i < 9; i++)
		{
			GameObject go = new GameObject("SmokePuff");
			go.transform.SetParent(transform, false);
			SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
			sr.sprite = nativeClouds.Length > 0 ? nativeClouds[i % nativeClouds.Length] : cloud;
			sr.sortingLayerName = "up1";
			sr.sortingOrder = Order;
			puffs.Add(new Puff
			{
				transform = go.transform,
				renderer = sr,
				age = (float)i / 9f * 2.3f,
				phase = i * 2.39996f
			});
		}
	}

	private void LateUpdate()
	{
		if (anchor == null) return;

		float dt = GameAPP.theGameStatus == 0 ? Time.deltaTime : 0f;
		for (int i = 0; i < puffs.Count; i++)
		{
			Puff puff = puffs[i];
			float age = Mathf.Repeat(puff.age + dt, 2.3f);
			float t = age / 2.3f;
			Vector3 pos = anchor.position;
			float x = pos.x + Mathf.Sin(t + t + puff.phase) * t * 0.12f + Mathf.Sin(puff.phase) * Spread;
			float y = pos.y + WorldHeight + t * RiseDistance;

			puff.transform.position = new Vector3(x, y, pos.z);
			puff.transform.rotation = Quaternion.identity;

			float targetWorldSize = (t * 0.38f + 0.32f) * PuffScale;
			float spriteWidth = puff.renderer.sprite != null ? puff.renderer.sprite.bounds.size.x : 1f;
			float denom = Mathf.Max(0.1f, spriteWidth);
			Vector3 lossy = transform.lossyScale;
			float sx = lossy.x != 0f ? targetWorldSize / denom / lossy.x : 1f;
			float sy = lossy.y != 0f ? targetWorldSize / denom / lossy.y : 1f;
			puff.transform.localScale = new Vector3(sx, sy, 1f);

			float alphaWave = Mathf.Sin(t * Mathf.PI);
			if (nativeClouds != null && nativeClouds.Length > 0)
			{
				puff.renderer.color = new Color(1f, 1f, 1f, alphaWave * 0.62f);
			}
			else
			{
				puff.renderer.color = new Color(0.25f + t * 0.15f, 0.22f + t * 0.15f, 0.27f + t * 0.15f, alphaWave * 0.55f);
			}

			puff.age = age;
			puffs[i] = puff;
		}
	}
}
