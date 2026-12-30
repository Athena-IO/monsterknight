using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Creates and joins 2-player online sessions using Unity Multiplayer Services + Relay (free tier).
    /// With NGO installed, WithRelayNetwork() starts Netcode automatically — do NOT call NetworkManager.StartHost/StartClient manually.
    /// </summary>
    public class RelayHostJoin : MonoBehaviour
    {
        [Min(2)]
        [SerializeField] private int maxPlayers = 2;

        public ISession CurrentSession { get; private set; }
        public string CurrentJoinCode => CurrentSession != null ? CurrentSession.Code : string.Empty;
        public bool IsBusy { get; private set; }
        public bool IsHost => CurrentSession != null && CurrentSession.IsHost;

        public event Action<string> OnSessionStarted;
        public event Action OnSessionLeft;
        public event Action<string> OnError;

        /// <summary>
        /// Initializes Unity Services and signs in anonymously if not already signed in.
        /// </summary>
        public async Task<bool> EnsureInitializedAsync()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                ReportError($"Auth/Init failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Hosts a new 2-player session backed by Unity Relay and exposes its 6-character join code.
        /// </summary>
        public async Task<string> HostMatchAsync()
        {
            if (IsBusy)
            {
                return string.Empty;
            }

            IsBusy = true;
            try
            {
                if (!await EnsureInitializedAsync())
                {
                    return string.Empty;
                }

                SessionOptions options = new SessionOptions
                {
                    MaxPlayers = maxPlayers,
                    IsPrivate = false,
                    IsLocked = false
                }.WithRelayNetwork();

                CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                string code = CurrentJoinCode;
                OnSessionStarted?.Invoke(code);
                return code;
            }
            catch (Exception ex)
            {
                ReportError($"Host failed: {ex.Message}");
                return string.Empty;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Joins an existing session using its join code.
        /// </summary>
        public async Task<bool> JoinMatchAsync(string joinCode)
        {
            if (IsBusy)
            {
                return false;
            }

            string cleanCode = (joinCode ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cleanCode))
            {
                ReportError("Join code is empty.");
                return false;
            }

            IsBusy = true;
            try
            {
                if (!await EnsureInitializedAsync())
                {
                    return false;
                }

                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(cleanCode);
                OnSessionStarted?.Invoke(CurrentJoinCode);
                return true;
            }
            catch (Exception ex)
            {
                ReportError($"Join failed: {ex.Message}");
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Cleanly leaves the current session (deletes it if hosting).
        /// </summary>
        public async Task LeaveSessionAsync()
        {
            if (CurrentSession == null)
            {
                return;
            }

            IsBusy = true;
            try
            {
                ISession sessionToLeave = CurrentSession;
                CurrentSession = null;

                if (sessionToLeave.IsHost && sessionToLeave is IHostSession hostSession)
                {
                    await hostSession.DeleteAsync();
                }
                else
                {
                    await sessionToLeave.LeaveAsync();
                }

                OnSessionLeft?.Invoke();
            }
            catch (Exception ex)
            {
                ReportError($"Leave failed: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async void OnDestroy()
        {
            if (CurrentSession != null)
            {
                await LeaveSessionAsync();
            }
        }

        private void ReportError(string message)
        {
            Debug.LogError($"[RelayHostJoin] {message}");
            OnError?.Invoke(message);
        }
    }
}
