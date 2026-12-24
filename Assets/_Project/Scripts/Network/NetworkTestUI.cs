using UnityEngine;

namespace MonsterKnight.Network
{
    /// <summary>
    /// Minimal disposable OnGUI overlay for testing RelayHostJoin (Host, Join by Code, Leave).
    /// Replace with Track B's real Main Menu UI in Phase 3.
    /// </summary>
    public class NetworkTestUI : MonoBehaviour
    {
        [SerializeField] private RelayHostJoin relayHostJoin;
        [SerializeField] private Camera menuCamera;

        private string _joinCodeInput = string.Empty;
        private string _statusMessage = "Idle — click Host or enter a Join Code.";

        private void Awake()
        {
            if (relayHostJoin == null)
            {
                relayHostJoin = GetComponent<RelayHostJoin>();
            }
        }

        private void OnEnable()
        {
            if (relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted += HandleSessionStarted;
                relayHostJoin.OnSessionLeft += HandleSessionLeft;
                relayHostJoin.OnError += HandleError;
            }
        }

        private void OnDisable()
        {
            if (relayHostJoin != null)
            {
                relayHostJoin.OnSessionStarted -= HandleSessionStarted;
                relayHostJoin.OnSessionLeft -= HandleSessionLeft;
                relayHostJoin.OnError -= HandleError;
            }
        }

        private void HandleSessionStarted(string code)
        {
            _statusMessage = relayHostJoin.IsHost
                ? $"Hosting! Share Code: {code}"
                : $"Joined! Code: {code}";

            if (menuCamera != null)
            {
                menuCamera.gameObject.SetActive(false);
            }
        }

        private void HandleSessionLeft()
        {
            _statusMessage = "Left session.";
            if (menuCamera != null)
            {
                menuCamera.gameObject.SetActive(true);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleError(string message)
        {
            _statusMessage = $"ERROR: {message}";
        }

        private void OnGUI()
        {
            if (relayHostJoin == null)
            {
                GUI.Label(new Rect(16, 16, 400, 30), "Missing RelayHostJoin reference.");
                return;
            }

            GUILayout.BeginArea(new Rect(16, 16, 320, 220), GUI.skin.box);
            GUILayout.Label("MonsterKnight — Relay Test");
            GUILayout.Label(_statusMessage);

            if (relayHostJoin.CurrentSession == null)
            {
                GUI.enabled = !relayHostJoin.IsBusy;

                if (GUILayout.Button("Host Match (Arena A)", GUILayout.Height(30)))
                {
                    _statusMessage = "Creating Relay session...";
                    _ = relayHostJoin.HostMatchAsync();
                }

                GUILayout.Space(8);
                GUILayout.Label("Join Code:");
                _joinCodeInput = GUILayout.TextField(_joinCodeInput, 12);

                if (GUILayout.Button("Join Match (Arena B)", GUILayout.Height(30)))
                {
                    _statusMessage = "Joining session...";
                    _ = relayHostJoin.JoinMatchAsync(_joinCodeInput);
                }

                GUI.enabled = true;
            }
            else
            {
                GUILayout.Label($"Code: {relayHostJoin.CurrentJoinCode}");
                if (GUILayout.Button("Copy Join Code"))
                {
                    GUIUtility.systemCopyBuffer = relayHostJoin.CurrentJoinCode;
                }

                if (GUILayout.Button("Leave Match"))
                {
                    _statusMessage = "Leaving...";
                    _ = relayHostJoin.LeaveSessionAsync();
                }
            }

            GUILayout.EndArea();
        }
    }
}
