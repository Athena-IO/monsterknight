using System;
using Unity.Netcode;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Tracks the locked Best-of-3 match loop (First to 2 Duel Wins, max 9 waves total):
    /// Round 1: Waves 1-3 -> Safe Shop -> Duel #1
    /// Round 2: Waves 4-6 -> Safe Shop -> Duel #2 (2-0 ends match)
    /// Round 3: Waves 7-9 -> Safe Shop -> Duel #3 (2-1 ends match)
    /// Upgrades, unlocked skills (1/2/3), and Sword Enchants persist across rounds until full Rematch.
    /// </summary>
    public class BestOfThreeMatchTracker : NetworkBehaviour
    {
        public const int PointsToWinMatch = 2;
        public const int WavesPerRound = 3;
        public const int MaxTotalWaves = 9;

        public readonly NetworkVariable<int> Player1Score = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Player2Score = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> CurrentRound = new NetworkVariable<int>(
            1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public event Action<int, int, int> OnScoreOrRoundChanged;

        public override void OnNetworkSpawn()
        {
            Player1Score.OnValueChanged -= NotifyChanged;
            Player2Score.OnValueChanged -= NotifyChanged;
            CurrentRound.OnValueChanged -= NotifyChanged;

            Player1Score.OnValueChanged += NotifyChanged;
            Player2Score.OnValueChanged += NotifyChanged;
            CurrentRound.OnValueChanged += NotifyChanged;
            OnScoreOrRoundChanged?.Invoke(Player1Score.Value, Player2Score.Value, CurrentRound.Value);
        }

        public override void OnNetworkDespawn()
        {
            Player1Score.OnValueChanged -= NotifyChanged;
            Player2Score.OnValueChanged -= NotifyChanged;
            CurrentRound.OnValueChanged -= NotifyChanged;
        }

        /// <summary>
        /// Global wave number range for the current round (e.g. Round 1 => 1..3, Round 2 => 4..6, Round 3 => 7..9).
        /// </summary>
        public void GetRoundWaveRange(out int firstWave, out int lastWave)
        {
            int r = Mathf.Clamp(CurrentRound.Value, 1, 3);
            firstWave = (r - 1) * WavesPerRound + 1;
            lastWave = r * WavesPerRound;
        }

        /// <summary>
        /// Records a duel outcome on the Server. Returns TRUE when a player reached 2 wins (Match Over!).
        /// If FALSE, advances to the next round (Waves 4-6 or 7-9) while keeping player upgrades/skills.
        /// </summary>
        public bool RecordDuelResultServer(ulong winnerClientId, bool isDraw)
        {
            if (!IsServer || NetworkManager == null)
            {
                return false;
            }

            if (!isDraw)
            {
                if (winnerClientId == NetworkManager.ServerClientId)
                {
                    Player1Score.Value++;
                }
                else
                {
                    Player2Score.Value++;
                }
            }

            bool matchOver = Player1Score.Value >= PointsToWinMatch || Player2Score.Value >= PointsToWinMatch;
            if (!matchOver && CurrentRound.Value < 3)
            {
                CurrentRound.Value++;
            }

            return matchOver;
        }

        /// <summary>
        /// Resets match scores back to 0-0 / Round 1 (for full Rematch).
        /// </summary>
        public void ResetMatchScoresServer()
        {
            if (!IsServer)
            {
                return;
            }

            Player1Score.Value = 0;
            Player2Score.Value = 0;
            CurrentRound.Value = 1;
        }

        private void NotifyChanged(int _, int __)
        {
            OnScoreOrRoundChanged?.Invoke(Player1Score.Value, Player2Score.Value, CurrentRound.Value);
        }
    }
}
