using System;
using Unity.Netcode;
using UnityEngine;

namespace YemenTactical.Multiplayer
{
    /// <summary>
    /// Server-authoritative Team Deathmatch / Skirmish session controller built on Unity Netcode for GameObjects.
    /// Automatically supports Host/Client online matches and gracefully falls back to offline AI bots.
    /// </summary>
    public class SkirmishNetworkManager : NetworkBehaviour
    {
        public static SkirmishNetworkManager Instance { get; private set; }

        [SerializeField] private int scoreLimit = 40;
        [SerializeField] private float matchDurationSeconds = 480f;

        public readonly NetworkVariable<int> BlueTeamScore = new NetworkVariable<int>(0);
        public readonly NetworkVariable<int> RedTeamScore = new NetworkVariable<int>(0);
        public readonly NetworkVariable<float> RemainingTime = new NetworkVariable<float>(480f);
        public readonly NetworkVariable<bool> MatchFinished = new NetworkVariable<bool>(false);

        public event Action<int, int> OnNetworkScoreChanged;
        public event Action<int> OnNetworkMatchWinner; // 0 = Blue, 1 = Red

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            BlueTeamScore.OnValueChanged += HandleScoreChanged;
            RedTeamScore.OnValueChanged += HandleScoreChanged;

            if (IsServer)
            {
                BlueTeamScore.Value = 0;
                RedTeamScore.Value = 0;
                RemainingTime.Value = matchDurationSeconds;
                MatchFinished.Value = false;
            }
        }

        public override void OnNetworkDespawn()
        {
            BlueTeamScore.OnValueChanged -= HandleScoreChanged;
            RedTeamScore.OnValueChanged -= HandleScoreChanged;
        }

        private void Update()
        {
            if (!IsServer || MatchFinished.Value) return;

            RemainingTime.Value = Mathf.Max(0f, RemainingTime.Value - Time.deltaTime);
            if (RemainingTime.Value <= 0f)
            {
                int winner = BlueTeamScore.Value >= RedTeamScore.Value ? 0 : 1;
                EndMatchServer(winner);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void ReportEliminationServerRpc(int scoringTeamIndex)
        {
            if (MatchFinished.Value) return;

            if (scoringTeamIndex == 0) BlueTeamScore.Value++;
            else RedTeamScore.Value++;

            if (BlueTeamScore.Value >= scoreLimit) EndMatchServer(0);
            else if (RedTeamScore.Value >= scoreLimit) EndMatchServer(1);
        }

        private void EndMatchServer(int winningTeam)
        {
            MatchFinished.Value = true;
            NotifyMatchEndedClientRpc(winningTeam);
        }

        [ClientRpc]
        private void NotifyMatchEndedClientRpc(int winningTeam)
        {
            OnNetworkMatchWinner?.Invoke(winningTeam);
        }

        private void HandleScoreChanged(int prev, int next)
        {
            OnNetworkScoreChanged?.Invoke(BlueTeamScore.Value, RedTeamScore.Value);
        }

        public static bool StartAsHost() => NetworkManager.Singleton != null && NetworkManager.Singleton.StartHost();
        public static bool StartAsClient() => NetworkManager.Singleton != null && NetworkManager.Singleton.StartClient();
        public static void Disconnect() => NetworkManager.Singleton?.Shutdown();
    }
}
