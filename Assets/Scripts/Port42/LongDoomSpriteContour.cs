using System.Collections.Generic;
using UnityEngine;

internal sealed class LongDoomSpriteContour
{
	private static readonly Dictionary<Sprite, LongDoomSpriteContour> cache = new Dictionary<Sprite, LongDoomSpriteContour>();
	private static readonly Dictionary<Texture2D, Color32[]> pixels = new Dictionary<Texture2D, Color32[]>();

	private readonly float[] top;
	private readonly float[] bottomEdge;

	internal readonly Rect root;
	internal readonly Vector2 tip;

	private LongDoomSpriteContour(Sprite sprite)
	{
		Texture2D tex = sprite.texture;
		Rect rect = sprite.textureRect;
		int w = Mathf.RoundToInt(rect.width);
		int h = Mathf.RoundToInt(rect.height);
		int x0 = Mathf.RoundToInt(rect.x);
		int y0 = Mathf.RoundToInt(rect.y);

		top = new float[w];
		bottomEdge = new float[w];

		if (!pixels.TryGetValue(tex, out Color32[] data))
		{
			RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.Default);
			RenderTexture prev = RenderTexture.active;
			Texture2D readable = null;
			try
			{
				Graphics.Blit(tex, rt);
				RenderTexture.active = rt;
				readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
				readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0, false);
				readable.Apply();
				data = readable.GetPixels32();
				pixels[tex] = data;
			}
			finally
			{
				RenderTexture.active = prev;
				RenderTexture.ReleaseTemporary(rt);
				if (readable != null)
					Object.Destroy(readable);
			}
		}

		int texWidth = tex.width;
		for (int col = 0; col < w; col++)
		{
			for (int row = h - 1; row >= 0; row--)
			{
				int idx = (y0 + row) * texWidth + (x0 + col);
				if (data[idx].a >= 100)
				{
					top[col] = (row + 0.5f) / h;
					break;
				}
			}
		}

		for (int col = 0; col < w; col++)
		{
			for (int row = 0; row < h; row++)
			{
				int idx = (y0 + row) * texWidth + (x0 + col);
				if (data[idx].a >= 100)
				{
					bottomEdge[col] = (row + 0.5f) / h;
					break;
				}
			}
		}

		int firstOpaqueRow = h;
		for (int row = 0; row < h; row++)
		{
			bool found = false;
			for (int col = 0; col < w; col++)
			{
				int idx = (y0 + row) * texWidth + (x0 + col);
				if (data[idx].a >= 100)
				{
					found = true;
					break;
				}
			}
			if (found)
			{
				firstOpaqueRow = row;
				break;
			}
		}

		int bandHeight = Mathf.Max(2, Mathf.RoundToInt(h * 0.2f));
		int endRow = Mathf.Min(h - 1, firstOpaqueRow + bandHeight);
		int minCol = w;
		int maxCol = 0;
		for (int row = firstOpaqueRow; row <= endRow; row++)
		{
			for (int col = 0; col < w; col++)
			{
				int idx = (y0 + row) * texWidth + (x0 + col);
				if (data[idx].a >= 100)
				{
					if (col < minCol) minCol = col;
					if (col > maxCol) maxCol = col;
				}
			}
		}

		if (firstOpaqueRow < h && minCol <= maxCol)
		{
			root = new Rect(
				(float)minCol / w,
				(float)firstOpaqueRow / h,
				(float)(maxCol - minCol + 1) / w,
				0.2f);
		}
		else
		{
			root = new Rect(0.1f, 0f, 0.8f, 0.2f);
		}

		float maxTop = 0f;
		for (int col = 0; col < w; col++)
		{
			if (top[col] > maxTop) maxTop = top[col];
		}

		float tipYThreshold = maxTop - 0.06f;
		int startRow = Mathf.Clamp(Mathf.FloorToInt(tipYThreshold * h), 0, h - 1);
		double sumX = 0.0;
		double sumY = 0.0;
		int count = 0;
		for (int row = startRow; row < h; row++)
		{
			for (int col = 0; col < w; col++)
			{
				int idx = (y0 + row) * texWidth + (x0 + col);
				if (data[idx].a >= 100)
				{
					sumX += (col + 0.5f) / w;
					sumY += (row + 0.5f) / h;
					count++;
				}
			}
		}

		tip = count > 0
			? new Vector2((float)(sumX / count), (float)(sumY / count))
			: new Vector2(0.5f, 1f);
	}

	internal float Top(float u)
	{
		if (top == null || top.Length == 0) return 0f;
		int index = Mathf.Clamp(Mathf.RoundToInt((top.Length - 1) * u), 0, top.Length - 1);
		return top[index];
	}

	internal float Bottom(float u)
	{
		if (bottomEdge == null || bottomEdge.Length == 0) return 0f;
		int index = Mathf.Clamp(Mathf.RoundToInt((bottomEdge.Length - 1) * u), 0, bottomEdge.Length - 1);
		return bottomEdge[index];
	}

	internal static LongDoomSpriteContour For(Sprite sprite)
	{
		if (cache.TryGetValue(sprite, out LongDoomSpriteContour contour))
			return contour;
		contour = new LongDoomSpriteContour(sprite);
		cache.Add(sprite, contour);
		return contour;
	}
}
