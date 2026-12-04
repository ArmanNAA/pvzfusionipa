using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class SecondArmorComponent : ArmorComponent
    {
        public string[] holdingArmPaths = new string[0];
        public string[] normalArmPaths = new string[0];

        public override string Name => "二类防具组件";

        protected override void OnBroken()
        {
            SetRenderersEnabled(holdingArmPaths, false);
            SetRenderersEnabled(normalArmPaths, true);
            Entity?.Notice(NoticeType.SecondArmorBroken);
        }

        private void SetRenderersEnabled(string[] paths, bool enabled)
        {
            if (paths == null || Entity == null || Entity.Visual == null)
                return;

            Transform root = Entity.Visual.transform;
            for (int i = 0; i < paths.Length; i++)
            {
                if (string.IsNullOrEmpty(paths[i])) continue;
                Transform t = root.Find(paths[i]);
                if (t != null && t.TryGetComponent(out SpriteRenderer sr) && sr != null)
                    sr.enabled = enabled;
            }
        }
    }
}
