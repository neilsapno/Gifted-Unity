using System.Collections.Generic;
using UnityEngine;

namespace Gifted
{
    public class HouseSpawner : MonoBehaviour
    {
        public static HouseSpawner Instance { get; private set; }

        [SerializeField] private HouseTarget housePrefab;
        [SerializeField] private Sprite[] houseSprites;
        [SerializeField] private PhysicsMaterial2D roofPhysicsMaterial;
        [SerializeField] private Transform targetCamera;
        [SerializeField] private float groundSurfaceY = -3.75f;
        [SerializeField] private float firstHouseOffsetAhead = 10.5f;
        [SerializeField] private float minHouseSpacing = 5.8f;
        [SerializeField] private float maxHouseSpacing = 11.2f;
        [SerializeField] private float spawnAheadDistance = 26f;
        [SerializeField] private float despawnBehindDistance = 16f;

        private readonly List<HouseTarget> _activeHouses = new List<HouseTarget>();
        private float _nextSpawnX;
        private int _lastSpriteIndex = -1;
        private int _sameSpriteStreak;

        public IReadOnlyList<HouseTarget> ActiveHouses => _activeHouses;
        public float GroundSurfaceY => groundSurfaceY;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (targetCamera == null && Camera.main != null)
            {
                targetCamera = Camera.main.transform;
            }

            float startX = targetCamera != null ? targetCamera.position.x : 0f;
            _nextSpawnX = startX + firstHouseOffsetAhead;
            FillAhead(startX);
        }

        private void Update()
        {
            if (targetCamera == null) return;
            float camX = targetCamera.position.x;
            FillAhead(camX);
            CleanupBehind(camX);
        }

        private void FillAhead(float camX)
        {
            if (housePrefab == null || houseSprites == null || houseSprites.Length == 0) return;

            float speedLookahead = SleighController.Instance != null
                ? SleighController.Instance.ActiveCruiseSpeed * 1.5f
                : 0f;
            float effectiveAhead = Mathf.Max(spawnAheadDistance, 26f + speedLookahead);

            while (_nextSpawnX <= camX + effectiveAhead)
            {
                SpawnHouseAt(_nextSpawnX);
                _nextSpawnX += Random.Range(minHouseSpacing, maxHouseSpacing);
            }
        }

        private void SpawnHouseAt(float x)
        {
            int idx = PickHouseSpriteIndex();
            HouseTarget house = Instantiate(housePrefab, transform);
            house.name = $"House_{x:0.0}";
            house.Configure(houseSprites[idx], x, groundSurfaceY, roofPhysicsMaterial);
            _activeHouses.Add(house);
        }

        private int PickHouseSpriteIndex()
        {
            if (houseSprites.Length == 1) return 0;
            int idx = Random.Range(0, houseSprites.Length);
            if (idx == _lastSpriteIndex)
            {
                _sameSpriteStreak++;
                if (_sameSpriteStreak >= 2)
                {
                    idx = (idx + 1 + Random.Range(0, houseSprites.Length - 1)) % houseSprites.Length;
                    _sameSpriteStreak = 0;
                }
            }
            else
            {
                _sameSpriteStreak = 0;
            }

            _lastSpriteIndex = idx;
            return idx;
        }

        private void CleanupBehind(float camX)
        {
            for (int i = _activeHouses.Count - 1; i >= 0; i--)
            {
                HouseTarget h = _activeHouses[i];
                if (h == null)
                {
                    _activeHouses.RemoveAt(i);
                    continue;
                }

                if (h.CenterX < camX - despawnBehindDistance)
                {
                    Destroy(h.gameObject);
                    _activeHouses.RemoveAt(i);
                }
            }
        }

        public bool TryDeliverGift(GiftProjectile gift, Vector2 giftWorldPos)
        {
            if (gift == null || gift.HasScored) return false;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return false;

            HouseTarget bestMatch = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < _activeHouses.Count; i++)
            {
                HouseTarget house = _activeHouses[i];
                if (house == null || house.IsDelivered) continue;

                float dist = Mathf.Abs(giftWorldPos.x - house.CenterX);
                if (dist <= house.AcceptableRange && dist < bestDist)
                {
                    bestDist = dist;
                    bestMatch = house;
                }
            }

            if (bestMatch == null) return false;

            bestMatch.MarkDelivered();
            GameManager.Instance?.RegisterSuccessfulDrop(bestMatch.DeliveryFeedbackPosition);
            return true;
        }
    }
}
