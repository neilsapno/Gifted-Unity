using System;
using System.Collections;
using UnityEngine;

namespace Gifted
{
    public static class Palette
    {
        public static readonly Color DuskDeep = Hex("#1E1938");
        public static readonly Color DuskPanel = Hex("#261E42");
        public static readonly Color DuskCard = Hex("#322654");
        public static readonly Color DuskPlum = Hex("#5A3B66");
        public static readonly Color DuskScrim = new Color(0.118f, 0.098f, 0.220f, 0.80f);
        public static readonly Color HorizonApricot = Hex("#F5A96E");
        public static readonly Color SnowCream = Hex("#FFF6EC");
        public static readonly Color MutedLavender = Hex("#C6B6D6");
        public static readonly Color SnowGroundTop = Hex("#C99BB9");
        public static readonly Color SnowGroundDeep = Hex("#8B6183");
        public static readonly Color FestiveRed = Hex("#D9383A");
        public static readonly Color FestiveRedHover = Hex("#EE4D4F");
        public static readonly Color PineEmerald = Hex("#2FA84F");
        public static readonly Color PineEmeraldHover = Hex("#3CC460");
        public static readonly Color RibbonGold = Hex("#F5C23B");
        public static readonly Color RibbonGoldSoft = new Color(0.961f, 0.761f, 0.231f, 0.35f);
        public static readonly Color ShadowTint = new Color(0.09f, 0.07f, 0.18f, 0.65f);

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }

    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(
            float duration,
            Action<float> apply,
            Func<float, float> ease,
            bool unscaled = true)
        {
            if (duration <= 0f)
            {
                apply(1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                apply(ease != null ? ease(t) : t);
                yield return null;
            }

            apply(1f);
        }
    }

    public static class RuntimeSprites
    {
        private static Sprite s_whiteRect;
        private static Sprite s_softCircle;
        private static Sprite s_roundedCard;

        public static Sprite WhiteRect
        {
            get
            {
                if (s_whiteRect != null) return s_whiteRect;
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                s_whiteRect = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                s_whiteRect.name = "RuntimeWhiteRect";
                return s_whiteRect;
            }
        }

        public static Sprite SoftCircle
        {
            get
            {
                if (s_softCircle != null) return s_softCircle;
                const int size = 32;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                float half = (size - 1) * 0.5f;
                float radius = half - 1.5f;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - half;
                        float dy = y - half;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01((radius - dist) / 2.2f + 0.5f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                s_softCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
                s_softCircle.name = "RuntimeSoftCircle";
                return s_softCircle;
            }
        }

        public static Sprite RoundedCard
        {
            get
            {
                if (s_roundedCard != null) return s_roundedCard;
                const int size = 64;
                const float radius = 14f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = Mathf.Min(x, size - 1 - x);
                        float py = Mathf.Min(y, size - 1 - y);
                        float alpha = 1f;
                        if (px < radius && py < radius)
                        {
                            float dx = radius - px;
                            float dy = radius - py;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            alpha = Mathf.Clamp01(radius - dist + 0.5f);
                        }
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                s_roundedCard = Sprite.Create(
                    tex,
                    new Rect(0, 0, size, size),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(18f, 18f, 18f, 18f));
                s_roundedCard.name = "RuntimeRoundedCard";
                return s_roundedCard;
            }
        }
    }
}
