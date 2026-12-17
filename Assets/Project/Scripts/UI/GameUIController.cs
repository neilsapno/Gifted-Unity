using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gifted
{
    public class GameUIController : MonoBehaviour
    {
        [Header("Root Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endedPanel;

        [Header("Title Screen")]
        [SerializeField] private TextMeshProUGUI titleBestText;
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private UnityEngine.UI.Button playButton;

        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI scoreValueText;
        [SerializeField] private TextMeshProUGUI bestValueText;
        [SerializeField] private GameObject newBestHudBadge;
        [SerializeField] private TextMeshProUGUI timerValueText;
        [SerializeField] private UnityEngine.UI.Image timerPanelImage;
        [SerializeField] private TextMeshProUGUI bonusCaptionText;
        [SerializeField] private UnityEngine.UI.Image bonusFillImage;
        [SerializeField] private TextMeshProUGUI bonusCountText;
        [SerializeField] private UnityEngine.UI.Image[] bonusPips;
        [SerializeField] private TextMeshProUGUI speedValueText;
        [SerializeField] private UnityEngine.UI.Image speedBadgeImage;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Milestone & Overlays")]
        [SerializeField] private GameObject bonusBannerRoot;
        [SerializeField] private TextMeshProUGUI bonusBannerText;
        [SerializeField] private UnityEngine.UI.Image flashOverlay;
        [SerializeField] private UnityEngine.UI.Image fadeOverlay;

        [Header("Pause Screen")]
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseTitleButton;
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("Ended Screen")]
        [SerializeField] private TextMeshProUGUI endedScoreValueText;
        [SerializeField] private TextMeshProUGUI endedBestValueText;
        [SerializeField] private TextMeshProUGUI endedComparisonText;
        [SerializeField] private TextMeshProUGUI endedBonusesText;
        [SerializeField] private GameObject endedNewBestBadge;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button endedTitleButton;
        [SerializeField] private MobileTouchZone rightHalfRestartZone;

        private float _stateEnterUnscaledTime;
        private Coroutine _scorePopRoutine;
        private Coroutine _speedPopRoutine;
        private Coroutine _bonusFillRoutine;
        private Coroutine _milestoneRoutine;
        private Coroutine _fadeRoutine;
        private float _displayedBonusFill;
        private int _lastBonusBannerFrame = -1;
        private float _lastBonusBannerSeconds;

        private void Awake()
        {
            ApplyRuntimeCardSprites();
            WireButtons();
        }

        private void OnEnable()
        {
            SubscribeToManager();
        }

        private void Start()
        {
            SubscribeToManager();

            if (GameAudio.Instance != null)
            {
                if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudio.Instance.MusicVolume);
                if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudio.Instance.SfxVolume);
            }

            if (GameManager.Instance != null)
            {
                if (bonusCaptionText != null)
                {
                    bonusCaptionText.text = $"{GameManager.Instance.GiftsPerTimeBonus} GIFTS = +{Mathf.RoundToInt(GameManager.Instance.TimeBonusSeconds)}s BONUS";
                }
                HandleStateChanged(GameManager.Instance.State);
                HandleScoreChanged(GameManager.Instance.Score, GameManager.Instance.PersonalBest, GameManager.Instance.IsNewPersonalBest);
                HandleTimerChanged(GameManager.Instance.RemainingTime);
                HandleBonusProgressChanged(GameManager.Instance.GiftsTowardBonus, GameManager.Instance.GiftsPerTimeBonus);
                UpdateSpeedBadge(GameManager.Instance.SpeedTier, GameManager.Instance.CurrentSpeedMultiplier, pop: false);
            }

            if (bonusBannerRoot != null) bonusBannerRoot.SetActive(false);
            if (flashOverlay != null) flashOverlay.color = Palette.WithAlpha(Palette.RibbonGold, 0f);
            if (fadeOverlay != null) StartFadeIn();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnTimerChanged -= HandleTimerChanged;
                GameManager.Instance.OnBonusProgressChanged -= HandleBonusProgressChanged;
                GameManager.Instance.OnTimeBonusEarned -= HandleTimeBonusEarned;
                GameManager.Instance.OnSpeedTierChanged -= HandleSpeedTierChanged;
            }
        }

        private void SubscribeToManager()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnStateChanged -= HandleStateChanged;
            gm.OnScoreChanged -= HandleScoreChanged;
            gm.OnTimerChanged -= HandleTimerChanged;
            gm.OnBonusProgressChanged -= HandleBonusProgressChanged;
            gm.OnTimeBonusEarned -= HandleTimeBonusEarned;
            gm.OnSpeedTierChanged -= HandleSpeedTierChanged;

            gm.OnStateChanged += HandleStateChanged;
            gm.OnScoreChanged += HandleScoreChanged;
            gm.OnTimerChanged += HandleTimerChanged;
            gm.OnBonusProgressChanged += HandleBonusProgressChanged;
            gm.OnTimeBonusEarned += HandleTimeBonusEarned;
            gm.OnSpeedTierChanged += HandleSpeedTierChanged;
        }

        private void ApplyRuntimeCardSprites()
        {
            Sprite rounded = RuntimeSprites.RoundedCard;
            Sprite white = RuntimeSprites.WhiteRect;

            var images = GetComponentsInChildren<UnityEngine.UI.Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (img == null) continue;
                if (img == flashOverlay || img == fadeOverlay)
                {
                    img.sprite = white;
                    continue;
                }
                if (img == bonusFillImage)
                {
                    img.sprite = white;
                    img.type = UnityEngine.UI.Image.Type.Filled;
                    img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                    continue;
                }
                if (img.sprite == null)
                {
                    img.sprite = rounded;
                    img.type = UnityEngine.UI.Image.Type.Sliced;
                }
            }
        }

        private void WireButtons()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.StartGame();
                });
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.TogglePause();
                });
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.ResumeGame();
                });
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.RestartGame();
                });
            }

            if (pauseTitleButton != null)
            {
                pauseTitleButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.ReturnToMainMenu();
                });
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.RestartGame();
                });
            }

            if (endedTitleButton != null)
            {
                endedTitleButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    GameManager.Instance?.ReturnToMainMenu();
                });
            }

            if (rightHalfRestartZone != null)
            {
                rightHalfRestartZone.OnTapped += HandleRightHalfRestartTap;
            }

            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(v =>
                {
                    if (GameAudio.Instance != null) GameAudio.Instance.MusicVolume = v;
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (GameAudio.Instance != null) GameAudio.Instance.SfxVolume = v;
                });
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (gm.State == GameState.Title && titlePromptText != null)
            {
                float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
                Color c = Palette.SnowCream;
                c.a = pulse;
                titlePromptText.color = c;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            float elapsedInState = Time.unscaledTime - _stateEnterUnscaledTime;

            if (titlePanel != null && gm.State == GameState.Title && elapsedInState > 0.20f &&
                (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                GameAudio.Instance?.PlayUiClick();
                gm.StartGame();
            }
            else if ((gm.State == GameState.Playing || gm.State == GameState.Paused) &&
                     kb.escapeKey.wasPressedThisFrame)
            {
                GameAudio.Instance?.PlayUiClick();
                gm.TogglePause();
            }
            else if (gm.State == GameState.Ended && elapsedInState > 0.45f &&
                     (kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                GameAudio.Instance?.PlayUiClick();
                gm.RestartGame();
            }
        }

        private void HandleRightHalfRestartTap()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Ended) return;
            if (Time.unscaledTime - _stateEnterUnscaledTime <= 0.45f) return;

            GameAudio.Instance?.PlayUiClick();
            gm.RestartGame();
        }

        private void HandleStateChanged(GameState state)
        {
            _stateEnterUnscaledTime = Time.unscaledTime;

            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (endedPanel != null) endedPanel.SetActive(state == GameState.Ended);

            var gm = GameManager.Instance;
            if (gm == null) return;

            if (state == GameState.Title && titleBestText != null)
            {
                int best = gm.PersonalBest;
                titleBestText.text = best > 0 ? $"PERSONAL BEST: {best} GIFTS" : "PERSONAL BEST: —";
            }

            if (state == GameState.Ended)
            {
                PopulateEndedScreen(gm);
            }
        }

        private void PopulateEndedScreen(GameManager gm)
        {
            if (endedScoreValueText != null) endedScoreValueText.text = gm.Score.ToString();
            if (endedBestValueText != null) endedBestValueText.text = gm.PersonalBest.ToString();
            if (endedNewBestBadge != null) endedNewBestBadge.SetActive(gm.IsNewPersonalBest && gm.Score > 0);

            if (endedBonusesText != null)
            {
                int totalBonusSec = gm.BonusesEarned * Mathf.RoundToInt(gm.TimeBonusSeconds);
                endedBonusesText.text = $"TIME BONUSES: {gm.BonusesEarned} (+{totalBonusSec}s)  •  TOP SPEED: {gm.CurrentSpeedMultiplier:0.0}x";
            }

            if (endedComparisonText != null)
            {
                if (gm.IsNewPersonalBest && gm.Score > 0)
                {
                    int delta = gm.Score - gm.BaselineBestAtRunStart;
                    endedComparisonText.text = gm.BaselineBestAtRunStart > 0
                        ? $"NEW RECORD! BEAT PREVIOUS BEST ({gm.BaselineBestAtRunStart}) BY +{delta}"
                        : "FIRST PERSONAL BEST SET!";
                    endedComparisonText.color = Palette.RibbonGold;
                }
                else if (gm.Score == gm.PersonalBest && gm.Score > 0)
                {
                    endedComparisonText.text = "TIED YOUR PERSONAL BEST!";
                    endedComparisonText.color = Palette.HorizonApricot;
                }
                else
                {
                    int away = Mathf.Max(0, gm.PersonalBest - gm.Score);
                    endedComparisonText.text = gm.PersonalBest > 0
                        ? $"{away} GIFT{(away == 1 ? "" : "S")} SHORT OF PERSONAL BEST ({gm.PersonalBest})"
                        : "HOLD SPACE LONGER FOR HIGHER ARCS!";
                    endedComparisonText.color = Palette.MutedLavender;
                }
            }
        }

        private void HandleScoreChanged(int score, int best, bool isNewBest)
        {
            if (scoreValueText != null)
            {
                scoreValueText.text = score.ToString();
                if (score > 0)
                {
                    if (_scorePopRoutine != null) StopCoroutine(_scorePopRoutine);
                    _scorePopRoutine = StartCoroutine(PopTransformRoutine(scoreValueText.rectTransform, 1.24f));
                }
            }

            if (bestValueText != null)
            {
                bestValueText.text = $"BEST {best}";
                bestValueText.color = isNewBest ? Palette.RibbonGold : Palette.MutedLavender;
            }

            if (newBestHudBadge != null)
            {
                newBestHudBadge.SetActive(isNewBest && score > 0);
            }
        }

        private void HandleTimerChanged(float remaining)
        {
            if (timerValueText != null)
            {
                timerValueText.text = $"{Mathf.Max(0f, remaining):0.0}s";
                bool lowTime = remaining <= 8f && remaining > 0f;
                if (lowTime)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
                    timerValueText.color = Color.Lerp(Palette.SnowCream, Palette.FestiveRed, pulse);
                }
                else
                {
                    timerValueText.color = Palette.SnowCream;
                }
            }

            if (timerPanelImage != null)
            {
                bool lowTime = remaining <= 8f && remaining > 0f;
                timerPanelImage.color = lowTime
                    ? Palette.WithAlpha(Palette.FestiveRed, 0.32f)
                    : Palette.WithAlpha(Palette.DuskPanel, 0.90f);
            }
        }

        private void HandleBonusProgressChanged(int current, int required)
        {
            float targetFill = required > 0 ? Mathf.Clamp01((float)current / required) : 0f;

            if (bonusCountText != null)
            {
                bonusCountText.text = $"{current} / {required}";
            }

            if (bonusPips != null)
            {
                for (int i = 0; i < bonusPips.Length; i++)
                {
                    if (bonusPips[i] == null) continue;
                    bonusPips[i].color = i < current ? Palette.RibbonGold : Palette.WithAlpha(Palette.DuskPlum, 0.70f);
                }
            }

            if (bonusFillImage != null)
            {
                if (_bonusFillRoutine != null) StopCoroutine(_bonusFillRoutine);
                _bonusFillRoutine = StartCoroutine(AnimateFillRoutine(targetFill));
            }
        }

        private void HandleTimeBonusEarned(float bonusSeconds)
        {
            _lastBonusBannerFrame = Time.frameCount;
            _lastBonusBannerSeconds = bonusSeconds;
            string message = $"{(GameManager.Instance != null ? GameManager.Instance.GiftsPerTimeBonus : 5)} GIFTS DELIVERED!  +{Mathf.RoundToInt(bonusSeconds)}s TIME BONUS";
            ShowMilestoneBanner(message, Palette.RibbonGold);
        }

        private void HandleSpeedTierChanged(int tier, float speedMultiplier)
        {
            UpdateSpeedBadge(tier, speedMultiplier, pop: tier > 0);
            if (tier <= 0) return;

            string message = _lastBonusBannerFrame == Time.frameCount
                ? $"+{Mathf.RoundToInt(_lastBonusBannerSeconds)}s TIME BONUS  •  SLEIGH SPEED UP! ({speedMultiplier:0.0}x)"
                : $"SPEED UP!  SLEIGH CRUISE {speedMultiplier:0.0}x";
            ShowMilestoneBanner(message, Palette.HorizonApricot);
        }

        private void UpdateSpeedBadge(int tier, float speedMultiplier, bool pop)
        {
            if (speedValueText != null)
            {
                speedValueText.text = $"SPEED {speedMultiplier:0.0}x";
                speedValueText.color = tier > 0 ? Palette.RibbonGold : Palette.HorizonApricot;
            }

            if (speedBadgeImage != null)
            {
                speedBadgeImage.color = tier > 0
                    ? Palette.WithAlpha(Palette.DuskCard, 0.94f)
                    : Palette.WithAlpha(Palette.DuskPanel, 0.88f);
                if (pop)
                {
                    if (_speedPopRoutine != null) StopCoroutine(_speedPopRoutine);
                    _speedPopRoutine = StartCoroutine(PopTransformRoutine(speedBadgeImage.rectTransform, 1.24f));
                }
            }
        }

        private void ShowMilestoneBanner(string message, Color bannerColor)
        {
            if (_milestoneRoutine != null) StopCoroutine(_milestoneRoutine);
            _milestoneRoutine = StartCoroutine(MilestoneBannerRoutine(message, bannerColor));
        }

        private IEnumerator AnimateFillRoutine(float targetFill)
        {
            float startFill = _displayedBonusFill;
            yield return Ease.Tween(0.28f, u =>
            {
                _displayedBonusFill = Mathf.Lerp(startFill, targetFill, u);
                if (bonusFillImage != null) bonusFillImage.fillAmount = _displayedBonusFill;
            }, Ease.OutCubic, unscaled: true);
            _bonusFillRoutine = null;
        }

        private IEnumerator PopTransformRoutine(RectTransform target, float peakScale)
        {
            if (target == null) yield break;
            yield return Ease.Tween(0.12f, u =>
            {
                float s = Mathf.Lerp(1f, peakScale, u);
                target.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack, unscaled: true);

            yield return Ease.Tween(0.16f, u =>
            {
                float s = Mathf.Lerp(peakScale, 1f, u);
                target.localScale = new Vector3(s, s, 1f);
            }, Ease.OutCubic, unscaled: true);

            target.localScale = Vector3.one;
        }

        private IEnumerator MilestoneBannerRoutine(string message, Color bannerColor)
        {
            if (flashOverlay != null)
            {
                StartCoroutine(Ease.Tween(0.18f, u =>
                {
                    flashOverlay.color = Palette.WithAlpha(bannerColor, Mathf.Lerp(0.32f, 0f, u));
                }, Ease.OutCubic, unscaled: true));
            }

            if (timerValueText != null)
            {
                StartCoroutine(PopTransformRoutine(timerValueText.rectTransform, 1.32f));
            }

            if (bonusBannerRoot != null && bonusBannerText != null)
            {
                var bannerImg = bonusBannerRoot.GetComponent<UnityEngine.UI.Image>();
                if (bannerImg != null) bannerImg.color = bannerColor;

                bonusBannerText.text = message;
                bonusBannerRoot.SetActive(true);
                var rt = bonusBannerRoot.GetComponent<RectTransform>();

                yield return Ease.Tween(0.32f, u =>
                {
                    if (rt != null) rt.localScale = Vector3.one * u;
                }, Ease.OutBack, unscaled: true);

                yield return new WaitForSecondsRealtime(1.25f);

                yield return Ease.Tween(0.22f, u =>
                {
                    if (rt != null) rt.localScale = Vector3.one * (1f - u);
                }, Ease.OutCubic, unscaled: true);

                bonusBannerRoot.SetActive(false);
            }

            _milestoneRoutine = null;
        }

        private void StartFadeIn()
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.color = Palette.DuskDeep;
            _fadeRoutine = StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            yield return Ease.Tween(0.28f, u =>
            {
                if (fadeOverlay != null)
                {
                    fadeOverlay.color = Palette.WithAlpha(Palette.DuskDeep, 1f - u);
                }
            }, Ease.OutCubic, unscaled: true);

            if (fadeOverlay != null) fadeOverlay.gameObject.SetActive(false);
            _fadeRoutine = null;
        }
    }
}
