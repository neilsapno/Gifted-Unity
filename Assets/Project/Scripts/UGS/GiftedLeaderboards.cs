using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using UnityEngine;
using Unity.Services.PushNotifications;

namespace Gifted
{
    public readonly struct LeaderboardRowEntry
    {
        public readonly int Rank;
        public readonly string PlayerId;
        public readonly string Username;
        public readonly int Score;
        public readonly bool IsCurrentPlayer;

        public LeaderboardRowEntry(int rank, string playerId, string username, int score, bool isCurrentPlayer)
        {
            Rank = rank;
            PlayerId = playerId;
            Username = username;
            Score = score;
            IsCurrentPlayer = isCurrentPlayer;
        }
    }

    public sealed class LeaderboardFetchResult
    {
        public bool Success;
        public bool IsOffline;
        public string ErrorMessage;
        public List<LeaderboardRowEntry> Entries = new List<LeaderboardRowEntry>();
        public LeaderboardRowEntry? PlayerEntry;
    }

    public readonly struct UsernameResult
    {
        public readonly bool Success;
        public readonly string Username;
        public readonly string ErrorMessage;

        private UsernameResult(bool success, string username, string errorMessage)
        {
            Success = success;
            Username = username;
            ErrorMessage = errorMessage;
        }

        public static UsernameResult Ok(string username) => new UsernameResult(true, username, null);
        public static UsernameResult Fail(string errorMessage) => new UsernameResult(false, null, errorMessage);
    }

    public static class GiftedLeaderboards
    {
        public const string LeaderboardId = "Top_Gifts_Delivered";
        private const string UsernameKey = "Gifted_LeaderboardUsername";
        private const string PlayerIdKey = "Gifted_LeaderboardPlayerId";
        private const string SyncedBestKey = "Gifted_LeaderboardSyncedBest";
        public const int MinUsernameLength = 3;
        public const int MaxUsernameLength = 16;

        private static Task _pendingScoreSubmissionTask;
        private static Task _signInTask;

        public static bool SkippedPromptThisLaunch { get; private set; }
        public static bool InitialAuthCheckComplete { get; private set; }
        public static Task AuthInitializationTask { get; private set; }

        public static event Action OnStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SkippedPromptThisLaunch = false;
            InitialAuthCheckComplete = false;
            AuthInitializationTask = null;
            _pendingScoreSubmissionTask = null;
            _signInTask = null;
            OnStateChanged = null;
        }
        
        public static string SavedUsername => PlayerPrefs.GetString(UsernameKey, string.Empty);
        public static bool HasCreatedUsername => !string.IsNullOrWhiteSpace(SavedUsername);
        public static bool ShouldPromptForUsername => !HasCreatedUsername && !SkippedPromptThisLaunch;
        public static bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;
        public static bool IsAuthorized =>
            UnityServices.State == ServicesInitializationState.Initialized &&
            AuthenticationService.Instance.IsAuthorized;

        private static ILeaderboardsService Service =>
            UnityServices.Instance?.GetLeaderboardsService() ?? LeaderboardsService.Instance;

        public static void MarkPromptSkippedForThisLaunch()
        {
            SkippedPromptThisLaunch = true;
            OnStateChanged?.Invoke();
        }

        public static string StripDiscriminator(string playerName)
        {
            if (string.IsNullOrWhiteSpace(playerName))
                return "Player";

            int idx = playerName.LastIndexOf('#');
            return idx > 0 ? playerName.Substring(0, idx) : playerName;
        }

        public static bool ValidateUsernameFormat(string raw, out string normalized, out string error)
        {
            normalized = (raw ?? string.Empty).Trim();
            if (normalized.Length < MinUsernameLength || normalized.Length > MaxUsernameLength)
            {
                error = $"Username must be {MinUsernameLength}-{MaxUsernameLength} characters.";
                return false;
            }

            if (normalized.StartsWith("-") || normalized.StartsWith("_") ||
                normalized.EndsWith("-") || normalized.EndsWith("_"))
            {
                error = "Username cannot start or end with '-' or '_'.";
                return false;
            }

            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                bool isValid = (c >= 'a' && c <= 'z') ||
                               (c >= 'A' && c <= 'Z') ||
                               (c >= '0' && c <= '9') ||
                               c == '_' ||
                               c == '-';
                if (!isValid)
                {
                    error = "Use only letters, numbers, '-' or '_' (no spaces).";
                    return false;
                }
            }

            error = null;
            return true;
        }

        internal static Task StartAuthAndSyncAsync()
        {
            return AuthInitializationTask ?? (AuthInitializationTask = InitializeAuthInternalAsync());
        }

        private static async Task EnsureSignedInAsync()
        {
            if (AuthenticationService.Instance.IsSignedIn)
                return;

            if (_signInTask == null || _signInTask.IsCompleted)
            {
                _signInTask = AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            await _signInTask;
        }

        private static async Task InitializeAuthInternalAsync()
        {
            try
            {
                await InitializeUnityServices.EnsureInitializedAsync();

                if (!IsOnline || UnityServices.State != ServicesInitializationState.Initialized)
                    return;

                await EnsureSignedInAsync();

                if (AuthenticationService.Instance.IsAuthorized)
                {
                    string currentPlayerId = AuthenticationService.Instance.PlayerId;
                    string storedPlayerId = PlayerPrefs.GetString(PlayerIdKey, string.Empty);

                    if (!string.IsNullOrEmpty(storedPlayerId) &&
                        !string.Equals(storedPlayerId, currentPlayerId, StringComparison.Ordinal))
                    {
                        PlayerPrefs.DeleteKey(UsernameKey);
                        PlayerPrefs.DeleteKey(SyncedBestKey);
                        PlayerPrefs.Save();
                    }

                    if (!HasCreatedUsername)
                    {
                        string serverName = await AuthenticationService.Instance.GetPlayerNameAsync(autoGenerate: false);
                        if (!string.IsNullOrWhiteSpace(serverName))
                        {
                            PlayerPrefs.SetString(UsernameKey, StripDiscriminator(serverName));
                            PlayerPrefs.SetString(PlayerIdKey, currentPlayerId);
                            PlayerPrefs.Save();
                        }
                    }

                    if (HasCreatedUsername)
                    {
                        int best = ScorePersistence.GetPersonalBest();
                        if (best > PlayerPrefs.GetInt(SyncedBestKey, -1))
                        {
                            await SubmitScoreAsync(best);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GiftedLeaderboards] Auth/sync skipped: {ex.Message}");
                // Keep offline / transient failures silent at boot so the game remains playable offline.
            }
            finally
            {
                InitialAuthCheckComplete = true;
                OnStateChanged?.Invoke();
            }
        }

        public static async Task<UsernameResult> TryCreateUniqueUsernameAsync(string rawInput)
        {
            if (!ValidateUsernameFormat(rawInput, out string normalized, out string formatError))
                return UsernameResult.Fail(formatError);
            if (!IsOnline)
                return UsernameResult.Fail("Internet connection required to create a unique username.");

            try
            {
                await InitializeUnityServices.EnsureInitializedAsync();

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    return UsernameResult.Fail("Unable to connect to Unity Services.");

                await EnsureSignedInAsync();

                if (!AuthenticationService.Instance.IsAuthorized)
                    return UsernameResult.Fail("Unable to sign in. Check your internet connection.");

                string currentPlayerId = AuthenticationService.Instance.PlayerId;

                // ULOL dev wanna be
                bool isDev = currentPlayerId.Equals("ySaqpXssObbgCjQo3vehHSANfJLe", StringComparison.OrdinalIgnoreCase) ||
                             currentPlayerId.Equals("i1pxuedylrTynvUjNz8FQs7rku4e", StringComparison.OrdinalIgnoreCase);
                if (!isDev && normalized.StartsWith("Atraxy", StringComparison.OrdinalIgnoreCase) ||
                (!isDev && normalized.EndsWith("-DEV", StringComparison.OrdinalIgnoreCase)))
                {
                    return UsernameResult.Fail($"You can't impersonate the developer. Try another name!");
                }


                // Enforce uniqueness of base username across leaderboard entries.
                int offset = 0;
                const int pageSize = 100;
                while (offset < 1000)
                {
                    var page = await Service.GetScoresAsync(
                        LeaderboardId,
                        new GetScoresOptions { Offset = offset, Limit = pageSize });

                    if (page?.Results != null)
                    {
                        for (int i = 0; i < page.Results.Count; i++)
                        {
                            var entry = page.Results[i];
                            if (string.Equals(entry.PlayerId, currentPlayerId, StringComparison.Ordinal))
                                continue;

                            string existingBase = StripDiscriminator(entry.PlayerName);
                            if (string.Equals(existingBase, normalized, StringComparison.OrdinalIgnoreCase))
                            {
                                return UsernameResult.Fail($"\"{normalized}\" is already taken. Try another name!");
                            }
                        }
                    }

                    int fetched = page?.Results?.Count ?? 0;
                    int total = page?.Total ?? 0;
                    offset += fetched;
                    if (fetched < pageSize || offset >= total)
                        break;
                }

                string updated = await AuthenticationService.Instance.UpdatePlayerNameAsync(normalized);
                string clean = StripDiscriminator(updated);

                PlayerPrefs.SetString(UsernameKey, clean);
                PlayerPrefs.SetString(PlayerIdKey, currentPlayerId);
                PlayerPrefs.Save();

                int best = ScorePersistence.GetPersonalBest();
                await Service.AddPlayerScoreAsync(LeaderboardId, best);
                PlayerPrefs.SetInt(SyncedBestKey, best);
                PlayerPrefs.Save();

                SkippedPromptThisLaunch = false;
                OnStateChanged?.Invoke();

                if (string.IsNullOrEmpty(GiftedPushNotifications.DeviceToken))
                {
                    Debug.LogWarning("[GiftedLeaderboards] No push notification token available.");
                }
                GiftedAnalytics.RecordPlayerRegistered(best, SystemInfo.deviceUniqueIdentifier ?? string.Empty, GiftedPushNotifications.DeviceToken ?? string.Empty, clean);
                
                return UsernameResult.Ok(clean);
            }
            catch (LeaderboardsException lex) when (lex.Reason == LeaderboardsExceptionReason.LeaderboardNotFound)
            {
                Debug.LogException(lex);
                return UsernameResult.Fail($"Leaderboard '{LeaderboardId}' not found in active UGS environment.");
            }
            catch (RequestFailedException rex)
            {
                Debug.LogException(rex);
                return UsernameResult.Fail($"Connection error: {rex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return UsernameResult.Fail($"Could not save username: {ex.Message}");
            }
        }

        public static void SubmitBestScoreInBackground(int bestScore)
        {
            if (!HasCreatedUsername || bestScore < 0)
                return;

            _pendingScoreSubmissionTask = SubmitScoreAsync(bestScore);
        }

        public static async Task SubmitScoreAsync(int score)
        {
            if (!HasCreatedUsername || !IsOnline || score < 0)
                return;

            try
            {
                await InitializeUnityServices.EnsureInitializedAsync();

                if (UnityServices.State != ServicesInitializationState.Initialized)
                    return;

                await EnsureSignedInAsync();

                if (!AuthenticationService.Instance.IsAuthorized)
                    return;

                await Service.AddPlayerScoreAsync(LeaderboardId, score);

                int synced = Mathf.Max(PlayerPrefs.GetInt(SyncedBestKey, -1), score);
                PlayerPrefs.SetInt(SyncedBestKey, synced);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GiftedLeaderboards] Score submit deferred: {ex.Message}");
                // Offline or transient failures will sync on next launch/run.
            }
        }

        public static async Task<LeaderboardFetchResult> FetchLeaderboardAsync(int topLimit = 20)
        {
            var result = new LeaderboardFetchResult();

            if (_pendingScoreSubmissionTask != null && !_pendingScoreSubmissionTask.IsCompleted)
            {
                try
                {
                    await _pendingScoreSubmissionTask;
                }
                catch
                {
                    // Proceed to fetch even if background submission failed.
                }
            }

            if (!IsOnline)
            {
                result.IsOffline = true;
                result.ErrorMessage = "Offline — connect to view global scores.";
                return result;
            }

            try
            {
                await InitializeUnityServices.EnsureInitializedAsync();

                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    result.IsOffline = true;
                    result.ErrorMessage = "Unable to reach Unity Services.";
                    return result;
                }

                await EnsureSignedInAsync();

                if (!AuthenticationService.Instance.IsAuthorized)
                {
                    result.IsOffline = true;
                    result.ErrorMessage = "Unable to sign in to leaderboard.";
                    return result;
                }

                string currentPlayerId = AuthenticationService.Instance.PlayerId;
                var page = await Service.GetScoresAsync(
                    LeaderboardId,
                    new GetScoresOptions { Offset = 0, Limit = topLimit });

                if (page?.Results != null)
                {
                    for (int i = 0; i < page.Results.Count; i++)
                    {
                        var entry = page.Results[i];
                        bool isSelf = string.Equals(entry.PlayerId, currentPlayerId, StringComparison.Ordinal);
                        var row = new LeaderboardRowEntry(
                            entry.Rank + 1,
                            entry.PlayerId,
                            StripDiscriminator(entry.PlayerName),
                            Mathf.RoundToInt((float)entry.Score),
                            isSelf);
                        result.Entries.Add(row);
                        if (isSelf)
                        {
                            result.PlayerEntry = row;
                        }
                    }
                }

                if (!result.PlayerEntry.HasValue && HasCreatedUsername)
                {
                    try
                    {
                        var playerScore = await Service.GetPlayerScoreAsync(LeaderboardId);
                        if (playerScore != null)
                        {
                            result.PlayerEntry = new LeaderboardRowEntry(
                                playerScore.Rank + 1,
                                playerScore.PlayerId,
                                StripDiscriminator(playerScore.PlayerName),
                                Mathf.RoundToInt((float)playerScore.Score),
                                true);
                        }
                    }
                    catch (LeaderboardsException lex) when (lex.Reason == LeaderboardsExceptionReason.EntryNotFound)
                    {
                        // Player has not submitted a score yet.
                    }
                    catch (LeaderboardsException lex)
                    {
                        Debug.LogWarning($"[GiftedLeaderboards] Could not fetch player score: {lex.Message}");
                    }
                }

                result.Success = true;
                return result;
            }
            catch (LeaderboardsException lex) when (lex.Reason == LeaderboardsExceptionReason.LeaderboardNotFound)
            {
                result.ErrorMessage = "Something went wrong. Please try again later.";
                Debug.LogError($"[GiftedLeaderboards] Leaderboard '{LeaderboardId}' not found in the active UGS environment.");
                return result;
            }
            catch (Exception ex)
            {
                result.IsOffline = true;
                result.ErrorMessage = "Unable to reach leaderboard server.";
                Debug.LogException(ex);
                return result;
            }
        }
    }
}
