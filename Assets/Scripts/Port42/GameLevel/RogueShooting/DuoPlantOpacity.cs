using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameLevel.RogueShooting
{
    public sealed class DuoPlantOpacity : MonoBehaviour
    {
        private static readonly List<DuoPlantOpacity> Players = new List<DuoPlantOpacity>();
        private static readonly List<Renderer> Hidden = new List<Renderer>();
        private static Camera capturedCamera;
        private static RenderTexture background;
        private static Rect viewport;
        private static bool capturing;

        private void OnEnable()
        {
            if (Players.Count == 0) RenderPipelineManager.beginCameraRendering += CaptureBackground;
            Players.Add(this);
        }

        private void OnDisable()
        {
            Players.Remove(this);
            if (Players.Count != 0) return;
            RenderPipelineManager.beginCameraRendering -= CaptureBackground;
            if (!capturing) ReleaseBackground();
        }

        internal static bool TryGetBackground(Camera camera, out RenderTexture texture, out Rect rect)
        {
            texture = background;
            rect = viewport;
            return !capturing && capturedCamera == camera && texture != null;
        }

        private static void CaptureBackground(ScriptableRenderContext context, Camera camera)
        {
            if (capturing || camera.cameraType != CameraType.Game || !camera.orthographic
                || !camera.CompareTag("MainCamera")) return;

            capturedCamera = null;
            Bounds bounds = default;
            Hidden.Clear();
            foreach (var player in Players)
            {
                if (player == null) continue;
                foreach (var renderer in player.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled || renderer.forceRenderingOff
                        || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0)
                        continue;

                    if (Hidden.Count == 0) bounds = renderer.bounds;
                    else bounds.Encapsulate(renderer.bounds);
                    Hidden.Add(renderer);
                }
            }
            if (Hidden.Count == 0) return;

            viewport = GetViewportRect(camera, bounds);
            if (viewport.width <= 0f || viewport.height <= 0f) return;

            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Rect previousRect = camera.rect;
            Matrix4x4 projection = camera.projectionMatrix;
            Matrix4x4 culling = camera.cullingMatrix;
            bool customCulling = culling != projection * camera.worldToCameraMatrix;
            EnsureBackground(camera);

            capturing = true;
            try
            {
                foreach (var renderer in Hidden)
                    renderer.forceRenderingOff = true;

                camera.targetTexture = background;
                camera.rect = new Rect(0f, 0f, 1f, 1f);
                camera.projectionMatrix = projection;
                camera.cullingMatrix = culling;
#pragma warning disable CS0618
                UniversalRenderPipeline.RenderSingleCamera(context, camera);
#pragma warning restore CS0618
                capturedCamera = camera;
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.rect = previousRect;
                camera.ResetProjectionMatrix();
                if (camera.projectionMatrix != projection) camera.projectionMatrix = projection;
                if (customCulling) camera.cullingMatrix = culling;
                else camera.ResetCullingMatrix();
                RenderTexture.active = previousActive;
                foreach (var renderer in Hidden)
                    if (renderer != null) renderer.forceRenderingOff = false;
                Hidden.Clear();
                capturing = false;
                if (Players.Count == 0) ReleaseBackground();
            }
        }

        private static Rect GetViewportRect(Camera camera, Bounds bounds)
        {
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 4; i++)
            {
                var corner = center + new Vector3((i & 1) == 0 ? -extents.x : extents.x,
                    (i & 2) == 0 ? -extents.y : extents.y, 0f);
                Vector2 point = camera.WorldToViewportPoint(corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            var padding = new Vector2(2f / Mathf.Max(1, camera.pixelWidth), 2f / Mathf.Max(1, camera.pixelHeight));
            min -= padding;
            max += padding;
            return Rect.MinMaxRect(Mathf.Clamp01(min.x), Mathf.Clamp01(min.y),
                Mathf.Clamp01(max.x), Mathf.Clamp01(max.y));
        }

        private static void EnsureBackground(Camera camera)
        {
            var descriptor = camera.targetTexture != null ? camera.targetTexture.descriptor :
                new RenderTextureDescriptor(camera.pixelWidth, camera.pixelHeight,
                    camera.allowHDR && UniversalRenderPipeline.asset.supportsHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default,
                    24);
            descriptor.width = camera.pixelWidth;
            descriptor.height = camera.pixelHeight;
            descriptor.depthBufferBits = 24;
            descriptor.useMipMap = false;
            descriptor.autoGenerateMips = false;

            if (background != null && background.descriptor.Equals(descriptor)) return;
            ReleaseBackground();
            background = RenderTexture.GetTemporary(descriptor);
            background.name = "Duo plant background";
            background.filterMode = FilterMode.Bilinear;
        }

        private static void ReleaseBackground()
        {
            if (background != null) RenderTexture.ReleaseTemporary(background);
            background = null;
            capturedCamera = null;
        }
    }
}
