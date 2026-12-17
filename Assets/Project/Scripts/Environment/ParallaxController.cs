using System;
using UnityEngine;

namespace Gifted
{
    public class ParallaxController : MonoBehaviour
    {
        [Serializable]
        public class ParallaxBand
        {
            public string name;
            public Transform[] segments;
            public float segmentWidth = 32f;
            [Range(0f, 1f)] public float parallaxFactor = 0.5f;
            public float windDriftSpeed = 0f;
            [HideInInspector] public float baseY;
            [HideInInspector] public float driftOffset;
        }

        [SerializeField] private Transform targetCamera;
        [SerializeField] private ParallaxBand[] bands;
        [SerializeField] private Transform[] groundSlabs;
        [SerializeField] private float groundSlabWidth = 64f;

        private float _startCameraX;

        private void Start()
        {
            if (targetCamera == null && Camera.main != null)
            {
                targetCamera = Camera.main.transform;
            }

            _startCameraX = targetCamera != null ? targetCamera.position.x : 0f;

            if (groundSlabs != null)
            {
                Sprite white = RuntimeSprites.WhiteRect;
                for (int i = 0; i < groundSlabs.Length; i++)
                {
                    if (groundSlabs[i] == null) continue;
                    var renderers = groundSlabs[i].GetComponentsInChildren<SpriteRenderer>(true);
                    for (int r = 0; r < renderers.Length; r++)
                    {
                        if (renderers[r].sprite == null) renderers[r].sprite = white;
                    }
                }
            }

            if (bands != null)
            {
                foreach (var band in bands)
                {
                    if (band.segments != null && band.segments.Length > 0 && band.segments[0] != null)
                    {
                        band.baseY = band.segments[0].position.y;
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;
            float camX = targetCamera.position.x;

            if (bands != null)
            {
                for (int i = 0; i < bands.Length; i++)
                {
                    UpdateBand(bands[i], camX);
                }
            }

            UpdateGroundSlabs(camX);
        }

        private void UpdateBand(ParallaxBand band, float camX)
        {
            if (band == null || band.segments == null || band.segments.Length == 0 || band.segmentWidth <= 0.01f)
            {
                return;
            }

            if (Mathf.Abs(band.windDriftSpeed) > 0.0001f)
            {
                band.driftOffset += band.windDriftSpeed * Time.deltaTime;
            }

            float relativeCameraTravel = (camX - _startCameraX) * (1f - band.parallaxFactor);
            float scrollOrigin = _startCameraX + relativeCameraTravel - band.driftOffset;

            if (band.segments.Length == 1)
            {
                var p = band.segments[0].position;
                p.x = camX + band.windDriftSpeed; // use windDriftSpeed as fixed camera-X framing offset for locked sky
                band.segments[0].position = p;
                return;
            }

            float centerOffset = camX - scrollOrigin;
            int centerTile = Mathf.FloorToInt(centerOffset / band.segmentWidth);
            int halfCount = band.segments.Length / 2;

            for (int s = 0; s < band.segments.Length; s++)
            {
                Transform seg = band.segments[s];
                if (seg == null) continue;
                int tileIndex = centerTile - halfCount + s;
                float x = scrollOrigin + tileIndex * band.segmentWidth;
                seg.position = new Vector3(x, band.baseY, seg.position.z);
            }
        }

        private void UpdateGroundSlabs(float camX)
        {
            if (groundSlabs == null || groundSlabs.Length < 2 || groundSlabWidth <= 1f) return;

            float maxX = float.MinValue;
            for (int i = 0; i < groundSlabs.Length; i++)
            {
                if (groundSlabs[i] != null && groundSlabs[i].position.x > maxX)
                {
                    maxX = groundSlabs[i].position.x;
                }
            }

            for (int i = 0; i < groundSlabs.Length; i++)
            {
                Transform slab = groundSlabs[i];
                if (slab == null) continue;
                float slabRightEdge = slab.position.x + groundSlabWidth * 0.5f;
                if (slabRightEdge < camX - 24f)
                {
                    float nextX = maxX + groundSlabWidth;
                    slab.position = new Vector3(nextX, slab.position.y, slab.position.z);
                    maxX = nextX;
                }
            }
        }
    }
}
