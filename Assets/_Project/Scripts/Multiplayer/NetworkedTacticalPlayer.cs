using Unity.Netcode;
using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Player;

namespace YemenTactical.Multiplayer
{
    /// <summary>
    /// Networked warrior wrapper for Online TDM/Skirmish. Enables local input/camera only for the owning client
    /// and routes damage through server-authoritative RPCs.
    /// </summary>
    public class NetworkedTacticalPlayer : NetworkBehaviour, IDamageable
    {
        [SerializeField] private TacticalPlayerController localController;
        [SerializeField] private CameraPerspectiveController localCameraController;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float maxHealth = 100f;

        public readonly NetworkVariable<int> TeamIndex = new NetworkVariable<int>(0);
        public readonly NetworkVariable<float> NetworkHealth = new NetworkVariable<float>(100f);

        public float CurrentHealth => NetworkHealth.Value;
        public float MaxHealth => maxHealth;
        public bool IsAlive => NetworkHealth.Value > 0f;

        public override void OnNetworkSpawn()
        {
            bool isLocal = IsOwner;
            if (localController != null) localController.enabled = isLocal;
            if (localCameraController != null) localCameraController.enabled = isLocal;
            if (playerCamera != null) playerCamera.enabled = isLocal;

            if (IsServer)
            {
                NetworkHealth.Value = maxHealth;
                TeamIndex.Value = (int)(OwnerClientId % 2);
            }
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet)
        {
            int attackerTeam = TeamIndex.Value == 0 ? 1 : 0;
            ApplyDamageServerRpc(amount, attackerTeam);
        }

        [ServerRpc(RequireOwnership = false)]
        private void ApplyDamageServerRpc(float amount, int attackerTeam)
        {
            if (NetworkHealth.Value <= 0f) return;

            NetworkHealth.Value = Mathf.Max(0f, NetworkHealth.Value - Mathf.Clamp(amount, 0f, 250f));
            if (NetworkHealth.Value <= 0f)
            {
                SkirmishNetworkManager.Instance?.ReportEliminationServerRpc(attackerTeam);
                Invoke(nameof(RespawnOnServer), 4f);
            }
        }

        private void RespawnOnServer()
        {
            if (!IsServer) return;
            NetworkHealth.Value = maxHealth;
        }
    }
}
