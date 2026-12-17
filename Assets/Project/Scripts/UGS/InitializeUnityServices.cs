using System;
using System.Threading.Tasks;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace Gifted
{
    public static class InitializeUnityServices
    {
        public static bool IsReady { get; private set; }
        public static Task InitializationTask { get; private set; }
        public static string LastInitializationError { get; private set; }
        public static event Action OnAnalyticsReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsReady = false;
            InitializationTask = null;
            LastInitializationError = null;
            OnAnalyticsReady = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            _ = BootstrapAsync();
        }

        private static async Task BootstrapAsync()
        {
            await EnsureInitializedAsync();
            if (!IsReady || !Application.isPlaying)
                return;

            await GiftedPushNotifications.InitializeAsync();
            await GiftedLeaderboards.StartAuthAndSyncAsync();
        }

        public static Task EnsureInitializedAsync()
        {
            if (InitializationTask == null ||
                (InitializationTask.IsCompleted && UnityServices.State != ServicesInitializationState.Initialized))
            {
                InitializationTask = InitializeCoreAsync();
            }

            return InitializationTask;
        }

        private static async Task InitializeCoreAsync()
        {
            if (IsReady)
                return;

            try
            {
                // Yield one frame so all AfterSceneLoad [RuntimeInitializeOnLoadMethod] static resets
                // (such as LeaderboardsService.ResetStaticsOnLoad) finish before UnityServices.InitializeAsync().
                await Task.Yield();

                if (!Application.isPlaying)
                    return;

                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!Application.isPlaying)
                    return;

                ConsentState currentConsent = EndUserConsent.GetConsentState();
                if (currentConsent.AnalyticsIntent != ConsentStatus.Granted)
                {
                    EndUserConsent.SetConsentState(new ConsentState
                    {
                        AnalyticsIntent = ConsentStatus.Granted,
                        AdsIntent = ConsentStatus.Denied
                    });
                }

                IsReady = true;
                LastInitializationError = null;
                OnAnalyticsReady?.Invoke();
            }
            catch (Exception ex)
            {
                LastInitializationError = ex.InnerException != null
                    ? $"{ex.Message} ({ex.InnerException.Message})"
                    : ex.Message;
                Debug.LogException(ex);
            }
        }
    }
}
