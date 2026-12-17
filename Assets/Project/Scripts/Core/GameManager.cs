using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gifted
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Ended
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scenes")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("Rules")]
        [SerializeField] private float initialTimeSeconds = 30f;
        [SerializeField] private int giftsPerTimeBonus = 5;
        [SerializeField] private float timeBonusSeconds = 30f;
        [SerializeField] private int pointsPerSpeedUp = 10;

        private GameState _state = GameState.Playing;
        private int _score;
        private int _personalBest;
        private int _baselineBestAtRunStart;
        private bool _isNewPersonalBest;
        private float _remainingTime;
        private int _giftsTowardBonus;
        private int _bonusesEarned;
        private int _speedTier;
        private float _currentSpeedMultiplier = 1f;
        private int _lastWholeSecondTick = -1;
        private int _giftsThrown;
        private float _activePlayDuration;
        private bool _runAnalyticsOpen;

        public GameState State => _state;
        public int Score => _score;
        public int PersonalBest => _personalBest;
        public int BaselineBestAtRunStart => _baselineBestAtRunStart;
        public bool IsNewPersonalBest => _isNewPersonalBest;
        public float RemainingTime => _remainingTime;
        public float InitialTimeSeconds => initialTimeSeconds;
        public int GiftsPerTimeBonus => giftsPerTimeBonus;
        public int GiftsTowardBonus => _giftsTowardBonus;
        public int BonusesEarned => _bonusesEarned;
        public float TimeBonusSeconds => timeBonusSeconds;
        public int PointsPerSpeedUp => pointsPerSpeedUp;
        public int SpeedTier => _speedTier;
        public float CurrentSpeedMultiplier => _currentSpeedMultiplier;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int, bool> OnScoreChanged;
        public event Action<float> OnTimerChanged;
        public event Action<int, int> OnBonusProgressChanged;
        public event Action<float> OnTimeBonusEarned;
        public event Action<int, float> OnSpeedTierChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Time.timeScale = 1f;
            _personalBest = ScorePersistence.GetPersonalBest();
            _baselineBestAtRunStart = _personalBest;
            _remainingTime = initialTimeSeconds;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            StartGame();
        }

        private void Update()
        {
            if (_state != GameState.Playing) return;

            _activePlayDuration += Time.deltaTime;
            _remainingTime -= Time.deltaTime;

            if (_remainingTime <= 5.05f && _remainingTime > 0f)
            {
                int sec = Mathf.CeilToInt(_remainingTime);
                if (sec != _lastWholeSecondTick && sec <= 5 && sec >= 1)
                {
                    _lastWholeSecondTick = sec;
                    GameAudio.Instance?.PlayLowTimeTick();
                }
            }
            else
            {
                _lastWholeSecondTick = -1;
            }

            if (_remainingTime <= 0f)
            {
                _remainingTime = 0f;
                OnTimerChanged?.Invoke(_remainingTime);
                EndRun();
                return;
            }

            OnTimerChanged?.Invoke(_remainingTime);
        }

        public void StartGame()
        {
            if (_runAnalyticsOpen)
            {
                RecordRunEndOnce("restart");
            }

            Time.timeScale = 1f;
            _score = 0;
            _personalBest = ScorePersistence.GetPersonalBest();
            _baselineBestAtRunStart = _personalBest;
            _isNewPersonalBest = false;
            _remainingTime = initialTimeSeconds;
            _giftsTowardBonus = 0;
            _bonusesEarned = 0;
            _speedTier = 0;
            _currentSpeedMultiplier = SleighController.Instance != null
                ? SleighController.Instance.SetSpeedTier(0)
                : 1f;
            _lastWholeSecondTick = -1;
            _giftsThrown = 0;
            _activePlayDuration = 0f;
            _runAnalyticsOpen = true;

            GameAudio.Instance?.SetDucked(false);
            SetState(GameState.Playing);

            GiftedAnalytics.RecordRunStarted(_baselineBestAtRunStart, initialTimeSeconds);

            OnScoreChanged?.Invoke(_score, _personalBest, _isNewPersonalBest);
            OnTimerChanged?.Invoke(_remainingTime);
            OnBonusProgressChanged?.Invoke(_giftsTowardBonus, giftsPerTimeBonus);
            OnSpeedTierChanged?.Invoke(_speedTier, _currentSpeedMultiplier);
        }

        public void RegisterGiftThrown()
        {
            if (_state != GameState.Playing) return;
            _giftsThrown++;
        }

        public void RegisterSuccessfulDrop(Vector3 feedbackWorldPos)
        {
            if (_state != GameState.Playing) return;

            _score++;
            bool beatBest = ScorePersistence.TryUpdatePersonalBest(_score, out int newBest);
            _personalBest = newBest;
            if (beatBest)
            {
                _isNewPersonalBest = true;
            }

            _giftsTowardBonus++;
            bool earnedBonus = _giftsTowardBonus >= giftsPerTimeBonus;
            if (earnedBonus)
            {
                _giftsTowardBonus = 0;
                _bonusesEarned++;
                _remainingTime += timeBonusSeconds;
            }

            int newSpeedTier = pointsPerSpeedUp > 0 ? (_score / pointsPerSpeedUp) : 0;
            bool earnedSpeedUp = newSpeedTier > _speedTier;
            if (earnedSpeedUp)
            {
                _speedTier = newSpeedTier;
                _currentSpeedMultiplier = SleighController.Instance != null
                    ? SleighController.Instance.SetSpeedTier(_speedTier)
                    : 1f + _speedTier * 0.22f;
            }

            OnScoreChanged?.Invoke(_score, _personalBest, _isNewPersonalBest);
            OnBonusProgressChanged?.Invoke(_giftsTowardBonus, giftsPerTimeBonus);
            OnTimerChanged?.Invoke(_remainingTime);

            GameAudio.Instance?.PlayDeliveryScore();
            WorldFeedbackManager.Instance?.PlayDeliveryFeedback(feedbackWorldPos);

            if (earnedBonus)
            {
                GameAudio.Instance?.PlayTimeBonusSting();
                SleighCameraRig.Instance?.TriggerShake(0.22f, 0.28f);
                WorldFeedbackManager.Instance?.PlayTimeBonusCelebration(feedbackWorldPos, timeBonusSeconds);
                OnTimeBonusEarned?.Invoke(timeBonusSeconds);
                GiftedAnalytics.RecordTimeBonusEarned(_bonusesEarned, _score, _remainingTime);
            }

            if (earnedSpeedUp)
            {
                GameAudio.Instance?.PlaySpeedUpSting();
                SleighCameraRig.Instance?.TriggerShake(0.26f, 0.30f);
                WorldFeedbackManager.Instance?.PlaySpeedUpFeedback(feedbackWorldPos, _currentSpeedMultiplier);
                OnSpeedTierChanged?.Invoke(_speedTier, _currentSpeedMultiplier);
                GiftedAnalytics.RecordSpeedTierReached(_speedTier, _currentSpeedMultiplier, _score);
            }
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                Time.timeScale = 0f;
                GameAudio.Instance?.SetDucked(true);
                SetState(GameState.Paused);
            }
            else if (_state == GameState.Paused)
            {
                Time.timeScale = 1f;
                GameAudio.Instance?.SetDucked(false);
                SetState(GameState.Playing);
            }
        }

        public void ResumeGame()
        {
            if (_state != GameState.Paused) return;
            Time.timeScale = 1f;
            GameAudio.Instance?.SetDucked(false);
            SetState(GameState.Playing);
        }

        public void RestartGame()
        {
            RecordRunEndOnce("restart");
            if (_personalBest > 0)
            {
                GiftedLeaderboards.SubmitBestScoreInBackground(_personalBest);
            }
            Time.timeScale = 1f;
            GameAudio.Instance?.SetDucked(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ReturnToMainMenu()
        {
            RecordRunEndOnce("quit_to_menu");
            if (_personalBest > 0)
            {
                GiftedLeaderboards.SubmitBestScoreInBackground(_personalBest);
            }
            Time.timeScale = 1f;
            GameAudio.Instance?.SetDucked(false);
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void ReturnToTitle()
        {
            ReturnToMainMenu();
        }

        private void EndRun()
        {
            if (_state == GameState.Ended) return;
            bool beatBest = ScorePersistence.TryUpdatePersonalBest(_score, out int finalBest);
            _personalBest = finalBest;
            if (beatBest) _isNewPersonalBest = true;

            RecordRunEndOnce("time_up");
            if (_personalBest > 0)
            {
                GiftedLeaderboards.SubmitBestScoreInBackground(_personalBest);
            }

            GameAudio.Instance?.SetDucked(true);
            GameAudio.Instance?.PlayGameOver();
            SetState(GameState.Ended);
        }

        private void RecordRunEndOnce(string endReason)
        {
            if (!_runAnalyticsOpen) return;
            _runAnalyticsOpen = false;

            GiftedAnalytics.RecordRunEnded(
                _score,
                _personalBest,
                _isNewPersonalBest,
                _giftsThrown,
                _bonusesEarned,
                _speedTier,
                _activePlayDuration,
                endReason);
        }

        private void SetState(GameState next)
        {
            _state = next;
            OnStateChanged?.Invoke(_state);
        }
    }
}
