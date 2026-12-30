using System;
using Fusion;
using MonsterKnight.Network;
using UnityEngine;

namespace MonsterKnight.Match
{
    /// <summary>
    /// Tracks the locked Best-of-3 match loop (First to 2 Duel Wins, max 9 waves total) under Photon Fusion 2.
    /// </summary>
    public class BestOfThreeMatchTracker : NetworkBehaviour
    {
        public const int PointsToWinMatch = 2;
        public const int WavesPerRound = 3;
        public const int MaxTotalWaves = 9;

        [Networked, OnChangedRender(nameof(OnScoreNetChanged))]
        private int NetP1Score { get; set; }

        [Networked, OnChangedRender(nameof(OnScoreNetChanged))]
        private int NetP2Score { get; set; }

        [Networked, OnChangedRender(nameof(OnRoundNetChanged))]
        private int NetCurrentRound { get; set; } = 1;

        public FusionNetValue<int> Player1Score { get; private set; }
        public FusionNetValue<int> Player2Score { get; private set; }
        public FusionNetValue<int> CurrentRound { get; private set; }

        public bool IsSpawned => Object != null && Object.IsValid;
        public bool IsServer => IsSpawned && Object.HasStateAuthority;

        public event Action<int, int, int> OnScoreOrRoundChanged;

        private void Awake()
        {
            EnsureWrappers();
        }

        public override void Spawned()
        {
            EnsureWrappers();

            if (Object.HasStateAuthority)
            {
                NetP1Score = 0;
                NetP2Score = 0;
                NetCurrentRound = 1;
            }

            Player1Score.SyncBaseline();
            Player2Score.SyncBaseline();
            CurrentRound.SyncBaseline();
            OnScoreOrRoundChanged?.Invoke(Player1Score.Value, Player2Score.Value, CurrentRound.Value);
        }

        private void EnsureWrappers()
        {
            if (Player1Score == null) Player1Score = new FusionNetValue<int>(() => IsSpawned ? NetP1Score : 0, 0);
            if (Player2Score == null) Player2Score = new FusionNetValue<int>(() => IsSpawned ? NetP2Score : 0, 0);
            if (CurrentRound == null) CurrentRound = new FusionNetValue<int>(() => IsSpawned ? NetCurrentRound : 1, 1);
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
        /// Records a duel outcome on MasterClient. Returns TRUE when a player reached 2 wins (Match Over!).
        /// </summary>
        public bool RecordDuelResultServer(ulong winnerClientId, bool isDraw)
        {
            if (!IsServer || !IsSpawned)
            {
                return false;
            }

            if (!isDraw)
            {
                bool winnerIsP1 = NetworkKnightOwner.TryGetByPlayerId(winnerClientId, out NetworkKnightOwner winnerKnight)
                    ? (bool)winnerKnight.IsFirstPlayer
                    : (Runner != null && Runner.LocalPlayer.IsValid && winnerClientId == (ulong)Runner.LocalPlayer.PlayerId);

                if (winnerIsP1)
                {
                    NetP1Score++;
                }
                else
                {
                    NetP2Score++;
                }
            }

            bool matchOver = NetP1Score >= PointsToWinMatch || NetP2Score >= PointsToWinMatch;
            if (!matchOver && NetCurrentRound < 3)
            {
                NetCurrentRound++;
            }

            OnScoreNetChanged();
            OnRoundNetChanged();
            return matchOver;
        }

        /// <summary>
        /// Resets match scores back to 0-0 / Round 1 (for full Rematch).
        /// </summary>
        public void ResetMatchScoresServer()
        {
            if (!IsServer || !IsSpawned)
            {
                return;
            }

            NetP1Score = 0;
            NetP2Score = 0;
            NetCurrentRound = 1;
            OnScoreNetChanged();
            OnRoundNetChanged();
        }

        private void OnScoreNetChanged()
        {
            Player1Score?.NotifyIfChanged();
            Player2Score?.NotifyIfChanged();
            OnScoreOrRoundChanged?.Invoke(NetP1Score, NetP2Score, NetCurrentRound);
        }

        private void OnRoundNetChanged()
        {
            CurrentRound?.NotifyIfChanged();
            OnScoreOrRoundChanged?.Invoke(NetP1Score, NetP2Score, NetCurrentRound);
        }
    }
}
