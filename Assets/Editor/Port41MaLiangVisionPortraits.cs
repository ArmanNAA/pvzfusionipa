using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Spine.Unity;

// Render the registered in-game portraits without starting combat prefab scripts.
public static class Port41MaLiangVisionPortraits
{
    private const int Size = 160;

    public static void Export()
    {
        try
        {
            string output = Environment.GetEnvironmentVariable("PORT41_VISION_PORTRAITS");
            if (string.IsNullOrWhiteSpace(output))
                throw new InvalidOperationException("Set PORT41_VISION_PORTRAITS to the portrait output directory.");
            Directory.CreateDirectory(output);
            typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Port41ContentBootstrap.ForceRegisterInEditorOrTests();
            WritePortraits(output);
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void WritePortraits(string output)
    {
        const int renderLayer = 31;
        var stage = new GameObject("MaLiang portrait rendering");
        var camera = stage.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.aspect = 1;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.cullingMask = 1 << renderLayer;
        stage.transform.position = new Vector3(0, 0, -10);
        var subject = new GameObject("MaLiang portrait", typeof(SpriteRenderer)) { layer = renderLayer };
        var renderer = subject.GetComponent<SpriteRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader);
        renderer.sharedMaterial = material;
        var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        var entries = new List<string>();
        var plantIds = GameAPP.plantPrefab.GetRegisteredIds().Where(id => id >= 0).ToArray();
        var zombieIds = GameAPP.zombiePrefab.GetRegisteredIds().Where(id => id >= 0).ToArray();
        var unresolved = new List<string>();
        try
        {
            if (!target.Create()) throw new InvalidOperationException("Metal portrait framebuffer creation failed.");
            camera.targetTexture = target;
            foreach (var id in plantIds)
            {
                var sprite = FindPlantSprite(GameAPP.prePlantPrefab[id]) ?? FindPlantSprite(GameAPP.plantPrefab[id]);
                WriteEntry(0, id, sprite);
            }
            foreach (var id in zombieIds)
            {
                // Stock named portraits preserve iconic cone/bucket helmet silhouettes.
                string name = Enum.GetName(typeof(ZombieType), id);
                var sprite = name != null ? Resources.Load<Sprite>("zombieimage/" + name) : null;
                if (!HasGeometry(sprite))
                    sprite = ZombiePreview.FindPortrait(GameAPP.preZombiePrefab[id])?.sprite
                        ?? ZombiePreview.FindPortrait(GameAPP.zombiePrefab[id])?.sprite;
                WriteEntry(1, id, sprite);
            }
            File.WriteAllLines(Path.Combine(output, "portraits.tsv"), entries);
            File.WriteAllLines(Path.Combine(output, "unresolved.tsv"), unresolved);
            int plantCount = entries.Count(line => line.StartsWith("0\t", StringComparison.Ordinal));
            Debug.Log($"[E24 PORTRAITS] {plantCount}/{plantIds.Length} plants and {entries.Count - plantCount}/{zombieIds.Length} zombies rendered to {output}.");
            // The shipped Voodoo Doll entry has a clear 4×4 portrait and a
            // Shadow-only battle prefab. Neither represents the unit's appearance.
            var unexpected = unresolved.Where(line => !line.StartsWith("1\t247\t", StringComparison.Ordinal)).ToArray();
            if (unexpected.Length != 0)
                throw new InvalidOperationException("Some registered portraits have no renderable asset: " + string.Join(", ", unexpected));
            if (unresolved.Count != 0) Debug.LogWarning("[E24 PORTRAITS] No artwork for registered zombie 247; its index entry was omitted.");
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(subject);
            Object.DestroyImmediate(stage);
        }

        void WriteEntry(int kind, int id, Sprite sprite)
        {
            if (!HasGeometry(sprite))
            {
                unresolved.Add($"{kind}\t{id}\tmissing sprite");
                return;
            }
            renderer.sprite = sprite;
            var bounds = sprite.bounds;
            subject.transform.position = -bounds.center;
            camera.orthographicSize = Mathf.Max(bounds.size.x, bounds.size.y) * 0.53f;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
            pixels.Apply(false);
            if (!pixels.GetPixels32().Any(pixel => pixel.a > 16))
            {
                Sprite fallback = TryLoadRawSprite(sprite);
                if (fallback != null)
                {
                    try
                    {
                        renderer.sprite = fallback;
                        var fbBounds = fallback.bounds;
                        subject.transform.position = -fbBounds.center;
                        camera.orthographicSize = Mathf.Max(fbBounds.size.x, fbBounds.size.y) * 0.53f;
                        camera.Render();
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                        pixels.Apply(false);
                    }
                    finally
                    {
                        var fbTex = fallback.texture;
                        Object.DestroyImmediate(fallback);
                        if (fbTex != null) Object.DestroyImmediate(fbTex);
                    }
                }
            }
            if (!pixels.GetPixels32().Any(pixel => pixel.a > 16))
            {
                unresolved.Add($"{kind}\t{id}\tempty render");
                return;
            }
            string file = $"{kind}-{id}.png";
            File.WriteAllBytes(Path.Combine(output, file), pixels.EncodeToPNG());
            entries.Add($"{kind}\t{id}\t{file}");
        }
    }

    private static Sprite TryLoadRawSprite(Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return null;
        string assetPath = AssetDatabase.GetAssetPath(sprite.texture);
        if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath)) return null;
        byte[] raw = File.ReadAllBytes(assetPath);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, raw, false))
        {
            Object.DestroyImmediate(tex);
            return null;
        }
        Rect tr = sprite.textureRect;
        if (tr.width <= 0f || tr.height <= 0f)
            tr = new Rect(0f, 0f, tex.width, tex.height);
        else
            tr = new Rect(
                Mathf.Clamp(tr.x, 0f, tex.width - 1),
                Mathf.Clamp(tr.y, 0f, tex.height - 1),
                Mathf.Clamp(tr.width, 1f, tex.width - Mathf.Clamp(tr.x, 0f, tex.width - 1)),
                Mathf.Clamp(tr.height, 1f, tex.height - Mathf.Clamp(tr.y, 0f, tex.height - 1)));
        return Sprite.Create(tex, tr, new Vector2(0.5f, 0.5f), sprite.pixelsPerUnit > 0f ? sprite.pixelsPerUnit : 100f);
    }

    private static bool HasGeometry(Sprite sprite) => sprite != null && sprite.bounds.size.x > 0f && sprite.bounds.size.y > 0f;

    private static Sprite FindPlantSprite(GameObject prefab)
    {
        if (prefab == null) return null;
        return prefab.GetComponentsInChildren<SpriteRenderer>(true)
            .FirstOrDefault(part => HasGeometry(part.sprite)
                && !part.name.Contains("Shadow") && !part.name.Contains("shadow")
                && !part.sprite.name.Contains("Shadow") && !part.sprite.name.Contains("shadow"))?.sprite;
    }

    public static void ExportCompositeForClip()
    {
        try
        {
            string output = Environment.GetEnvironmentVariable("PORT41_CLIP_PORTRAITS");
            if (string.IsNullOrWhiteSpace(output))
                throw new InvalidOperationException("Set PORT41_CLIP_PORTRAITS to the output directory.");
            Directory.CreateDirectory(output);
            typeof(GameAPP).GetMethod("LoadResources", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Port41ContentBootstrap.ForceRegisterInEditorOrTests();
            WriteCompositePlantPortraits(output);
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    private static void WriteCompositePlantPortraits(string output)
    {
        const int renderLayer = 31;
        const int clipSize = 256;
        var stage = new GameObject("MaLiang clip composite camera");
        var camera = stage.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.aspect = 1f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.cullingMask = 1 << renderLayer;
        stage.transform.position = new Vector3(0f, 0f, -20f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;

        var target = new RenderTexture(clipSize, clipSize, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(clipSize, clipSize, TextureFormat.RGBA32, false);
        var previous = RenderTexture.active;
        var metaRows = new List<string>();
        var plantIds = GameAPP.plantPrefab.GetRegisteredIds().Where(id => id >= 0).Distinct().OrderBy(id => id).ToArray();
        int exported = 0;
        var unresolved = new List<string>();

        try
        {
            if (!target.Create()) throw new InvalidOperationException("Metal composite framebuffer creation failed.");
            camera.targetTexture = target;

            foreach (int id in plantIds)
            {
                GameObject source = GameAPP.prePlantPrefab[id] ?? GameAPP.plantPrefab[id];
                if (source == null)
                {
                    unresolved.Add($"{id}\tnull_prefab");
                    continue;
                }

                bool rendered = RenderCompositePrefab(source, out Bounds visualBounds);
                if (!rendered)
                {
                    // Fallback to raw single sprite render if composite prefab had empty meshes/sprites
                    Sprite sp = FindPlantSprite(GameAPP.prePlantPrefab[id]) ?? FindPlantSprite(GameAPP.plantPrefab[id]);
                    if (HasGeometry(sp))
                    {
                        var single = new GameObject("SingleFallback", typeof(SpriteRenderer)) { layer = renderLayer };
                        var sr = single.GetComponent<SpriteRenderer>();
                        sr.sprite = sp;
                        single.transform.position = -sp.bounds.center;
                        camera.orthographicSize = Mathf.Max(sp.bounds.size.x, sp.bounds.size.y, 0.1f) * 0.56f;
                        camera.Render();
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, clipSize, clipSize), 0, 0, false);
                        pixels.Apply(false);
                        Object.DestroyImmediate(single);
                        rendered = pixels.GetPixels32().Any(p => p.a > 16);
                        if (!rendered)
                        {
                            Sprite rawSp = TryLoadRawSprite(sp);
                            if (rawSp != null)
                            {
                                try
                                {
                                    var rawGo = new GameObject("RawFallback", typeof(SpriteRenderer)) { layer = renderLayer };
                                    var rsr = rawGo.GetComponent<SpriteRenderer>();
                                    rsr.sprite = rawSp;
                                    rawGo.transform.position = -rawSp.bounds.center;
                                    camera.orthographicSize = Mathf.Max(rawSp.bounds.size.x, rawSp.bounds.size.y, 0.1f) * 0.56f;
                                    camera.Render();
                                    RenderTexture.active = target;
                                    pixels.ReadPixels(new Rect(0, 0, clipSize, clipSize), 0, 0, false);
                                    pixels.Apply(false);
                                    Object.DestroyImmediate(rawGo);
                                    rendered = pixels.GetPixels32().Any(p => p.a > 16);
                                }
                                finally
                                {
                                    var t = rawSp.texture;
                                    Object.DestroyImmediate(rawSp);
                                    if (t != null) Object.DestroyImmediate(t);
                                }
                            }
                        }
                    }
                }

                if (!rendered)
                {
                    unresolved.Add($"{id}\tempty_render");
                    continue;
                }

                string file = $"plant-{id}.png";
                File.WriteAllBytes(Path.Combine(output, file), pixels.EncodeToPNG());
                string enumName = Enum.GetName(typeof(MixData.PlantType), id) ?? $"Plant_{id}";
                string displayName = string.Empty;
                try { displayName = Lawnf.GetName(id) ?? string.Empty; } catch { }
                if (string.IsNullOrWhiteSpace(displayName)) displayName = enumName;
                displayName = displayName.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
                string relRes = source.name;
                metaRows.Add($"{id}\t{enumName}\t{displayName}\t{relRes}\t{file}");
                exported++;
            }

            File.WriteAllLines(Path.Combine(output, "plants_meta.tsv"), metaRows);
            File.WriteAllLines(Path.Combine(output, "unresolved.tsv"), unresolved);
            Debug.Log($"[CLIP PORTRAITS] Exported {exported}/{plantIds.Length} composite plant portraits to {output} (unresolved={unresolved.Count}).");
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(stage);
        }

        bool RenderCompositePrefab(GameObject prefab, out Bounds bounds)
        {
            bounds = default;
            var clone = Object.Instantiate(prefab);
            try
            {
                clone.hideFlags = HideFlags.HideAndDontSave;
                clone.transform.position = Vector3.zero;
                clone.transform.rotation = Quaternion.identity;
                clone.transform.localScale = Vector3.one;

                foreach (var mb in clone.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null) continue;
                    if (mb is SkeletonAnimation skel)
                    {
                        try
                        {
                            skel.Initialize(false);
                            skel.Update(0f);
                            skel.LateUpdate();
                        }
                        catch { }
                    }
                }

                bool hasBounds = false;
                foreach (var r in clone.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || !r.gameObject.activeInHierarchy) continue;
                    if (r.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        r.enabled = false;
                        continue;
                    }
                    if (r is SpriteRenderer sr)
                    {
                        if (sr.sprite == null || sr.sprite.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0 || !sr.enabled)
                        {
                            sr.enabled = false;
                            continue;
                        }
                    }
                    else if (r is MeshRenderer mr)
                    {
                        if (!mr.enabled || mr.GetComponent<MeshFilter>()?.sharedMesh == null)
                        {
                            mr.enabled = false;
                            continue;
                        }
                    }
                    else
                    {
                        r.enabled = false;
                        continue;
                    }

                    r.gameObject.layer = renderLayer;
                    Bounds rb = r.bounds;
                    if (rb.size.sqrMagnitude <= 1e-6f) continue;
                    if (!hasBounds) { bounds = rb; hasBounds = true; }
                    else bounds.Encapsulate(rb);
                }

                foreach (var t in clone.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = renderLayer;

                if (!hasBounds) return false;
                clone.transform.position = -bounds.center;
                float ortho = Mathf.Max(bounds.size.x, bounds.size.y, 0.1f) * 0.56f;
                camera.orthographicSize = ortho;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, clipSize, clipSize), 0, 0, false);
                pixels.Apply(false);
                return pixels.GetPixels32().Any(p => p.a > 16);
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }
        }
    }
}
