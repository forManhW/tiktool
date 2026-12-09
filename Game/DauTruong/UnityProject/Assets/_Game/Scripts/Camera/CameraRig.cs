using UnityEngine;

namespace DauTruong
{
    /// <summary>Camera cố định nhìn cả đảo như bản web, cộng rung khi đánh mạnh.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }
        public Camera Cam { get; private set; }

        float shake;
        Vector3 kickOffset;
        float lastAspect = -1f;
        Vector3 basePos;

        void Awake()
        {
            I = this;
            Cam = GetComponent<Camera>();
        }

        public void AddShake(float v, Vector3? kickDir = null)
        {
            shake = Mathf.Min(1.5f, shake + v);
            if (kickDir.HasValue)
            {
                var d = kickDir.Value;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0001f)
                {
                    d.Normalize();
                    kickOffset = Vector3.ClampMagnitude(kickOffset + new Vector3(d.x, -0.25f, d.z * 0.5f) * Mathf.Min(0.55f, v * 0.85f), 0.75f);
                }
            }
        }

        void Place()
        {
            lastAspect = Cam.aspect;
            float far = Mathf.Max(1f, 1f / Cam.aspect);
            basePos = new Vector3(0f, 20.0f * far, 25.6f * far);
            transform.position = basePos;
            transform.LookAt(new Vector3(0f, -2.5f, 0f));
        }

        void LateUpdate()
        {
            if (!Mathf.Approximately(lastAspect, Cam.aspect)) Place();
            var p = basePos + kickOffset;
            float dt = Time.unscaledDeltaTime;
            kickOffset = Vector3.Lerp(kickOffset, Vector3.zero, 1f - Mathf.Exp(-18f * dt));
            if (shake > 0f)
            {
                float mag = shake * shake * 0.62f + shake * 0.22f;
                p.x += Rnd.Range(-1f, 1f) * mag;
                p.y += Rnd.Range(-1f, 1f) * mag;
                shake = Mathf.Max(0f, shake - dt * 2.9f);
            }
            transform.position = p;
        }
    }
}
