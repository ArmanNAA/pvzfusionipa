using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class FirstArmorComponent : ArmorComponent
    {
        public string coveredRendererPath;
        private SpriteRenderer coveredRenderer;

        public override string Name => "一类防具组件";

        public override void InitComponent()
        {
            base.InitComponent();
            if (!string.IsNullOrEmpty(coveredRendererPath) && Entity != null && Entity.Visual != null)
            {
                Transform t = Entity.Visual.transform.Find(coveredRendererPath);
                if (t != null && t.TryGetComponent(out coveredRenderer) && coveredRenderer != null)
                    coveredRenderer.enabled = false;
            }
        }

        protected override void OnBroken()
        {
            if (coveredRenderer != null)
                coveredRenderer.enabled = true;
        }
    }
}
