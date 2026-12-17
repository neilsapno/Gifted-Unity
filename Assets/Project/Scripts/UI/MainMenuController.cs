using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gifted
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private string gameSceneName = "GameScene";

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI bestScoreText;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private UnityEngine.UI.Image fadeOverlay;
        [SerializeField] private MobileTouchZone rightHalfStartZone;

        [Header("Player Profile & Leaderboard")]
        [SerializeField] private TextMeshProUGUI playerIdentityText;
        [SerializeField] private UnityEngine.UI.Button createUsernameButton;
        [SerializeField] private RectTransform leaderboardContentRoot;
        [SerializeField] private TextMeshProUGUI leaderboardStatusText;
        [SerializeField] private TextMeshProUGUI leaderboardFooterText;
        [SerializeField] private UnityEngine.UI.Button refreshLeaderboardButton;
        [SerializeField] private UnityEngine.UI.Image leaderboardViewportImage;

        [Header("Username Modal")]
        [SerializeField] private GameObject usernameModalOverlay;
        [SerializeField] private RectTransform usernameModalCard;
        [SerializeField] private UnityEngine.UI.Image usernameModalBackdropImage;
        [SerializeField] private TMP_InputField usernameInputField;
        [SerializeField] private TextMeshProUGUI usernameModalStatusText;
        [SerializeField] private UnityEngine.UI.Button saveUsernameButton;
        [SerializeField] private UnityEngine.UI.Button skipUsernameButton;

        private float _enteredTime;
        private bool _isTransitioning;
        private bool _isRefreshingLeaderboard;
        private bool _isSubmittingUsername;
        private Coroutine _modalAnimRoutine;

        public bool IsUsernameModalOpen => usernameModalOverlay != null && usernameModalOverlay.activeSelf;

        private void Awake()
        {
            Time.timeScale = 1f;
            ApplyRuntimeCardSprites();
            WireButtons();

            if (usernameModalOverlay != null)
            {
                usernameModalOverlay.SetActive(false);
            }
        }

        private void Start()
        {
            _enteredTime = Time.unscaledTime;
            _isTransitioning = false;

            GiftedLeaderboards.OnStateChanged += HandleLeaderboardStateChanged;

            if (bestScoreText != null)
            {
                int best = ScorePersistence.GetPersonalBest();
                bestScoreText.text = best > 0 ? $"PERSONAL BEST: {best} GIFTS" : "PERSONAL BEST: —";
            }

            UpdatePlayerIdentityUi();

            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                fadeOverlay.color = Palette.DuskDeep;
                StartCoroutine(FadeInRoutine());
            }

            _ = InitializeMenuFlowAsync();
        }

        private void OnDestroy()
        {
            GiftedLeaderboards.OnStateChanged -= HandleLeaderboardStateChanged;
        }

        private void Update()
        {
            if (promptText != null)
            {
                float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 1.6f));
                Color c = Palette.SnowCream;
                c.a = pulse;
                promptText.color = c;
            }

            if (_isTransitioning) return;

            var kb = Keyboard.current;
            if (IsUsernameModalOpen)
            {
                if (!_isSubmittingUsername && kb != null &&
                    (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    OnSaveUsernameClicked();
                }
                return;
            }

            if (kb != null && Time.unscaledTime - _enteredTime > 0.20f &&
                (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                StartPlay();
            }
        }

        public void StartPlay()
        {
            if (_isTransitioning || IsUsernameModalOpen) return;
            _isTransitioning = true;
            GameAudio.Instance?.PlayUiClick();
            StartCoroutine(LoadGameSceneRoutine());
        }

        public void QuitGame()
        {
            if (_isTransitioning) return;
            GameAudio.Instance?.PlayUiClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OpenUsernameModal()
        {
            if (usernameModalOverlay == null) return;

            usernameModalOverlay.SetActive(true);
            _isSubmittingUsername = false;

            if (saveUsernameButton != null) saveUsernameButton.interactable = true;
            if (skipUsernameButton != null) skipUsernameButton.interactable = true;

            if (usernameInputField != null)
            {
                usernameInputField.interactable = true;
                usernameInputField.onValidateInput = ValidateUsernameChar;
                usernameInputField.text = string.Empty;
                usernameInputField.Select();
                usernameInputField.ActivateInputField();
            }

            if (usernameModalStatusText != null)
            {
                if (!GiftedLeaderboards.IsOnline)
                {
                    usernameModalStatusText.text = "Offline: connect to the internet to verify & save a unique username.";
                    usernameModalStatusText.color = Palette.HorizonApricot;
                }
                else
                {
                    usernameModalStatusText.text = "3-16 chars (letters, numbers, '-' or '_'). No password needed.";
                    usernameModalStatusText.color = Palette.MutedLavender;
                }
            }

            if (usernameModalCard != null)
            {
                if (_modalAnimRoutine != null) StopCoroutine(_modalAnimRoutine);
                _modalAnimRoutine = StartCoroutine(PopModalCardRoutine());
            }
        }

        public void CloseUsernameModal()
        {
            if (_modalAnimRoutine != null)
            {
                StopCoroutine(_modalAnimRoutine);
                _modalAnimRoutine = null;
            }

            if (usernameModalOverlay != null)
            {
                usernameModalOverlay.SetActive(false);
            }
        }

        public void PopulateSampleRowsForPreview(List<LeaderboardRowEntry> rows, string footerText)
        {
            PopulateLeaderboardRows(rows);
            if (leaderboardStatusText != null)
            {
                leaderboardStatusText.gameObject.SetActive(rows == null || rows.Count == 0);
            }
            if (leaderboardFooterText != null)
            {
                leaderboardFooterText.text = footerText;
            }
        }

        private async Task InitializeMenuFlowAsync()
        {
            Task refreshTask = RefreshLeaderboardAsync();

            if (!GiftedLeaderboards.HasCreatedUsername && !GiftedLeaderboards.SkippedPromptThisLaunch)
            {
                if (GiftedLeaderboards.IsOnline && !GiftedLeaderboards.InitialAuthCheckComplete)
                {
                    Task authTask = GiftedLeaderboards.AuthInitializationTask ?? GiftedLeaderboards.StartAuthAndSyncAsync();
                    await Task.WhenAny(authTask, Task.Delay(1500));
                }

                if (this == null || !isActiveAndEnabled) return;

                if (GiftedLeaderboards.ShouldPromptForUsername)
                {
                    OpenUsernameModal();
                }
            }

            await refreshTask;
        }

        public async Task RefreshLeaderboardAsync()
        {
            if (_isRefreshingLeaderboard) return;
            _isRefreshingLeaderboard = true;

            if (refreshLeaderboardButton != null) refreshLeaderboardButton.interactable = false;

            if (leaderboardStatusText != null)
            {
                leaderboardStatusText.gameObject.SetActive(true);
                leaderboardStatusText.text = "Loading leaderboard...";
                leaderboardStatusText.color = Palette.MutedLavender;
            }

            LeaderboardFetchResult result = await GiftedLeaderboards.FetchLeaderboardAsync(20);
            if (this == null) return;

            _isRefreshingLeaderboard = false;
            if (refreshLeaderboardButton != null) refreshLeaderboardButton.interactable = true;

            if (!result.Success)
            {
                ClearLeaderboardRows();
                if (leaderboardStatusText != null)
                {
                    leaderboardStatusText.gameObject.SetActive(true);
                    leaderboardStatusText.text = string.IsNullOrEmpty(result.ErrorMessage)
                        ? "Unable to load leaderboard."
                        : result.ErrorMessage;
                    leaderboardStatusText.color = result.IsOffline ? Palette.HorizonApricot : Palette.FestiveRedHover;
                }

                UpdateLeaderboardFooter(null);
                return;
            }

            if (result.Entries.Count == 0)
            {
                ClearLeaderboardRows();
                if (leaderboardStatusText != null)
                {
                    leaderboardStatusText.gameObject.SetActive(true);
                    leaderboardStatusText.text = "No deliveries recorded yet.\nBe the first on the board!";
                    leaderboardStatusText.color = Palette.MutedLavender;
                }
            }
            else
            {
                if (leaderboardStatusText != null)
                {
                    leaderboardStatusText.gameObject.SetActive(false);
                }
                PopulateLeaderboardRows(result.Entries);
            }

            UpdateLeaderboardFooter(result.PlayerEntry);
        }

        private void HandleLeaderboardStateChanged()
        {
            UpdatePlayerIdentityUi();
        }

        private void UpdatePlayerIdentityUi()
        {
            bool hasName = GiftedLeaderboards.HasCreatedUsername;

            if (playerIdentityText != null)
            {
                playerIdentityText.text = hasName
                    ? $"SANTA:{GiftedLeaderboards.SavedUsername.ToUpperInvariant()}"
                    : "GUEST SANTA (NO USERNAME)";
                playerIdentityText.color = hasName ? Palette.RibbonGold : Palette.MutedLavender;
            }

            if (createUsernameButton != null)
            {
                createUsernameButton.gameObject.SetActive(!hasName);
            }
        }

        private void UpdateLeaderboardFooter(LeaderboardRowEntry? playerEntry)
        {
            if (leaderboardFooterText == null) return;

            if (playerEntry.HasValue)
            {
                var p = playerEntry.Value;
                leaderboardFooterText.text = $"YOUR RANK: #{p.Rank}  •  BEST: {p.Score} GIFTS";
                leaderboardFooterText.color = Palette.RibbonGold;
            }
            else if (GiftedLeaderboards.HasCreatedUsername)
            {
                leaderboardFooterText.text = $"SIGNED IN AS {GiftedLeaderboards.SavedUsername.ToUpperInvariant()}  •  PLAY TO RANK";
                leaderboardFooterText.color = Palette.HorizonApricot;
            }
            else
            {
                leaderboardFooterText.text = "CREATE A USERNAME TO RECORD YOUR SCORE";
                leaderboardFooterText.color = Palette.MutedLavender;
            }
        }

        private char ValidateUsernameChar(string text, int charIndex, char addedChar)
        {
            bool valid = (addedChar >= 'a' && addedChar <= 'z') ||
                         (addedChar >= 'A' && addedChar <= 'Z') ||
                         (addedChar >= '0' && addedChar <= '9') ||
                         addedChar == '_' ||
                         addedChar == '-';
            return valid ? addedChar : '\0';
        }

        private void OnSkipUsernameClicked()
        {
            if (_isSubmittingUsername) return;
            GameAudio.Instance?.PlayUiClick();
            GiftedLeaderboards.MarkPromptSkippedForThisLaunch();
            CloseUsernameModal();
            UpdatePlayerIdentityUi();
            UpdateLeaderboardFooter(null);
        }

        private async void OnSaveUsernameClicked()
        {
            if (_isSubmittingUsername) return;
            GameAudio.Instance?.PlayUiClick();

            string raw = usernameInputField != null ? usernameInputField.text : string.Empty;
            _isSubmittingUsername = true;

            if (saveUsernameButton != null) saveUsernameButton.interactable = false;
            if (skipUsernameButton != null) skipUsernameButton.interactable = false;
            if (usernameInputField != null) usernameInputField.interactable = false;

            if (usernameModalStatusText != null)
            {
                usernameModalStatusText.text = "Checking username availability...";
                usernameModalStatusText.color = Palette.SnowCream;
            }

            UsernameResult result = await GiftedLeaderboards.TryCreateUniqueUsernameAsync(raw);
            if (this == null) return;

            _isSubmittingUsername = false;

            if (!result.Success)
            {
                if (saveUsernameButton != null) saveUsernameButton.interactable = true;
                if (skipUsernameButton != null) skipUsernameButton.interactable = true;
                if (usernameInputField != null)
                {
                    usernameInputField.interactable = true;
                    usernameInputField.Select();
                    usernameInputField.ActivateInputField();
                }

                if (usernameModalStatusText != null)
                {
                    usernameModalStatusText.text = result.ErrorMessage;
                    usernameModalStatusText.color = Palette.FestiveRedHover;
                }
                return;
            }

            CloseUsernameModal();
            UpdatePlayerIdentityUi();
            await RefreshLeaderboardAsync();
        }

        private void ClearLeaderboardRows()
        {
            if (leaderboardContentRoot == null) return;
            for (int i = leaderboardContentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(leaderboardContentRoot.GetChild(i).gameObject);
            }
        }

        private void PopulateLeaderboardRows(List<LeaderboardRowEntry> entries)
        {
            if (leaderboardContentRoot == null) return;
            ClearLeaderboardRows();

            if (entries == null) return;

            TMP_FontAsset font = bestScoreText != null ? bestScoreText.font : TMP_Settings.defaultFontAsset;
            Sprite rounded = RuntimeSprites.RoundedCard;

            for (int i = 0; i < entries.Count; i++)
            {
                LeaderboardRowEntry item = entries[i];

                var rowGo = new GameObject($"Row_{item.Rank}", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                rowGo.transform.SetParent(leaderboardContentRoot, false);

                var rowLayout = rowGo.GetComponent<UnityEngine.UI.LayoutElement>();
                rowLayout.minHeight = 40f;
                rowLayout.preferredHeight = 40f;

                var rowImg = rowGo.GetComponent<UnityEngine.UI.Image>();
                rowImg.sprite = rounded;
                rowImg.type = UnityEngine.UI.Image.Type.Sliced;
                rowImg.raycastTarget = false;

                if (item.IsCurrentPlayer)
                {
                    rowImg.color = Palette.WithAlpha(Palette.PineEmerald, 0.30f);
                }
                else if (item.Rank == 1)
                {
                    rowImg.color = Palette.WithAlpha(Palette.RibbonGold, 0.22f);
                }
                else if (item.Rank <= 3)
                {
                    rowImg.color = Palette.WithAlpha(Palette.DuskPlum, 0.55f);
                }
                else
                {
                    rowImg.color = Palette.WithAlpha(Palette.DuskPanel, 0.65f);
                }

                CreateRowCell(
                    rowGo.transform,
                    "RankText",
                    $"#{item.Rank}",
                    font,
                    18f,
                    FontStyles.Bold,
                    item.Rank == 1 ? Palette.RibbonGold : (item.Rank <= 3 ? Palette.HorizonApricot : Palette.MutedLavender),
                    TextAlignmentOptions.Left,
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(14f, 0f),
                    new Vector2(68f, 0f));

                string displayName = item.IsCurrentPlayer ? $"{item.Username} (YOU)" : item.Username;
                CreateRowCell(
                    rowGo.transform,
                    "NameText",
                    displayName,
                    font,
                    18f,
                    item.IsCurrentPlayer ? FontStyles.Bold : FontStyles.Normal,
                    item.IsCurrentPlayer ? Palette.SnowCream : Palette.SnowCream,
                    TextAlignmentOptions.Left,
                    new Vector2(0f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(86f, 0f),
                    new Vector2(-118f, 0f));

                CreateRowCell(
                    rowGo.transform,
                    "ScoreText",
                    item.Score.ToString(),
                    font,
                    19f,
                    FontStyles.Bold,
                    item.Rank == 1 || item.IsCurrentPlayer ? Palette.RibbonGold : Palette.SnowCream,
                    TextAlignmentOptions.Right,
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(-112f, 0f),
                    new Vector2(-14f, 0f));
            }
        }

        private static void CreateRowCell(
            Transform parent,
            string objectName,
            string text,
            TMP_FontAsset font,
            float fontSize,
            FontStyles fontStyle,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = fontStyle;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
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
                if (img == fadeOverlay || img == usernameModalBackdropImage || img == leaderboardViewportImage)
                {
                    img.sprite = white;
                    img.type = UnityEngine.UI.Image.Type.Simple;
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
                playButton.onClick.AddListener(StartPlay);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(QuitGame);
            }

            if (createUsernameButton != null)
            {
                createUsernameButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    OpenUsernameModal();
                });
            }

            if (refreshLeaderboardButton != null)
            {
                refreshLeaderboardButton.onClick.AddListener(() =>
                {
                    GameAudio.Instance?.PlayUiClick();
                    _ = RefreshLeaderboardAsync();
                });
            }

            if (saveUsernameButton != null)
            {
                saveUsernameButton.onClick.AddListener(OnSaveUsernameClicked);
            }

            if (skipUsernameButton != null)
            {
                skipUsernameButton.onClick.AddListener(OnSkipUsernameClicked);
            }

            if (rightHalfStartZone != null)
            {
                rightHalfStartZone.OnTapped += HandleRightHalfStartTap;
            }
        }

        private void HandleRightHalfStartTap()
        {
            if (_isTransitioning || IsUsernameModalOpen) return;
            if (Time.unscaledTime - _enteredTime <= 0.20f) return;
            StartPlay();
        }

        private IEnumerator PopModalCardRoutine()
        {
            usernameModalCard.localScale = Vector3.one * 0.92f;
            yield return Ease.Tween(0.18f, u =>
            {
                if (usernameModalCard != null)
                {
                    float s = Mathf.Lerp(0.92f, 1f, u);
                    usernameModalCard.localScale = new Vector3(s, s, 1f);
                }
            }, Ease.OutBack, unscaled: true);
            if (usernameModalCard != null) usernameModalCard.localScale = Vector3.one;
            _modalAnimRoutine = null;
        }

        private IEnumerator FadeInRoutine()
        {
            yield return Ease.Tween(0.5f, u =>
            {
                if (fadeOverlay != null) fadeOverlay.color = Palette.WithAlpha(Palette.DuskDeep, 1f - u);
            }, Ease.OutCubic, unscaled: true);

            if (fadeOverlay != null) fadeOverlay.gameObject.SetActive(false);
        }

        private IEnumerator LoadGameSceneRoutine()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                yield return Ease.Tween(0.20f, u =>
                {
                    fadeOverlay.color = Palette.WithAlpha(Palette.DuskDeep, u);
                }, Ease.OutCubic, unscaled: true);
            }

            SceneManager.LoadScene(gameSceneName);
        }
    }
}
