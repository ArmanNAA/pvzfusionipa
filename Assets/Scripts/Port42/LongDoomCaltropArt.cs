using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
internal sealed class LongDoomCaltropArt : MonoBehaviour
{
	private sealed class BodyLayer
	{
		public SpriteRenderer source;
		public Mesh mesh;
		public MeshRenderer renderer;
		public Material material;
		public LongDoomSpriteContour contour;
		public Rect uv;
		public float width;
		public float height;
		public float centerX;
		public float bottomY;
		public float z;
		public float phase;
		public float extraBob;
		public Vector3[] vertices;
		public Vector2[] uvs;
		public Color[] colors;
		public int[] triangles;
	}

	private struct HornPose
	{
		public Transform art;
		public Transform root;
		public Vector3 position;
		public Vector3 scale;
		public Vector3 rootPosition;
		public Vector3 rootScale;
	}

	private LongDoomCaltrop plant;
	private readonly List<BodyLayer> bodies = new List<BodyLayer>();
	private readonly List<Transform> horns = new List<Transform>();
	private readonly List<HornPose> originalHornArt = new List<HornPose>();
	private readonly List<Transform> addedHorns = new List<Transform>();
	private readonly List<Vector3> addedScales = new List<Vector3>();
	private float stabTime = 1f;
	private float originalWidth;
	private float renderedWidth;
	private float sourceWidth;
	private float sourceHeight;
	private float motionTime;
	private LongDoomSmoke smoke;
	private BodyLayer front;
	private readonly float[] columns = new float[101];

	internal void Stab()
	{
		stabTime = 0f;
	}

	internal void Initialize(LongDoomCaltrop owner)
	{
		plant = owner;
		if (plant == null) return;

		Vector3 groundPos = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
		Bounds overall = new Bounds(groundPos, Vector3.one * 0.5f);

		SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
		foreach (SpriteRenderer sr in renderers)
		{
			if (sr == null || sr.name == "Shadow") continue;
			overall.Encapsulate(sr.bounds);

			string parentName = sr.transform.parent != null ? sr.transform.parent.name : null;
			if (parentName != "Caltrop_body" && parentName != "Caltrop_body2") continue;
			if (sr.sprite == null) continue;

			Rect tr = sr.sprite.textureRect;
			Texture2D tex = sr.sprite.texture;
			float tw = Mathf.Max(1f, tex != null ? tex.width : 1);
			float th = Mathf.Max(1f, tex != null ? tex.height : 1);

			BodyLayer layer = new BodyLayer
			{
				source = sr,
				width = sr.bounds.size.x,
				height = sr.bounds.size.y,
				phase = parentName == "Caltrop_body2" ? 0.35f : 0f,
				contour = LongDoomSpriteContour.For(sr.sprite),
				uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th)
			};

			GameObject meshGo = new GameObject("Continuous_" + parentName);
			meshGo.layer = gameObject.layer;
			meshGo.transform.SetParent(transform, false);

			layer.mesh = new Mesh();
			layer.mesh.MarkDynamic();
			meshGo.AddComponent<MeshFilter>().sharedMesh = layer.mesh;
			layer.renderer = meshGo.AddComponent<MeshRenderer>();

			Shader shader = Shader.Find("Sprites/Default");
			layer.material = new Material(shader);
			layer.material.mainTexture = tex;
			layer.renderer.sharedMaterial = layer.material;
			layer.renderer.sortingLayerID = sr.sortingLayerID;
			layer.renderer.sortingOrder = sr.sortingOrder;
			sr.enabled = false;

			bodies.Add(layer);
			if (front == null || layer.renderer.sortingOrder > front.renderer.sortingOrder)
				front = layer;
		}

		float overallWidth = overall.size.x;
		if (overallWidth > originalWidth) originalWidth = overallWidth;
		renderedWidth = originalWidth;

		if (front != null)
		{
			sourceWidth = front.width;
			sourceHeight = front.height;
		}

		Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
		foreach (Transform t in allTransforms)
		{
			if (t == null || !t.name.StartsWith("Caltrop_horn", StringComparison.Ordinal))
				continue;

			horns.Add(t);
			SpriteRenderer[] childSprites = t.GetComponentsInChildren<SpriteRenderer>(true);
			foreach (SpriteRenderer sr in childSprites)
			{
				if (sr == null) continue;
				sr.sortingOrder += 30;
				sr.flipX = false;
				sr.flipY = false;
				originalHornArt.Add(new HornPose
				{
					art = sr.transform,
					root = t,
					position = sr.transform.localPosition,
					scale = sr.transform.localScale,
					rootPosition = t.localPosition,
					rootScale = t.localScale
				});
			}
		}

		if (horns.Count > 0)
		{
			for (int i = 0; i < 8; i++)
			{
				Transform template = horns[i % horns.Count];
				Transform clone = Instantiate(template, transform);
				clone.name = "NewSideSpike" + i;
				addedHorns.Add(clone);

				Vector3 cLossy = clone.lossyScale;
				Vector3 pLossy = transform.lossyScale;
				addedScales.Add(new Vector3(
					pLossy.x != 0f ? cLossy.x / pLossy.x : 1f,
					pLossy.y != 0f ? cLossy.y / pLossy.y : 1f,
					pLossy.z != 0f ? cLossy.z / pLossy.z : 1f));

				SpriteRenderer[] cloneSprites = clone.GetComponentsInChildren<SpriteRenderer>(true);
				foreach (SpriteRenderer csr in cloneSprites)
				{
					if (csr != null) csr.sortingOrder = i + 10;
				}
				clone.gameObject.SetActive(false);
			}
		}

		smoke = LongDoomSmoke.Attach(transform, plant.shadow != null ? plant.shadow.transform : plant.transform, 0.75f);
		float anchorY = plant.shadow != null ? plant.shadow.transform.position.y : plant.transform.position.y;
		smoke.WorldHeight = overall.max.y - anchorY - 0.1f;
		smoke.PuffScale = LongDoomCaltrop.InitialSizeMultiplier;

		ApplyWidth();
	}

	private void LateUpdate()
	{
		if (plant == null || plant.isAshy || plant.thePlantHealth <= 0) return;

		if (GameAPP.theGameStatus == 0 && plant.IsPlantActive())
		{
			motionTime += Time.deltaTime;
			stabTime += Time.deltaTime;
		}

		float maxWidth = plant.CellWidth * 3f;
		float growthT = Mathf.Clamp01(plant.Stacks / 200f);
		float targetWidth = originalWidth + (maxWidth - originalWidth) * growthT;
		float maxDelta = plant.CellWidth * 5f * Time.deltaTime;
		if (Mathf.Abs(targetWidth - renderedWidth) <= maxDelta)
			renderedWidth = targetWidth;
		else
			renderedWidth += (targetWidth > renderedWidth ? 1f : -1f) * maxDelta;

		ApplyWidth();
	}

	private void ApplyWidth()
	{
		foreach (BodyLayer body in bodies)
		{
			if (body == null || body.source == null) continue;
			body.source.enabled = false;
			Material srcMat = body.source.sharedMaterial;
			if (srcMat != null && body.material != null)
			{
				body.material.shader = srcMat.shader;
				body.material.CopyPropertiesFromMaterial(srcMat);
				if (body.source.sprite != null)
					body.material.mainTexture = body.source.sprite.texture;
			}
			if (body.material != null)
				body.material.color = body.source.color;

			Transform srcTr = body.source.transform;
			Bounds sb = body.source.sprite.bounds;
			Vector3 worldPos = srcTr.TransformPoint(sb.center);
			float currentHeight = Mathf.Abs(srcTr.lossyScale.y) * sb.size.y;
			float bob = Mathf.Sin(motionTime * 2.05f + body.phase) - Mathf.Sin(body.phase);
			body.extraBob = currentHeight * 0.012f * bob;
			body.centerX = worldPos.x;
			body.height = currentHeight;
			body.bottomY = worldPos.y - currentHeight * 0.5f + body.extraBob;
			body.z = worldPos.z;

			float meshHeight = (bob * 0.012f + 1f) * currentHeight;
			BuildBody(body, meshHeight);
		}

		if (front == null) return;

		float squish = 1f;
		if (plant != null && plant.ReleaseTime >= 0f)
		{
			float rt = Mathf.Clamp01(plant.ReleaseTime / 0.32f);
			squish = 1f - Mathf.Sin(rt * Mathf.PI) * 0.48f;
		}
		float stabDip = stabTime < 0.22f ? Mathf.Sin(stabTime / 0.22f * Mathf.PI) : 0f;

		foreach (HornPose pose in originalHornArt)
		{
			if (pose.art == null || pose.root == null) continue;
			pose.root.localPosition = pose.rootPosition;
			pose.root.rotation = Quaternion.identity;
			pose.root.localScale = pose.rootScale;

			pose.art.localPosition = pose.position;
			pose.art.localScale = new Vector3(pose.scale.x, pose.scale.y * squish, pose.scale.z);

			StraightenHorn(pose.root);
			AttachOpaqueRoot(pose.root);
			pose.root.position += Vector3.up * (sourceHeight * 0.045f * stabDip);
		}

		int stacks = plant != null ? plant.Stacks : 0;
		for (int i = 0; i < addedHorns.Count; i++)
		{
			int pair = i / 2;
			float p = Mathf.Clamp01((stacks - (28 + pair * 40)) / 12f);
			Transform horn = addedHorns[i];
			if (horn == null) continue;

			horn.gameObject.SetActive(p > 0f);
			if (p <= 0f) continue;

			float sign = (i & 1) == 0 ? -1f : 1f;
			float dist = SpikeDistance(pair);
			horn.position = new Vector3(front.centerX + sign * dist, front.bottomY, front.z);

			float idlePulse = 1f + Mathf.Sin(i * 0.65f + motionTime * 2.1f) * 0.007f;
			float s = Mathf.SmoothStep(0f, 1f, p)
				* (0.96f + Mathf.Cos(pair * 1.7f) * 0.04f)
				* (0.88f + stacks * 0.08f / 200f)
				* idlePulse;

			Vector3 baseScale = i < addedScales.Count ? addedScales[i] : Vector3.one;
			horn.localScale = new Vector3(baseScale.x * s, baseScale.y * s * squish, baseScale.z * s);
			horn.rotation = Quaternion.identity;

			StraightenHorn(horn);
			AttachOpaqueRoot(horn);
			horn.position += Vector3.up * (sourceHeight * 0.045f * stabDip);
		}

		if (smoke != null)
			smoke.Spread = renderedWidth * 0.25f;
	}

	private float SpikeDistance(int pair)
	{
		float maxDist = Mathf.Max(sourceWidth * 0.37f, renderedWidth * 0.5f - sourceWidth * 0.1f);
		float ratio = Mathf.Clamp01(pair * 0.25f + 0.17f);
		return sourceWidth * 0.37f + (maxDist - sourceWidth * 0.37f) * ratio;
	}

	private float Envelope(float distance)
	{
		float halfRendered = renderedWidth * 0.5f;
		float inner = sourceWidth * 0.35f;
		if (Mathf.Approximately(inner, halfRendered)) return 0f;
		float t = Mathf.Clamp01((distance - inner) / (halfRendered - inner));
		return Mathf.Sin(t * Mathf.PI);
	}

	private float Lift(float distance, float phase)
	{
		if (plant == null) return 0f;
		int stacks = plant.Stacks;
		float inner = sourceWidth * 0.35f;
		float halfRendered = renderedWidth * 0.5f;
		float spanLimit = Mathf.Max(sourceWidth * 0.37f, halfRendered - sourceWidth * 0.1f);
		float bumpSigma = sourceWidth * 0.105f;

		float maxBump = 0f;
		for (int p = 0; p < 4; p++)
		{
			float grow = Mathf.Clamp01((stacks - (28 + p * 40)) / 12f);
			float frac = Mathf.Clamp01(p * 0.25f + 0.17f);
			float d = sourceWidth * 0.37f + (spanLimit - sourceWidth * 0.37f) * frac;
			float dx = (distance - d) / bumpSigma;
			float bump = Mathf.Exp(-(dx * dx)) * grow;
			if (bump > maxBump) maxBump = bump;
		}

		float env = 0f;
		if (!Mathf.Approximately(inner, halfRendered))
			env = Mathf.Sin(Mathf.Clamp01((distance - inner) / (halfRendered - inner)) * Mathf.PI);

		float wave = Mathf.Sin(motionTime * 2.2f - distance * 3f + phase) * 0.014f;
		float baseLift = maxBump * 0.22f + stacks * 0.13f / 200f;
		return (baseLift + wave) * (env * sourceHeight);
	}

	private float Wave(float distance, float phase)
	{
		float halfRendered = renderedWidth * 0.5f;
		float inner = sourceWidth * 0.35f;
		if (Mathf.Approximately(inner, halfRendered)) return 0f;

		float envT = Mathf.Clamp01((distance - inner) / (halfRendered - inner));
		float env = Mathf.Sin(envT * Mathf.PI);
		float w = Mathf.Sin(motionTime * 2.05f - distance * 2.7f + phase) * 0.012f;
		int stacks = plant != null ? plant.Stacks : 0;
		float ripple = Mathf.Sin(envT * Mathf.PI * 7f) * (stacks * 0.025f / 200f);
		return (w + ripple) * (env * sourceHeight);
	}

	private float SourceU(float x, float width)
	{
		float half = Mathf.Max(renderedWidth, width) * 0.5f;
		float ax = Mathf.Abs(x);
		if (ax >= width * 0.35f)
		{
			if (ax < half - width * 0.15f)
				return x < 0f ? 0.15f : 0.85f;
			return x < 0f ? (half + x) / width : 1f - (half - x) / width;
		}
		return x / width + 0.5f;
	}

	private void BuildBody(BodyLayer body, float height)
	{
		if (body == null) return;
		float half = Mathf.Max(body.width, renderedWidth) * 0.5f;

		int count = 0;
		for (int i = 0; i <= 96; i++)
			columns[count++] = (i / 96f * 2f - 1f) * half;

		columns[count++] = -body.width * 0.35f;
		columns[count++] = body.width * 0.35f;
		columns[count++] = -half + body.width * 0.15f;
		columns[count++] = half - body.width * 0.15f;
		Array.Sort(columns, 0, count);

		int unique = 0;
		for (int i = 0; i < count; i++)
		{
			if (unique == 0 || Mathf.Abs(columns[i] - columns[unique - 1]) > 1e-5f)
				columns[unique++] = columns[i];
		}

		int vertCount = unique * 2;
		int triCount = Mathf.Max(0, (unique - 1) * 6);
		if (body.vertices == null || body.vertices.Length != vertCount)
		{
			body.vertices = new Vector3[vertCount];
			body.uvs = new Vector2[vertCount];
			body.colors = new Color[vertCount];
			body.triangles = new int[triCount];
			for (int i = 0; i < vertCount; i++) body.colors[i] = Color.white;
			for (int i = 0; i < unique - 1; i++)
			{
				int v = i * 2;
				int t = i * 6;
				body.triangles[t] = v;
				body.triangles[t + 1] = v + 1;
				body.triangles[t + 2] = v + 2;
				body.triangles[t + 3] = v + 1;
				body.triangles[t + 4] = v + 3;
				body.triangles[t + 5] = v + 2;
			}
		}

		for (int i = 0; i < unique; i++)
		{
			float x = columns[i];
			float ax = Mathf.Abs(x);
			float u = SourceU(x, body.width);
			float wave = Wave(ax, body.phase);
			float lift = Lift(ax, body.phase);

			Vector3 botWorld = new Vector3(body.centerX + x, body.bottomY + wave, body.z);
			Vector3 topWorld = new Vector3(body.centerX + x, body.bottomY + wave + height + lift, body.z);
			body.vertices[i * 2] = transform.InverseTransformPoint(botWorld);
			body.vertices[i * 2 + 1] = transform.InverseTransformPoint(topWorld);

			float uvX = body.uv.x + u * body.uv.width;
			body.uvs[i * 2] = new Vector2(uvX, body.uv.y);
			body.uvs[i * 2 + 1] = new Vector2(uvX, body.uv.y + body.uv.height);
		}

		body.mesh.Clear();
		body.mesh.vertices = body.vertices;
		body.mesh.uv = body.uvs;
		body.mesh.colors = body.colors;
		body.mesh.triangles = body.triangles;
		body.mesh.RecalculateBounds();
	}

	private float SurfaceY(float x)
	{
		if (front == null || front.contour == null) return 0f;
		float dx = x - front.centerX;
		float ax = Mathf.Abs(dx);
		float u = SourceU(dx, front.width);
		float bobFactor = (Mathf.Sin(motionTime * 2.05f + front.phase) - Mathf.Sin(front.phase)) * 0.012f + 1f;
		float heightScale = front.height * bobFactor;
		float topContour = front.contour.Top(u);
		return front.bottomY + front.extraBob + Wave(ax, front.phase) + Lift(ax, front.phase) + heightScale * topContour;
	}

	private static void StraightenHorn(Transform horn)
	{
		if (horn == null) return;
		SpriteRenderer sr = horn.GetComponentInChildren<SpriteRenderer>();
		if (sr == null || sr.sprite == null) return;

		LongDoomSpriteContour c = LongDoomSpriteContour.For(sr.sprite);
		Bounds b = sr.sprite.bounds;
		Vector2 localVec = new Vector2(
			(c.tip.x - (c.root.x + c.root.width * 0.5f)) * b.size.x,
			(c.tip.y - c.root.y) * b.size.y);

		for (int iter = 0; iter < 3; iter++)
		{
			Vector3 worldVec = sr.transform.TransformVector(new Vector3(localVec.x, localVec.y, 0f));
			if (worldVec.y <= 1e-5f) break;
			float angleDeg = Mathf.Atan2(worldVec.x, worldVec.y) * Mathf.Rad2Deg;
			horn.rotation = Quaternion.Euler(0f, 0f, angleDeg) * horn.rotation;
		}
	}

	private void AttachOpaqueRoot(Transform horn)
	{
		if (horn == null) return;
		SpriteRenderer[] renderers = horn.GetComponentsInChildren<SpriteRenderer>();
		float minDelta = float.PositiveInfinity;

		foreach (SpriteRenderer sr in renderers)
		{
			if (sr == null || sr.sprite == null) continue;
			LongDoomSpriteContour c = LongDoomSpriteContour.For(sr.sprite);
			Bounds b = sr.sprite.bounds;
			int steps = Math.Max(16, Mathf.CeilToInt(sr.sprite.textureRect.width * c.root.width));

			for (int i = 0; i < steps; i++)
			{
				float t = Mathf.Clamp01((i + 0.5f) / steps);
				float u = Mathf.Lerp(c.root.xMin, c.root.xMax, t);
				Vector3 localPt = new Vector3(b.min.x + u * b.size.x, b.min.y + c.Bottom(u) * b.size.y, 0f);
				Vector3 worldPt = sr.transform.TransformPoint(localPt);
				float delta = SurfaceY(worldPt.x) - worldPt.y - sourceHeight * 0.07f;
				if (delta < minDelta) minDelta = delta;
			}
		}

		if (!float.IsPositiveInfinity(minDelta))
			horn.position += Vector3.up * minDelta;
	}

	private void OnDestroy()
	{
		foreach (BodyLayer body in bodies)
		{
			if (body == null) continue;
			if (body.mesh != null) Destroy(body.mesh);
			if (body.material != null) Destroy(body.material);
		}
	}
}
