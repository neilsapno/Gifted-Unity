using UnityEngine;
using UnityEngine.InputSystem;

namespace Gifted
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class SleighController : MonoBehaviour
    {
        public static SleighController Instance { get; private set; }

        [Header("Flight Wave Physics")]
        [SerializeField] private float cruiseSpeed = 5.2f;
        [SerializeField] private float speedIncreasePerTier = 1.15f;
        [SerializeField] private float maxCruiseSpeed = 13.5f;
        [SerializeField] private float speedRampRate = 2.5f;
        [SerializeField] private bool decorativeFlightOnly = false;
        [SerializeField] private float baseAltitude = 2.25f;
        [SerializeField] private float waveAmplitude = 0.26f;
        [SerializeField] private float waveFrequencyHz = 0.70f;
        [SerializeField] private float pitchTiltDegrees = 5.5f;


        [Header("Throw Charge & Arc")]
        [SerializeField] private float maxChargeTime = 1.0f;
        [SerializeField] private float throwCooldown = 0.20f;
        [SerializeField] private float minForwardBoost = 0.6f;
        [SerializeField] private float maxForwardBoost = 3.8f;
        [SerializeField] private float minUpwardImpulse = 0.8f;
        [SerializeField] private float maxUpwardImpulse = 7.6f;
        [SerializeField] private float santaThrowPoseDuration = 0.35f;

        [Header("References")]
        [SerializeField] private SpriteRenderer santaSpriteRenderer;
        [SerializeField] private Sprite santaHoldingGiftSprite;
        [SerializeField] private Sprite santaEmptyHandSprite;
        [SerializeField] private Transform throwOrigin;
        [SerializeField] private GiftProjectile giftPrefab;
        [SerializeField] private TrajectoryPreview trajectoryPreview;

        private Rigidbody2D _rb;
        private float _flightTime;
        private float _currentX;
        private float _activeCruiseSpeed;
        private float _targetCruiseSpeed;
        private float _chargeTime;
        private bool _isCharging;
        private bool _touchPressedPending;
        private bool _touchHeld;
        private float _cooldownTimer;
        private float _poseResetTimer;
        private Vector2 _currentVelocity;

        public float CruiseSpeed => _activeCruiseSpeed > 0f ? _activeCruiseSpeed : cruiseSpeed;
        public float BaseCruiseSpeed => cruiseSpeed;
        public float TargetCruiseSpeed => _targetCruiseSpeed > 0f ? _targetCruiseSpeed : cruiseSpeed;
        public float ActiveCruiseSpeed => _activeCruiseSpeed > 0f ? _activeCruiseSpeed : cruiseSpeed;
        public float SpeedMultiplier => ActiveCruiseSpeed / Mathf.Max(0.1f, cruiseSpeed);
        public bool DecorativeFlightOnly => decorativeFlightOnly;
        public float BaseAltitude => baseAltitude;
        public float WaveAmplitude => waveAmplitude;
        public Vector2 CurrentVelocity => _currentVelocity;
        public bool IsCharging => _isCharging;
        public float ChargeNormalized => Mathf.Clamp01(_chargeTime / Mathf.Max(0.05f, maxChargeTime));
        public Vector3 ThrowOriginPosition => throwOrigin != null ? throwOrigin.position : transform.position;

        public event System.Action<float> OnGiftThrown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            _currentX = transform.position.x;
            _activeCruiseSpeed = decorativeFlightOnly ? cruiseSpeed * 0.55f : cruiseSpeed;
            _targetCruiseSpeed = _activeCruiseSpeed;
            _rb.position = new Vector2(_currentX, baseAltitude);
            _currentVelocity = new Vector2(_activeCruiseSpeed, 0f);

            if (santaSpriteRenderer != null && santaHoldingGiftSprite != null)
            {
                santaSpriteRenderer.sprite = santaHoldingGiftSprite;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public float SetSpeedTier(int tier)
        {
            if (decorativeFlightOnly) return 1f;
            int clampedTier = Mathf.Max(0, tier);
            _targetCruiseSpeed = Mathf.Min(maxCruiseSpeed, cruiseSpeed + clampedTier * speedIncreasePerTier);
            return _targetCruiseSpeed / Mathf.Max(0.1f, cruiseSpeed);
        }

        public float GetSpeedMultiplierForTier(int tier)
        {
            int clampedTier = Mathf.Max(0, tier);
            float target = Mathf.Min(maxCruiseSpeed, cruiseSpeed + clampedTier * speedIncreasePerTier);
            return target / Mathf.Max(0.1f, cruiseSpeed);
        }

        private void FixedUpdate()
        {
            if (!decorativeFlightOnly)
            {
                GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
                if (state == GameState.Paused || state == GameState.Ended)
                {
                    return;
                }
            }

            float dt = Time.fixedDeltaTime;
            float desiredSpeed = decorativeFlightOnly ? cruiseSpeed * 0.55f : _targetCruiseSpeed;
            _activeCruiseSpeed = Mathf.MoveTowards(_activeCruiseSpeed, desiredSpeed, speedRampRate * dt);

            _flightTime += dt;
            _currentX += _activeCruiseSpeed * dt;

            float omega = waveFrequencyHz * Mathf.PI * 2f;
            float waveY = baseAltitude + waveAmplitude * Mathf.Sin(_flightTime * omega);
            float waveVy = waveAmplitude * omega * Mathf.Cos(_flightTime * omega);

            _currentVelocity = new Vector2(_activeCruiseSpeed, waveVy);
            _rb.MovePosition(new Vector2(_currentX, waveY));

            float tilt = Mathf.Clamp((waveVy / Mathf.Max(1f, _activeCruiseSpeed)) * Mathf.Rad2Deg * 0.55f, -pitchTiltDegrees, pitchTiltDegrees);
            _rb.MoveRotation(tilt);
        }

        private void Update()
        {
            if (decorativeFlightOnly)
            {
                return;
            }

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (_poseResetTimer > 0f)
            {
                _poseResetTimer -= Time.deltaTime;
                if (_poseResetTimer <= 0f && santaSpriteRenderer != null && santaHoldingGiftSprite != null)
                {
                    santaSpriteRenderer.sprite = santaHoldingGiftSprite;
                }
            }

            if (state != GameState.Playing)
            {
                _touchPressedPending = false;
                _touchHeld = false;
                if (_isCharging)
                {
                    CancelCharge();
                }
                return;
            }

            var keyboard = Keyboard.current;
            bool spacePressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            bool spaceHeld = keyboard != null && keyboard.spaceKey.isPressed;

            bool touchPressed = _touchPressedPending;
            _touchPressedPending = false;

            bool pressedThisFrame = spacePressed || touchPressed;
            bool isHeld = spaceHeld || _touchHeld;

            if (pressedThisFrame && _cooldownTimer <= 0f && !_isCharging)
            {
                BeginCharge();
            }

            if (_isCharging && isHeld)
            {
                StepCharge(Time.deltaTime);
            }

            if (_isCharging && !isHeld)
            {
                ReleaseThrow();
            }
        }

        public void NotifyTouchThrowDown()
        {
            if (decorativeFlightOnly) return;
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
            if (state != GameState.Playing) return;

            _touchPressedPending = true;
            _touchHeld = true;
        }

        public void NotifyTouchThrowUp()
        {
            _touchHeld = false;
        }

        public void NotifyTouchThrowCancel()
        {
            _touchPressedPending = false;
            _touchHeld = false;
            if (_isCharging)
            {
                CancelCharge();
            }
        }

        public void BeginCharge()
        {
            if (_cooldownTimer > 0f) return;
            _isCharging = true;
            _chargeTime = 0f;
            if (santaSpriteRenderer != null && santaHoldingGiftSprite != null)
            {
                santaSpriteRenderer.sprite = santaHoldingGiftSprite;
            }
            UpdatePreview();
        }

        public void StepCharge(float deltaTime)
        {
            if (!_isCharging) return;
            _chargeTime = Mathf.Min(maxChargeTime, _chargeTime + Mathf.Max(0f, deltaTime));
            UpdatePreview();
        }

        public void CancelCharge()
        {
            _isCharging = false;
            _chargeTime = 0f;
            trajectoryPreview?.Hide();
        }

        public GiftProjectile ReleaseThrow()
        {
            if (!_isCharging || giftPrefab == null)
            {
                CancelCharge();
                return null;
            }

            float charge01 = ChargeNormalized;
            Vector2 launchVelocity = ComputeLaunchVelocity(charge01);
            float torque = -Mathf.Lerp(1.6f, 4.2f, charge01);

            Vector3 spawnPos = ThrowOriginPosition;
            GiftProjectile gift = Instantiate(giftPrefab, spawnPos, Quaternion.identity);
            gift.Launch(launchVelocity, torque);
            GameManager.Instance?.RegisterGiftThrown();
            OnGiftThrown?.Invoke(charge01);

            _isCharging = false;
            _chargeTime = 0f;
            _cooldownTimer = throwCooldown;
            trajectoryPreview?.Hide();

            if (santaSpriteRenderer != null && santaEmptyHandSprite != null)
            {
                santaSpriteRenderer.sprite = santaEmptyHandSprite;
                _poseResetTimer = santaThrowPoseDuration;
            }

            GameAudio.Instance?.PlayThrow(charge01);
            return gift;
        }

        public Vector2 ComputeLaunchVelocity(float charge01)
        {
            float c = Mathf.Clamp01(charge01);
            float forwardBoost = Mathf.Lerp(minForwardBoost, maxForwardBoost, c);
            float upwardBoost = Mathf.Lerp(minUpwardImpulse, maxUpwardImpulse, c);
            return _currentVelocity + new Vector2(forwardBoost, upwardBoost);
        }

        private void UpdatePreview()
        {
            if (trajectoryPreview == null || giftPrefab == null) return;
            var giftRb = giftPrefab.GetComponent<Rigidbody2D>();
            float gScale = giftRb != null ? giftRb.gravityScale : 1.65f;
            float damping = giftRb != null ? giftRb.linearDamping : 0.25f;
            float charge01 = ChargeNormalized;
            Vector2 vel = ComputeLaunchVelocity(charge01);
            Vector3 gaugeAnchor = transform.position + new Vector3(-1.45f, 0.25f, 0f);
            trajectoryPreview.ShowArc(ThrowOriginPosition, vel, gScale, damping, charge01, gaugeAnchor);
        }
    }
}
