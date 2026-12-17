using UnityEngine;

namespace Gifted
{
    public class SleighCameraRig : MonoBehaviour
    {
        public static SleighCameraRig Instance { get; private set; }

        [SerializeField] private Transform sleighTarget;
        [SerializeField] private float lookAheadX = 4.4f;
        [SerializeField] private float fixedY = 0f;
        [SerializeField] private float fixedZ = -10f;

        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeAmplitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            if (sleighTarget == null && SleighController.Instance != null)
            {
                sleighTarget = SleighController.Instance.transform;
            }

            float targetX = sleighTarget != null ? sleighTarget.position.x + lookAheadX : transform.position.x;
            Vector3 shakeOffset = Vector3.zero;

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.unscaledDeltaTime);
                float strength = _shakeDuration > 0f ? (_shakeTimer / _shakeDuration) * _shakeAmplitude : 0f;
                shakeOffset = new Vector3(
                    (Mathf.PerlinNoise(Time.unscaledTime * 35f, 0.2f) - 0.5f) * 2f * strength,
                    (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 35f) - 0.5f) * 2f * strength,
                    0f);
            }

            transform.position = new Vector3(targetX, fixedY, fixedZ) + shakeOffset;
        }

        public void TriggerShake(float amplitude = 0.20f, float duration = 0.24f)
        {
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(duration, 0.05f);
            _shakeTimer = _shakeDuration;
        }
    }
}
