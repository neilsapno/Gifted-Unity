using System.Collections;
using TMPro;
using UnityEngine;

namespace Gifted
{
    public class WorldFeedbackManager : MonoBehaviour
    {
        public static WorldFeedbackManager Instance { get; private set; }

        [SerializeField] private TMP_FontAsset popupFont;

        private ParticleSystem _deliveryBurst;
        private ParticleSystem _confettiBurst;
        private ParticleSystem _ambientSnow;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            CreateParticleSystems();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void CreateParticleSystems()
        {
            Material spriteMat = new Material(Shader.Find("Sprites/Default"));

            _deliveryBurst = CreateBurstSystem(
                "DeliveryBurstVFX",
                spriteMat,
                Palette.RibbonGold,
                Palette.PineEmerald,
                minSpeed: 1.8f,
                maxSpeed: 4.2f,
                minSize: 0.10f,
                maxSize: 0.22f,
                lifetime: 0.55f,
                gravity: 0.55f,
                sortingOrder: 36);

            _confettiBurst = CreateBurstSystem(
                "BonusConfettiVFX",
                spriteMat,
                Palette.RibbonGold,
                Palette.FestiveRed,
                minSpeed: 3.0f,
                maxSpeed: 6.5f,
                minSize: 0.14f,
                maxSize: 0.26f,
                lifetime: 1.15f,
                gravity: 0.9f,
                sortingOrder: 37);

            CreateAmbientSnow(spriteMat);
        }

        private ParticleSystem CreateBurstSystem(
            string goName,
            Material mat,
            Color colorA,
            Color colorB,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float lifetime,
            float gravity,
            int sortingOrder)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = mat;
            renderer.sortingOrder = sortingOrder;

            return ps;
        }

        private void CreateAmbientSnow(Material mat)
        {
            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            var snowGo = new GameObject("AmbientSnowVFX");
            snowGo.transform.SetParent(cam, false);
            snowGo.transform.localPosition = new Vector3(1.5f, 5.2f, 10f);

            var ps = snowGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                Palette.WithAlpha(Palette.SnowCream, 0.50f),
                Palette.WithAlpha(Palette.HorizonApricot, 0.35f));
            main.gravityModifier = 0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.rateOverTime = 11f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 0.4f, 0.1f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-1.4f, -0.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.5f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = mat;
            renderer.sortingOrder = 38;

            _ambientSnow = ps;
            _ambientSnow.Play();
        }

        public void PlayDeliveryFeedback(Vector3 worldPos)
        {
            if (_deliveryBurst != null)
            {
                _deliveryBurst.transform.position = worldPos;
                _deliveryBurst.Emit(14);
            }

            StartCoroutine(FloatingPopupRoutine(worldPos, "+1 GIFT!", Palette.RibbonGold, 0.72f, 4.4f));
        }

        public void PlayTimeBonusCelebration(Vector3 worldPos, float bonusSeconds)
        {
            if (_confettiBurst != null)
            {
                _confettiBurst.transform.position = worldPos + Vector3.up * 0.6f;
                _confettiBurst.Emit(40);
            }

            StartCoroutine(FloatingPopupRoutine(
                worldPos + Vector3.up * 0.65f,
                $"+{Mathf.RoundToInt(bonusSeconds)}s BONUS!",
                Palette.PineEmerald,
                1.05f,
                5.4f));
        }

        public void PlaySpeedUpFeedback(Vector3 worldPos, float multiplier)
        {
            if (_confettiBurst != null)
            {
                _confettiBurst.transform.position = worldPos + Vector3.up * 1.15f;
                _confettiBurst.Emit(24);
            }

            StartCoroutine(FloatingPopupRoutine(
                worldPos + Vector3.up * 1.25f,
                $"SPEED UP! {multiplier:0.0}x",
                Palette.HorizonApricot,
                1.10f,
                5.2f));
        }

        private IEnumerator FloatingPopupRoutine(
            Vector3 startPos,
            string message,
            Color color,
            float duration,
            float fontSize)
        {
            var go = new GameObject("FloatingScoreText");
            go.transform.position = startPos;

            var tmp = go.AddComponent<TextMeshPro>();
            if (popupFont != null)
            {
                tmp.font = popupFont;
            }
            tmp.text = message;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = Palette.DuskDeep;
            tmp.sortingOrder = 42;

            Vector3 endPos = startPos + new Vector3(0f, 1.15f, 0f);
            yield return Ease.Tween(duration, u =>
            {
                if (go == null) return;
                go.transform.position = Vector3.Lerp(startPos, endPos, u);
                float pop = u < 0.25f ? Mathf.Lerp(0.6f, 1.12f, u / 0.25f) : Mathf.Lerp(1.12f, 0.95f, (u - 0.25f) / 0.75f);
                go.transform.localScale = Vector3.one * pop;
                Color c = color;
                c.a = u < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.65f) / 0.35f);
                tmp.color = c;
            }, Ease.OutCubic, unscaled: false);

            if (go != null) Destroy(go);
        }
    }
}
