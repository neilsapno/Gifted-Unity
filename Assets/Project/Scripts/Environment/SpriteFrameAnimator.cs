using UnityEngine;

namespace Gifted
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Vector2[] frameLocalOffsets;
        [SerializeField] private float framesPerSecond = 9f;

        private SpriteRenderer _renderer;
        private Vector3 _baseLocalPosition;
        private float _timer;
        private int _index;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _baseLocalPosition = transform.localPosition;
            ApplyFrame(0);
        }

        private void Update()
        {
            if (frames == null || frames.Length <= 1 || framesPerSecond <= 0f) return;
            _timer += Time.deltaTime;
            float interval = 1f / framesPerSecond;
            if (_timer >= interval)
            {
                _timer -= interval;
                _index = (_index + 1) % frames.Length;
                ApplyFrame(_index);
            }
        }

        private void ApplyFrame(int idx)
        {
            if (_renderer == null || frames == null || frames.Length == 0) return;
            _renderer.sprite = frames[idx];
            if (frameLocalOffsets != null && idx < frameLocalOffsets.Length)
            {
                Vector2 offset = frameLocalOffsets[idx];
                transform.localPosition = _baseLocalPosition + new Vector3(offset.x, offset.y, 0f);
            }
        }
    }
}
