using UnityEngine;

namespace Gifted
{
    public class TrajectoryPreview : MonoBehaviour
    {
        [SerializeField] private int dotCount = 26;
        [SerializeField] private float groundFloorY = -3.75f;
        [SerializeField] private int sortingOrder = 35;

        private SpriteRenderer[] _dots;
        private Transform _chargeBarRoot;
        private SpriteRenderer _chargeBgRenderer;
        private SpriteRenderer _chargeFillRenderer;
        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
            Hide();
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _dots = new SpriteRenderer[dotCount];
            Sprite dotSprite = RuntimeSprites.SoftCircle;

            for (int i = 0; i < dotCount; i++)
            {
                var dotGo = new GameObject($"ArcDot_{i:00}");
                dotGo.transform.SetParent(transform, false);
                var sr = dotGo.AddComponent<SpriteRenderer>();
                sr.sprite = dotSprite;
                sr.sortingOrder = sortingOrder;
                sr.color = Palette.RibbonGold;
                dotGo.SetActive(false);
                _dots[i] = sr;
            }

            var barGo = new GameObject("ChargeMeter");
            barGo.transform.SetParent(transform, false);
            _chargeBarRoot = barGo.transform;

            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(_chargeBarRoot, false);
            _chargeBgRenderer = bgGo.AddComponent<SpriteRenderer>();
            _chargeBgRenderer.sprite = RuntimeSprites.WhiteRect;
            _chargeBgRenderer.color = Palette.WithAlpha(Palette.DuskDeep, 0.85f);
            _chargeBgRenderer.sortingOrder = sortingOrder;
            bgGo.transform.localScale = new Vector3(0.16f, 0.96f, 1f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_chargeBarRoot, false);
            _chargeFillRenderer = fillGo.AddComponent<SpriteRenderer>();
            _chargeFillRenderer.sprite = RuntimeSprites.WhiteRect;
            _chargeFillRenderer.color = Palette.RibbonGold;
            _chargeFillRenderer.sortingOrder = sortingOrder + 1;
            fillGo.transform.localScale = new Vector3(0.10f, 0.86f, 1f);

            barGo.SetActive(false);
        }

        public void ShowArc(
            Vector2 origin,
            Vector2 initialVelocity,
            float gravityScale,
            float linearDamping,
            float charge01,
            Vector3 gaugeAnchorWorldPos)
        {
            EnsureInitialized();

            Vector2 pos = origin;
            Vector2 vel = initialVelocity;
            Vector2 gravity = Physics2D.gravity * gravityScale;
            float fixedDt = Time.fixedDeltaTime;
            int subStepsPerDot = 2;

            bool reachedGround = false;
            for (int i = 0; i < _dots.Length; i++)
            {
                for (int s = 0; s < subStepsPerDot; s++)
                {
                    vel = (vel + gravity * fixedDt) / (1f + linearDamping * fixedDt);
                    pos += vel * fixedDt;
                }

                SpriteRenderer sr = _dots[i];
                if (reachedGround)
                {
                    sr.gameObject.SetActive(false);
                    continue;
                }

                if (pos.y <= groundFloorY)
                {
                    pos.y = groundFloorY;
                    reachedGround = true;
                }

                float u = (float)i / Mathf.Max(1, _dots.Length - 1);
                sr.gameObject.SetActive(true);
                sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                float size = Mathf.Lerp(0.16f, 0.08f, u);
                sr.transform.localScale = new Vector3(size, size, 1f);
                Color dotColor = Color.Lerp(Palette.SnowCream, Palette.RibbonGold, Mathf.Clamp01(charge01 * 0.85f + 0.15f));
                dotColor.a = Mathf.Lerp(0.92f, 0.22f, u);
                sr.color = dotColor;
            }

            _chargeBarRoot.gameObject.SetActive(true);
            _chargeBarRoot.position = gaugeAnchorWorldPos;
            _chargeBarRoot.rotation = Quaternion.identity;
            float clamped = Mathf.Clamp01(charge01);
            float fillHeight = Mathf.Max(0.04f, 0.86f * clamped);
            _chargeFillRenderer.transform.localScale = new Vector3(0.10f, fillHeight, 1f);
            _chargeFillRenderer.transform.localPosition = new Vector3(0f, -0.43f + fillHeight * 0.5f, 0f);
            _chargeFillRenderer.color = Color.Lerp(Palette.PineEmerald, Palette.RibbonGold, clamped);
        }

        public void Hide()
        {
            if (!_initialized) return;
            for (int i = 0; i < _dots.Length; i++)
            {
                if (_dots[i] != null) _dots[i].gameObject.SetActive(false);
            }

            if (_chargeBarRoot != null)
            {
                _chargeBarRoot.gameObject.SetActive(false);
            }
        }
    }
}
