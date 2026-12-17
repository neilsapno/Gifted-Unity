using UnityEngine;

namespace Gifted
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class GiftProjectile : MonoBehaviour
    {
        [SerializeField] private float despawnBehindCameraDistance = 16f;
        [SerializeField] private float despawnBelowY = -10f;

        private Rigidbody2D _rb;
        private TrailRenderer _trail;
        private bool _hasScored;
        private bool _hasImpacted;
        private float _peakYReached;
        private float _initialSpeedX;

        public bool HasScored => _hasScored;
        public bool HasImpacted => _hasImpacted;
        public float PeakYReached => _peakYReached;
        public float InitialSpeedX => _initialSpeedX;
        public Rigidbody2D Body => _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _trail = GetComponent<TrailRenderer>();
            _peakYReached = transform.position.y;
        }

        public void Launch(Vector2 initialVelocity, float initialTorque)
        {
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            _hasScored = false;
            _hasImpacted = false;
            _peakYReached = transform.position.y;
            _initialSpeedX = initialVelocity.x;
            _rb.linearVelocity = initialVelocity;
            _rb.angularVelocity = 0f;
            _rb.AddTorque(initialTorque, ForceMode2D.Impulse);
            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = true;
            }
        }

        private void FixedUpdate()
        {
            if (transform.position.y > _peakYReached)
            {
                _peakYReached = transform.position.y;
            }

            if (transform.position.y < despawnBelowY)
            {
                Destroy(gameObject);
                return;
            }

            var cam = Camera.main;
            if (cam != null && transform.position.x < cam.transform.position.x - despawnBehindCameraDistance)
            {
                Destroy(gameObject);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!_hasImpacted)
            {
                _hasImpacted = true;
                if (_trail != null) _trail.emitting = false;
                GameAudio.Instance?.PlayImpact(collision.relativeVelocity.magnitude);
            }

            TryScoreAtCurrentPosition();
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!_hasScored)
            {
                TryScoreAtCurrentPosition();
            }
        }

        private void TryScoreAtCurrentPosition()
        {
            if (_hasScored) return;
            var spawner = HouseSpawner.Instance;
            if (spawner == null) return;

            if (spawner.TryDeliverGift(this, transform.position))
            {
                _hasScored = true;
            }
        }
    }
}
