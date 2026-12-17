using System.Collections.Generic;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;
using AnalyticsEvent = Unity.Services.Analytics.Event;

namespace Gifted
{
    public sealed class RunStartedEvent : AnalyticsEvent
    {
        public RunStartedEvent() : base("runStarted") { }

        public int PersonalBestAtStart { set => SetParameter("personalBestAtStart", value); }
        public float InitialTimeSeconds { set => SetParameter("initialTimeSeconds", value); }
    }

    public sealed class TimeBonusEarnedEvent : AnalyticsEvent
    {
        public TimeBonusEarnedEvent() : base("timeBonusEarned") { }

        public int BonusesEarnedCount { set => SetParameter("bonusesEarnedCount", value); }
        public int CurrentScore { set => SetParameter("currentScore", value); }
        public float RemainingTimeSeconds { set => SetParameter("remainingTimeSeconds", value); }
    }

    public sealed class SpeedTierReachedEvent : AnalyticsEvent
    {
        public SpeedTierReachedEvent() : base("speedTierReached") { }

        public int SpeedTier { set => SetParameter("speedTier", value); }
        public float SpeedMultiplier { set => SetParameter("speedMultiplier", value); }
        public int CurrentScore { set => SetParameter("currentScore", value); }
    }

    public sealed class RunEndedEvent : AnalyticsEvent
    {
        public RunEndedEvent() : base("runEnded") { }

        public int FinalScore { set => SetParameter("finalScore", value); }
        public int PersonalBest { set => SetParameter("personalBest", value); }
        public bool IsNewPersonalBest { set => SetParameter("isNewPersonalBest", value); }
        public int GiftsThrown { set => SetParameter("giftsThrown", value); }
        public float DeliveryAccuracy { set => SetParameter("deliveryAccuracy", value); }
        public int BonusesEarned { set => SetParameter("bonusesEarned", value); }
        public int MaxSpeedTier { set => SetParameter("maxSpeedTier", value); }
        public float RunDurationSeconds { set => SetParameter("runDurationSeconds", value); }
        public string EndReason { set => SetParameter("endReason", value); }
    }

    public sealed class PlayerRegisteredEvent : AnalyticsEvent
    {
        public PlayerRegisteredEvent() : base("playerRegistered") { }

        public int PersonalBest { set => SetParameter("personalBest", value); }
        public string DeviceToken { set => SetParameter("deviceToken", value); }
        public string PushNotificationToken { set => SetParameter("pushNotificationToken", value); }
        public string PlayerUsername { set => SetParameter("username", value); }
    }


    public static class GiftedAnalytics
    {
        private const int MaxPendingEvents = 32;

        private static readonly Queue<AnalyticsEvent> PendingEvents = new Queue<AnalyticsEvent>();
        private static bool _subscribedToReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            PendingEvents.Clear();
            _subscribedToReady = false;
        }

        public static void RecordRunStarted(int personalBestAtStart, float initialTimeSeconds)
        {
            Record(new RunStartedEvent
            {
                PersonalBestAtStart = personalBestAtStart,
                InitialTimeSeconds = initialTimeSeconds
            });
        }

        public static void RecordTimeBonusEarned(int bonusesEarnedCount, int currentScore, float remainingTimeSeconds)
        {
            Record(new TimeBonusEarnedEvent
            {
                BonusesEarnedCount = bonusesEarnedCount,
                CurrentScore = currentScore,
                RemainingTimeSeconds = remainingTimeSeconds
            });
        }

        public static void RecordSpeedTierReached(int speedTier, float speedMultiplier, int currentScore)
        {
            Record(new SpeedTierReachedEvent
            {
                SpeedTier = speedTier,
                SpeedMultiplier = speedMultiplier,
                CurrentScore = currentScore
            });
        }

        public static void RecordRunEnded(
            int finalScore,
            int personalBest,
            bool isNewPersonalBest,
            int giftsThrown,
            int bonusesEarned,
            int maxSpeedTier,
            float runDurationSeconds,
            string endReason)
        {
            float accuracy = giftsThrown > 0
                ? Mathf.Clamp01((float)finalScore / giftsThrown)
                : 0f;

            Record(new RunEndedEvent
            {
                FinalScore = finalScore,
                PersonalBest = personalBest,
                IsNewPersonalBest = isNewPersonalBest,
                GiftsThrown = giftsThrown,
                DeliveryAccuracy = accuracy,
                BonusesEarned = bonusesEarned,
                MaxSpeedTier = maxSpeedTier,
                RunDurationSeconds = runDurationSeconds,
                EndReason = string.IsNullOrEmpty(endReason) ? "unknown" : endReason
            });
        }

        public static void RecordPlayerRegistered(
            int personalBest,
            string deviceToken,
            string pushNotificationToken,
            string username
        )
        {
            Record(new PlayerRegisteredEvent
            {
                PersonalBest = personalBest,
                DeviceToken = deviceToken,
                PushNotificationToken = pushNotificationToken,
                PlayerUsername = username
            });
        }

        public static void Record(AnalyticsEvent analyticsEvent)
        {
            if (!Application.isPlaying || analyticsEvent == null)
                return;

            if (!InitializeUnityServices.IsReady || UnityServices.State != ServicesInitializationState.Initialized)
            {
                if (PendingEvents.Count >= MaxPendingEvents)
                {
                    PendingEvents.Dequeue();
                }

                PendingEvents.Enqueue(analyticsEvent);

                if (!_subscribedToReady)
                {
                    _subscribedToReady = true;
                    InitializeUnityServices.OnAnalyticsReady += HandleAnalyticsReady;
                }

                return;
            }

            TrySendImmediate(analyticsEvent);
        }

        private static void HandleAnalyticsReady()
        {
            if (_subscribedToReady)
            {
                InitializeUnityServices.OnAnalyticsReady -= HandleAnalyticsReady;
                _subscribedToReady = false;
            }

            while (PendingEvents.Count > 0)
            {
                TrySendImmediate(PendingEvents.Dequeue());
            }
        }

        private static void TrySendImmediate(AnalyticsEvent analyticsEvent)
        {
            if (EndUserConsent.GetConsentState().AnalyticsIntent != ConsentStatus.Granted)
                return;

            try
            {
                AnalyticsService.Instance.RecordEvent(analyticsEvent);
            }
            catch (ServicesInitializationException)
            {
                // Ignored during teardown or if Unity Services failed to initialize.
            }
        }
    }
}
