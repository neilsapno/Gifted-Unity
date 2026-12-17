using System.Collections;
using UnityEngine;

namespace Gifted
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class HouseTarget : MonoBehaviour
    {
        [SerializeField] private float houseScale = 0.30f;
        [SerializeField] private float rangeMargin = 0.85f;
        [SerializeField] private float minAcceptableRange = 1.95f;
        [SerializeField] private SpriteRenderer deliveryZoneRenderer;

        private SpriteRenderer _spriteRenderer;
        private BoxCollider2D _collider;
        private Vector3 _baseScale;
        private float _acceptableRange;
        private bool _isDelivered;
        private Coroutine _popCoroutine;

        public bool IsDelivered => _isDelivered;
        public float CenterX => transform.position.x;
        public float AcceptableRange => _acceptableRange;
        public Vector3 DeliveryFeedbackPosition =>
            transform.position + new Vector3(0f, _spriteRenderer != null && _spriteRenderer.sprite != null
                ? _spriteRenderer.sprite.bounds.max.y * transform.localScale.y + 0.35f
                : 1.5f, 0f);

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<BoxCollider2D>();
            _baseScale = new Vector3(houseScale, houseScale, 1f);
        }

        public void Configure(Sprite houseSprite, float spawnX, float groundY, PhysicsMaterial2D roofMaterial)
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_collider == null) _collider = GetComponent<BoxCollider2D>();

            _isDelivered = false;
            _spriteRenderer.sprite = houseSprite;
            _spriteRenderer.color = Color.white;
            _baseScale = new Vector3(houseScale, houseScale, 1f);
            transform.localScale = _baseScale;

            Bounds spriteBounds = houseSprite.bounds;
            float bottomLocalY = spriteBounds.min.y * houseScale;
            float posY = groundY - bottomLocalY;
            transform.position = new Vector3(spawnX, posY, 0f);

            _collider.size = new Vector2(spriteBounds.size.x * 0.86f, spriteBounds.size.y * 0.90f);
            _collider.offset = new Vector2(spriteBounds.center.x, spriteBounds.center.y - spriteBounds.size.y * 0.04f);
            if (roofMaterial != null)
            {
                _collider.sharedMaterial = roofMaterial;
            }

            float halfWorldWidth = (spriteBounds.size.x * houseScale) * 0.5f;
            _acceptableRange = Mathf.Max(minAcceptableRange, halfWorldWidth + rangeMargin);

            SetupDeliveryZoneVisual(groundY);
        }

        private void SetupDeliveryZoneVisual(float groundY)
        {
            if (deliveryZoneRenderer == null)
            {
                var zoneGo = new GameObject("DeliveryZoneIndicator");
                zoneGo.transform.SetParent(transform, false);
                deliveryZoneRenderer = zoneGo.AddComponent<SpriteRenderer>();
                deliveryZoneRenderer.sortingOrder = 9;
            }

            deliveryZoneRenderer.sprite = RuntimeSprites.WhiteRect;
            deliveryZoneRenderer.color = Palette.WithAlpha(Palette.RibbonGold, 0.55f);

            float invScale = houseScale > 0.0001f ? 1f / houseScale : 1f;
            float localGroundY = (groundY - transform.position.y) * invScale;
            deliveryZoneRenderer.transform.localPosition = new Vector3(0f, localGroundY + 0.05f * invScale, 0f);
            deliveryZoneRenderer.transform.localScale = new Vector3((_acceptableRange * 2f) * invScale, 0.11f * invScale, 1f);
        }

        public bool IsWithinAcceptableRange(Vector2 giftWorldPos)
        {
            if (_isDelivered) return false;
            return Mathf.Abs(giftWorldPos.x - CenterX) <= _acceptableRange;
        }

        public void MarkDelivered()
        {
            if (_isDelivered) return;
            _isDelivered = true;

            if (deliveryZoneRenderer != null)
            {
                deliveryZoneRenderer.color = Palette.WithAlpha(Palette.PineEmerald, 0.85f);
            }

            if (_popCoroutine != null) StopCoroutine(_popCoroutine);
            _popCoroutine = StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            yield return Ease.Tween(0.14f, v =>
            {
                float s = Mathf.Lerp(1f, 1.15f, v);
                transform.localScale = new Vector3(_baseScale.x * s, _baseScale.y * s, 1f);
            }, Ease.OutBack, unscaled: false);

            yield return Ease.Tween(0.18f, v =>
            {
                float s = Mathf.Lerp(1.15f, 1f, v);
                transform.localScale = new Vector3(_baseScale.x * s, _baseScale.y * s, 1f);
            }, Ease.OutCubic, unscaled: false);

            transform.localScale = _baseScale;
            _popCoroutine = null;
        }
    }
}
