using UnityEngine;

namespace Gifted
{
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        private const string MusicVolKey = "Gifted_MusicVol";
        private const string SfxVolKey = "Gifted_SfxVol";
        private const int SampleRate = 22050;

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;

        private AudioClip _ambientClip;
        private AudioClip _throwClip;
        private AudioClip _impactClip;
        private AudioClip _scoreClip;
        private AudioClip _bonusClip;
        private AudioClip _speedUpClip;
        private AudioClip _tickClip;
        private AudioClip _gameOverClip;
        private AudioClip _clickClip;

        private float _musicVolume = 0.65f;
        private float _sfxVolume = 0.85f;
        private bool _isDucked;

        public float MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolKey, _musicVolume);
                ApplyAmbientVolume();
            }
        }

        public float SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxVolKey, _sfxVolume);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _musicVolume = PlayerPrefs.GetFloat(MusicVolKey, 0.65f);
            _sfxVolume = PlayerPrefs.GetFloat(SfxVolKey, 0.85f);

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;
            _ambientSource.spatialBlend = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            BuildClips();
            _ambientSource.clip = _ambientClip;
            ApplyAmbientVolume();
            _ambientSource.Play();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetDucked(bool ducked)
        {
            _isDucked = ducked;
            ApplyAmbientVolume();
        }

        private void ApplyAmbientVolume()
        {
            if (_ambientSource == null) return;
            float duckFactor = _isDucked ? 0.5f : 1f;
            _ambientSource.volume = _musicVolume * 0.24f * duckFactor;
        }

        public void PlayThrow(float charge01)
        {
            if (_sfxSource == null || _throwClip == null) return;
            _sfxSource.pitch = Mathf.Lerp(0.88f, 1.32f, Mathf.Clamp01(charge01));
            _sfxSource.PlayOneShot(_throwClip, _sfxVolume * 0.48f);
        }

        public void PlayImpact(float impactSpeed)
        {
            if (_sfxSource == null || _impactClip == null) return;
            float strength = Mathf.Clamp01(impactSpeed / 12f);
            if (strength < 0.08f) return;
            _sfxSource.pitch = Random.Range(0.90f, 1.10f);
            _sfxSource.PlayOneShot(_impactClip, _sfxVolume * Mathf.Lerp(0.15f, 0.45f, strength));
        }

        public void PlayDeliveryScore()
        {
            if (_sfxSource == null || _scoreClip == null) return;
            _sfxSource.pitch = Random.Range(0.94f, 1.08f);
            _sfxSource.PlayOneShot(_scoreClip, _sfxVolume * 0.62f);
        }

        public void PlayTimeBonusSting()
        {
            if (_sfxSource == null || _bonusClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_bonusClip, _sfxVolume * 0.72f);
        }

        public void PlaySpeedUpSting()
        {
            if (_sfxSource == null || _speedUpClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_speedUpClip, _sfxVolume * 0.68f);
        }

        public void PlayLowTimeTick()
        {
            if (_sfxSource == null || _tickClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_tickClip, _sfxVolume * 0.40f);
        }

        public void PlayGameOver()
        {
            if (_sfxSource == null || _gameOverClip == null) return;
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_gameOverClip, _sfxVolume * 0.65f);
        }

        public void PlayUiClick()
        {
            if (_sfxSource == null || _clickClip == null) return;
            _sfxSource.pitch = Random.Range(0.96f, 1.04f);
            _sfxSource.PlayOneShot(_clickClip, _sfxVolume * 0.45f);
        }

        private void BuildClips()
        {
            _ambientClip = CreateWinterAmbientClip(6.0f);
            _throwClip = CreateWhooshClip(0.16f);
            _impactClip = CreateImpactThudClip(0.10f);
            _scoreClip = CreatePickupChimeClip(0.16f);
            _bonusClip = CreateArpeggioClip(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f);
            _speedUpClip = CreateArpeggioClip(new[] { 587.33f, 880.00f, 1174.66f }, 0.08f);
            _tickClip = CreateToneBlipClip(740f, 0.06f);
            _gameOverClip = CreateArpeggioClip(new[] { 523.25f, 440.00f, 349.23f }, 0.18f);
            _clickClip = CreateUiClickClip(0.03f);
        }

        private static void ApplyFadeEnvelope(float[] samples, float fadeSeconds = 0.005f)
        {
            int fadeCount = Mathf.Min(samples.Length / 2, Mathf.Max(1, Mathf.RoundToInt(fadeSeconds * SampleRate)));
            for (int i = 0; i < fadeCount; i++)
            {
                float env = (float)i / fadeCount;
                samples[i] *= env;
                samples[samples.Length - 1 - i] *= env;
            }
        }

        private static AudioClip CreateClip(string name, float[] samples)
        {
            ApplyFadeEnvelope(samples);
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateWinterAmbientClip(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            var rng = new System.Random(2026);
            float brown = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.965f + white * 0.055f, -1f, 1f);
                float swell = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f / duration);
                float shimmer = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.05f
                                + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.035f;
                samples[i] = Mathf.Clamp(brown * 0.72f * swell + shimmer * swell, -0.95f, 0.95f);
            }
            return CreateClip("WinterAmbient", samples);
        }

        private static AudioClip CreateWhooshClip(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(0.08f, 0.35f, Mathf.Sin(u * Mathf.PI));
                lp += alpha * (white - lp);
                float env = Mathf.Sin(u * Mathf.PI) * (1f - 0.3f * u);
                float pitchSweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 520f, u) * ((float)i / SampleRate)) * 0.25f;
                samples[i] = (lp * 0.85f + pitchSweep) * env;
            }
            return CreateClip("ThrowWhoosh", samples);
        }

        private static AudioClip CreateImpactThudClip(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            var rng = new System.Random(202);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / count;
                float env = Mathf.Exp(-u * 6.5f);
                float freq = Mathf.Lerp(150f, 58f, u);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.14f * (white - lp);
                samples[i] = (tone * 0.65f + lp * 0.45f) * env;
            }
            return CreateClip("SnowThud", samples);
        }

        private static AudioClip CreatePickupChimeClip(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float freq = Mathf.Lerp(880f, 1320f, Mathf.Clamp01(u * 1.4f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-u * 4.5f);
                float bell = Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.22f;
                samples[i] = bell * env;
            }
            return CreateClip("ScoreChime", samples);
        }

        private static AudioClip CreateArpeggioClip(float[] notes, float noteStep)
        {
            float noteDur = noteStep * 1.45f;
            float totalDur = noteStep * (notes.Length - 1) + noteDur + 0.04f;
            int count = Mathf.RoundToInt(totalDur * SampleRate);
            var samples = new float[count];

            for (int n = 0; n < notes.Length; n++)
            {
                int startSample = Mathf.RoundToInt(n * noteStep * SampleRate);
                int noteSamples = Mathf.RoundToInt(noteDur * SampleRate);
                float freq = notes[n];
                for (int i = 0; i < noteSamples && startSample + i < count; i++)
                {
                    float t = (float)i / SampleRate;
                    float u = (float)i / noteSamples;
                    float env = Mathf.Min(1f, u * 16f) * Mathf.Exp(-u * 3.8f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                                 + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
                    samples[startSample + i] = Mathf.Clamp(samples[startSample + i] + wave * env * 0.55f, -0.95f, 0.95f);
                }
            }
            return CreateClip("ArpeggioSting", samples);
        }

        private static AudioClip CreateToneBlipClip(float freq, float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / count;
                float env = Mathf.Exp(-u * 6f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.7f;
            }
            return CreateClip("TimerTick", samples);
        }

        private static AudioClip CreateUiClickClip(float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            var samples = new float[count];
            var rng = new System.Random(303);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.35f * (white - lp);
                float env = Mathf.Exp(-u * 8f);
                samples[i] = lp * env;
            }
            return CreateClip("UiClick", samples);
        }
    }
}
