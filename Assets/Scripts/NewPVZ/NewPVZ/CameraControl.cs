using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace NewPVZ
{
    public class CameraControl : MonoBehaviour
    {
        public static CameraControl Instance;
        private Animator anim;
        private Transform parent;
        private CancellationTokenSource cancellationTokenSource;
        private float shakeDuring;
        private float shakeForce;
        private Vector3 shakeOrigin;

        private void Awake()
        {
            Instance = this;
            anim = GetComponent<Animator>();
            parent = transform.parent != null ? transform.parent : transform;
        }

        public void ResetAnim(Board board)
        {
            if (cancellationTokenSource != null)
            {
                cancellationTokenSource.Cancel();
                cancellationTokenSource.Dispose();
                cancellationTokenSource = null;
            }
            if (board != null)
                cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(board.GetCancellationTokenOnDestroy());

            if (anim != null)
            {
                anim.Play("idle");
                anim.SetBool("idle", false);
                anim.SetBool("selecting", false);
            }
        }

        public async UniTask Selecting()
        {
            if (anim != null)
            {
                anim.SetBool("selecting", true);
                anim.SetBool("idle", false);
            }
            var token = cancellationTokenSource != null ? cancellationTokenSource.Token : CancellationToken.None;
            await UniTask.Delay(1000, cancellationToken: token);
        }

        public async UniTask Idle()
        {
            if (anim != null)
            {
                anim.SetBool("selecting", false);
                anim.SetBool("idle", true);
            }
            var token = cancellationTokenSource != null ? cancellationTokenSource.Token : CancellationToken.None;
            await UniTask.Delay(1000, cancellationToken: token);
        }

        public void Shake(float during = 0.1f, float force = 0.1f)
        {
            if (shakeDuring <= 0f && parent != null)
                shakeOrigin = parent.localPosition;
            shakeDuring = during;
            shakeForce = force;
        }

        private void Update()
        {
            if (shakeDuring <= 0f || parent == null) return;
            shakeDuring -= Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeForce;
            parent.localPosition = new Vector3(shakeOrigin.x + offset.x, shakeOrigin.y + offset.y, shakeOrigin.z);
            if (shakeDuring <= 0f)
            {
                shakeDuring = 0f;
                parent.localPosition = shakeOrigin;
            }
        }

        private void OnDestroy()
        {
            if (cancellationTokenSource != null)
            {
                cancellationTokenSource.Cancel();
                cancellationTokenSource.Dispose();
                cancellationTokenSource = null;
            }
            if (Instance == this) Instance = null;
        }
    }
}
