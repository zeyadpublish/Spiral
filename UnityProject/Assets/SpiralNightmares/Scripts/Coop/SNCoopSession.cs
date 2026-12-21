// Spiral Nightmares - co-op session hooks.
// Local co-op: two players on one keyboard. Online co-op: Netcode for GameObjects host/client (owner-authoritative movement).
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace SpiralNightmares
{
    public enum SNGameMode { Solo, LocalCoop, OnlineHost, OnlineClient }

    public class SNCoopSession : MonoBehaviour
    {
        public static SNCoopSession Instance { get; private set; }
        public SNGameMode mode = SNGameMode.Solo;
        public GameObject archerPrefab;
        public GameObject tinkererPrefab;
        public Transform spawnArcher;
        public Transform spawnTinkerer;
        public SNPlayerMotor archer;
        public SNPlayerMotor tinkerer;
        public SNCompanionAI companion;
        public ushort port = 7777;

        void Awake() { Instance = this; }

        void Start() { ApplyMode(mode); }

        public void ApplyMode(SNGameMode m)
        {
            mode = m;
            if (archer == null || tinkerer == null) return;
            switch (m)
            {
                case SNGameMode.Solo:
                    archer.localPlayerIndex = 0; archer.inputEnabled = true; archer.useExternalInput = false;
                    if (companion) { companion.active = true; companion.target = archer.transform; }
                    tinkerer.localPlayerIndex = -1;
                    break;
                case SNGameMode.LocalCoop:
                    archer.localPlayerIndex = 0; archer.inputEnabled = true;
                    tinkerer.localPlayerIndex = 1; tinkerer.inputEnabled = true; tinkerer.useExternalInput = false;
                    if (companion) companion.active = false;
                    break;
                case SNGameMode.OnlineHost:
                case SNGameMode.OnlineClient:
                    if (companion) companion.active = false;
                    break;
            }
        }

        public bool StartOnline(bool host, string address = "127.0.0.1")
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) { Debug.LogWarning("[SNCoop] No NetworkManager in scene"); return false; }
            var utp = nm.NetworkConfig.NetworkTransport as UnityTransport;
            if (utp) utp.SetConnectionData(address, port);
            bool ok = host ? nm.StartHost() : nm.StartClient();
            ApplyMode(host ? SNGameMode.OnlineHost : SNGameMode.OnlineClient);
            Debug.Log($"[SNCoop] StartOnline host={host} ok={ok}");
            return ok;
        }
    }
}
