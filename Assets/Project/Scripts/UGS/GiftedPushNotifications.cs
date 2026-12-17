using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.PushNotifications;
using UnityEngine;

namespace Gifted
{
    public static class GiftedPushNotifications
    {
        private static bool _initialized;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private static bool _registering;
#endif

        public static bool IsSupportedPlatform =>
            Application.platform == RuntimePlatform.Android ||
            Application.platform == RuntimePlatform.IPhonePlayer;

        public static bool IsRegistered { get; private set; }
        public static string DeviceToken { get; private set; }
        public static Dictionary<string, object> LastNotificationPayload { get; private set; }

        public static event Action<Dictionary<string, object>> OnNotificationReceived;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _initialized = false;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            _registering = false;
#endif
            IsRegistered = false;
            DeviceToken = null;
            LastNotificationPayload = null;
            OnNotificationReceived = null;
        }

        internal static async Task InitializeAsync()
        {
            if (_initialized || UnityServices.State != ServicesInitializationState.Initialized)
                return;

            _initialized = true;

            try
            {
                PushNotificationsService.Instance.OnRemoteNotificationReceived -= HandleNotification;
                PushNotificationsService.Instance.OnRemoteNotificationReceived += HandleNotification;
            }
            catch (InvalidOperationException ex)
            {
                Debug.LogWarning($"[GiftedPushNotifications] Could not subscribe to notifications: {ex.Message}");
            }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            await RegisterDeviceAsync();
#else
            await Task.CompletedTask;
#endif
        }

        public static async Task<string> RegisterDeviceAsync()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (IsRegistered && !string.IsNullOrEmpty(DeviceToken))
                return DeviceToken;

            if (_registering)
                return DeviceToken;

            _registering = true;
            try
            {
                string token = await PushNotificationsService.Instance.RegisterForPushNotificationsAsync();
                DeviceToken = token;
                IsRegistered = !string.IsNullOrEmpty(token);
                return token;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GiftedPushNotifications] Registration skipped or denied: {ex.Message}");
                return null;
            }
            finally
            {
                _registering = false;
            }
#else
            await Task.CompletedTask;
            return null;
#endif
        }

        private static void HandleNotification(Dictionary<string, object> data)
        {
            LastNotificationPayload = data;
            OnNotificationReceived?.Invoke(data);
        }
    }
}
