// Spiral Nightmares - co-op session hooks.
// Local co-op: two players on one keyboard/gamepads. Online co-op: Netcode for GameObjects host/client (owner-authoritative movement).
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SpiralNightmares
{
    public class SNNetworkPlayer : NetworkBehaviour
    {
        public SNRole role;
        public float sendRate = 20f;
        readonly NetworkVariable<Vector3> netPos = new NetworkVariable<Vector3>();
        readonly NetworkVariable<Quaternion> netRot = new NetworkVariable<Quaternion>(Quaternion.identity);
        SNPlayerMotor motor;
        float nextSend;

        void Awake() { motor = GetComponent<SNPlayerMotor>(); }

        public override void OnNetworkSpawn()
        {
            // Host owns the Archer, the first client owns the Tinkerer.
            bool mine = (role == SNRole.Archer && IsServer && OwnerClientId == NetworkManager.ServerClientId && NetworkManager.ConnectedClientsIds.Count <= 1)
                        || (role == SNRole.Tinkerer && !IsServer);
            if (IsServer && role == SNRole.Tinkerer && NetworkManager.ConnectedClientsIds.Count > 1)
            {
                foreach (var id in NetworkManager.ConnectedClientsIds)
                    if (id != NetworkManager.ServerClientId) { NetworkObject.ChangeOwnership(id); break; }
            }
            if (motor)
            {
                motor.inputEnabled = IsOwner || mine;
                motor.localPlayerIndex = 0;
            }
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner)
            {
                if (Time.time >= nextSend) { nextSend = Time.time + 1f / sendRate; SubmitStateServerRpc(transform.position, transform.rotation); }
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, netPos.Value, 12f * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, netRot.Value, 12f * Time.deltaTime);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void SubmitStateServerRpc(Vector3 p, Quaternion r) { netPos.Value = p; netRot.Value = r; }
    }
}
