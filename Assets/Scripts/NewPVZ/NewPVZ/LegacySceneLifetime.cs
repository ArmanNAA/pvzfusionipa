using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NewPVZ
{
    [DisallowMultipleComponent]
    public sealed class LegacySceneLifetime : MonoBehaviour
    {
        private const string legacyScenePath = "Assets/Scenes/Main.unity";
        private const string legacyPortScenePath = "Assets/Scenes/level0.unity";
        private const string newScenePath = "Assets/ANewPVZ/NewPVZ.unity";
        private const string newPortScenePath = "Assets/Scenes/level1.unity";
        private static int initialTargetFrameRate;
        private static float initialMaximumDeltaTime;
        private Action savePlayerData;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneLoaded()
        {
            initialTargetFrameRate = Application.targetFrameRate;
            initialMaximumDeltaTime = Time.maximumDeltaTime;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            string path = scene.path;
            if (string.Equals(path, legacyScenePath, StringComparison.Ordinal) ||
                string.Equals(path, legacyPortScenePath, StringComparison.Ordinal) ||
                scene.buildIndex == 0)
            {
                BindLegacyApp(scene);
                return;
            }

            if (string.Equals(path, newScenePath, StringComparison.Ordinal) ||
                string.Equals(path, newPortScenePath, StringComparison.Ordinal) ||
                scene.buildIndex == 1)
            {
                Time.timeScale = 1f;
                if (initialTargetFrameRate != 0)
                    Application.targetFrameRate = initialTargetFrameRate;
                if (initialMaximumDeltaTime > 0f)
                    Time.maximumDeltaTime = initialMaximumDeltaTime;
                BindNewSceneDisplay(scene);
            }
        }

        private static void BindNewSceneDisplay(Scene scene)
        {
            Camera camera = Camera.main;
            if (camera == null || camera.gameObject.scene != scene) return;

            // The shared display adapter is in Assembly-CSharp, outside the NewPVZ assembly.
            Type adapterType = Type.GetType("IOSDisplayAdapter, Assembly-CSharp");
            if (adapterType == null) return;
            if (camera.GetComponent(adapterType) == null)
                camera.gameObject.AddComponent(adapterType);

            MethodInfo configureCanvas = adapterType.GetMethod("ConfigureOverlayCanvas", BindingFlags.Static | BindingFlags.NonPublic);
            if (configureCanvas == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent(out Canvas canvas) || canvas.worldCamera != camera ||
                    !root.TryGetComponent(out CanvasScaler scaler)) continue;

                float planeDistance = canvas.planeDistance;
                configureCanvas.Invoke(null, new object[] { scaler });
                canvas.planeDistance = planeDistance;
            }
        }

        private static void BindLegacyApp(Scene scene)
        {
            Type legacyType = Type.GetType("GameAPP, Assembly-CSharp");
            if (legacyType == null) return;

            GameObject go = null;
            FieldInfo instField = legacyType.GetField("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (instField != null)
            {
                var comp = instField.GetValue(null) as Component;
                if (comp != null) go = comp.gameObject;
            }
            if (go == null)
            {
                FieldInfo goField = legacyType.GetField("gameAPP", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (goField != null)
                    go = goField.GetValue(null) as GameObject;
            }
            if (go == null) return;

            if (go.scene != scene)
                SceneManager.MoveGameObjectToScene(go, scene);

            Component saveInfo = go.GetComponent("SaveInfo");
            if (saveInfo != null && !go.TryGetComponent<LegacySceneLifetime>(out _))
            {
                Action saveAction = null;
                try
                {
                    saveAction = (Action)Delegate.CreateDelegate(typeof(Action), saveInfo, "SavePlayerData", false, false);
                }
                catch
                {
                    saveAction = null;
                }
                if (saveAction != null)
                {
                    Application.quitting -= saveAction;
                    var lifetime = go.AddComponent<LegacySceneLifetime>();
                    lifetime.savePlayerData = saveAction;
                }
            }
        }

        private void OnApplicationQuit() => SaveOnce();
        private void OnDestroy() => SaveOnce();

        private void SaveOnce()
        {
            var action = savePlayerData;
            savePlayerData = null;
            action?.Invoke();
        }
    }
}
