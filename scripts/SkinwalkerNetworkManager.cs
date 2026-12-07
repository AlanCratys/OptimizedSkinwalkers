namespace SkinwalkersCompat
{
    using System;
    using System.Collections.Generic;
    using Unity.Collections;
    using Unity.Netcode;
    using UnityEngine;

    public class SkinwalkerNetworkManager : MonoBehaviour
    {
        private const string SYNC_CONFIG_MSG = "SkinwalkersCompat_SyncConfig";
        private const string REQUEST_CONFIG_MSG = "SkinwalkersCompat_RequestConfig";

        public Dictionary<Type, bool> EnemyEnabledDict { get; } = new();
        public bool InsideModdedEnemies { get; private set; }
        public bool OutsideModdedEnemies { get; private set; }
        public bool DayTimeModdedEnemies { get; private set; }
        public bool NightTimeModdedEnemies { get; private set; }
        public bool UnspecifiedModdedEnemies { get; private set; }
        public float VoiceLineFrequency { get; private set; }
        public string ModdedEnemiesWhitelistRaw { get; private set; } = "";
        public string ModdedEnemiesBlacklistRaw { get; private set; } = "";
        public HashSet<string> ModdedEnemiesWhitelist { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ModdedEnemiesBlacklist { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

        public static SkinwalkerNetworkManager Instance { get; private set; }

        private bool isRegisteredWithNetcode;
        private bool isHostingSession;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            LoadLocalConfig();
        }

        public void InitializeForLobby()
        {
            UnregisterNetcodeHandlers();
            LoadLocalConfig();
            RegisterNetcodeHandlers();
        }

        public void CleanupForMenu()
        {
            UnregisterNetcodeHandlers();
            if (SkinwalkerModPersistent.Instance != null)
            {
                SkinwalkerModPersistent.Instance.ClearCache();
            }
        }

        private void OnDestroy()
        {
            UnregisterNetcodeHandlers();

            if (SkinwalkerModPersistent.Instance != null)
            {
                SkinwalkerModPersistent.Instance.ClearCache();
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LoadLocalConfig()
        {
            VoiceLineFrequency = SkinwalkerConfig.VoiceLineFrequency.Value;
            InsideModdedEnemies = SkinwalkerConfig.InsideModdedEnemies.Value;
            OutsideModdedEnemies = SkinwalkerConfig.OutsideModdedEnemies.Value;
            DayTimeModdedEnemies = SkinwalkerConfig.DayTimeModdedEnemies.Value;
            NightTimeModdedEnemies = SkinwalkerConfig.NightTimeModdedEnemies.Value;
            UnspecifiedModdedEnemies = SkinwalkerConfig.UnspecifiedModdedEnemies.Value;
            ModdedEnemiesWhitelistRaw = SkinwalkerConfig.ModdedEnemiesWhitelist.Value ?? "";
            ModdedEnemiesBlacklistRaw = SkinwalkerConfig.ModdedEnemiesBlacklist.Value ?? "";
            ModdedEnemiesWhitelist = SkinwalkerConfig.ParseEnemyNameList(ModdedEnemiesWhitelistRaw);
            ModdedEnemiesBlacklist = SkinwalkerConfig.ParseEnemyNameList(ModdedEnemiesBlacklistRaw);

            EnemyEnabledDict.Clear();
            foreach (EnemyConfigEntry entry in SkinwalkerConfig.EnemyEntries.Values)
            {
                EnemyEnabledDict[entry.EnemyType] = entry.configEntry.Value;
            }

            SkinwalkerLogger.Log($"Loaded local Skinwalker config (Frequency={VoiceLineFrequency}, Enemies={EnemyEnabledDict.Count})");
        }

        private void RegisterNetcodeHandlers()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || nm.CustomMessagingManager == null)
            {
                SkinwalkerLogger.LogWarning("NetworkManager not ready; using local config only.");
                return;
            }

            isHostingSession = nm.IsServer || nm.IsHost || (GameNetworkManager.Instance != null && GameNetworkManager.Instance.isHostingGame);

            if (isHostingSession)
            {
                nm.CustomMessagingManager.RegisterNamedMessageHandler(REQUEST_CONFIG_MSG, OnClientRequestedConfig);
                nm.OnClientConnectedCallback += OnClientConnected;
                isRegisteredWithNetcode = true;
                SkinwalkerLogger.Log("Host registered Skinwalker config sync handler.");
            }
            else if (nm.IsClient)
            {
                nm.CustomMessagingManager.RegisterNamedMessageHandler(SYNC_CONFIG_MSG, OnHostConfigReceived);
                isRegisteredWithNetcode = true;
                RequestConfigFromHost(nm);
            }
        }

        private void UnregisterNetcodeHandlers()
        {
            if (!isRegisteredWithNetcode)
            {
                return;
            }

            isRegisteredWithNetcode = false;
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            if (isHostingSession)
            {
                nm.OnClientConnectedCallback -= OnClientConnected;
                nm.CustomMessagingManager?.UnregisterNamedMessageHandler(REQUEST_CONFIG_MSG);
            }
            else
            {
                nm.CustomMessagingManager?.UnregisterNamedMessageHandler(SYNC_CONFIG_MSG);
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || clientId == nm.LocalClientId)
            {
                return;
            }

            SendConfigToClient(nm, clientId);
        }

        private void OnClientRequestedConfig(ulong senderClientId, FastBufferReader reader)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
            {
                return;
            }

            SendConfigToClient(nm, senderClientId);
        }

        private void RequestConfigFromHost(NetworkManager nm)
        {
            try
            {
                using FastBufferWriter writer = new(4, Allocator.Temp);
                writer.WriteValueSafe((byte)1);
                nm.CustomMessagingManager.SendNamedMessage(REQUEST_CONFIG_MSG, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
                SkinwalkerLogger.Log("Client requested Skinwalker config from host.");
            }
            catch (Exception ex)
            {
                SkinwalkerLogger.LogWarning($"Failed to request Skinwalker config from host: {ex.Message}");
            }
        }

        private void SendConfigToClient(NetworkManager nm, ulong clientId)
        {
            try
            {
                using FastBufferWriter writer = new(2048, Allocator.Temp, 65536);
                writer.WriteValueSafe(VoiceLineFrequency);
                writer.WriteValueSafe(InsideModdedEnemies);
                writer.WriteValueSafe(OutsideModdedEnemies);
                writer.WriteValueSafe(DayTimeModdedEnemies);
                writer.WriteValueSafe(NightTimeModdedEnemies);
                writer.WriteValueSafe(UnspecifiedModdedEnemies);
                writer.WriteValueSafe(ModdedEnemiesWhitelistRaw ?? "");
                writer.WriteValueSafe(ModdedEnemiesBlacklistRaw ?? "");
                writer.WriteValueSafe(EnemyEnabledDict.Count);

                foreach (KeyValuePair<Type, bool> kvp in EnemyEnabledDict)
                {
                    writer.WriteValueSafe(kvp.Key.Name);
                    writer.WriteValueSafe(kvp.Value);
                }

                nm.CustomMessagingManager.SendNamedMessage(SYNC_CONFIG_MSG, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
                SkinwalkerLogger.Log($"Sent Skinwalker config to client {clientId}.");
            }
            catch (Exception ex)
            {
                SkinwalkerLogger.LogWarning($"Failed to send Skinwalker config to client {clientId}: {ex.Message}");
            }
        }

        private void OnHostConfigReceived(ulong senderClientId, FastBufferReader reader)
        {
            if (senderClientId != NetworkManager.ServerClientId)
            {
                return;
            }

            try
            {
                reader.ReadValueSafe(out float frequency);
                reader.ReadValueSafe(out bool inside);
                reader.ReadValueSafe(out bool outside);
                reader.ReadValueSafe(out bool daytime);
                reader.ReadValueSafe(out bool nighttime);
                reader.ReadValueSafe(out bool unspecified);
                reader.ReadValueSafe(out string whitelistRaw);
                reader.ReadValueSafe(out string blacklistRaw);
                reader.ReadValueSafe(out int enemyCount);

                if (enemyCount < 0 || enemyCount > 512)
                {
                    SkinwalkerLogger.LogWarning($"Ignored Skinwalker config sync with invalid enemyCount={enemyCount}.");
                    return;
                }

                VoiceLineFrequency = frequency;
                InsideModdedEnemies = inside;
                OutsideModdedEnemies = outside;
                DayTimeModdedEnemies = daytime;
                NightTimeModdedEnemies = nighttime;
                UnspecifiedModdedEnemies = unspecified;
                ModdedEnemiesWhitelistRaw = whitelistRaw ?? "";
                ModdedEnemiesBlacklistRaw = blacklistRaw ?? "";
                ModdedEnemiesWhitelist = SkinwalkerConfig.ParseEnemyNameList(ModdedEnemiesWhitelistRaw);
                ModdedEnemiesBlacklist = SkinwalkerConfig.ParseEnemyNameList(ModdedEnemiesBlacklistRaw);

                Dictionary<string, Type> typeByName = new(SkinwalkerConfig.EnemyEntries.Count);
                foreach (Type enemyType in SkinwalkerConfig.EnemyEntries.Keys)
                {
                    typeByName[enemyType.Name] = enemyType;
                }

                for (int i = 0; i < enemyCount; i++)
                {
                    reader.ReadValueSafe(out string typeName);
                    reader.ReadValueSafe(out bool enabled);

                    if (typeByName.TryGetValue(typeName, out Type enemyType))
                    {
                        EnemyEnabledDict[enemyType] = enabled;
                    }
                }

                SkinwalkerLogger.Log($"Received Skinwalker config from host (Frequency={VoiceLineFrequency}, SyncedEnemies={enemyCount}).");
            }
            catch (Exception ex)
            {
                SkinwalkerLogger.LogWarning($"Failed to parse host Skinwalker config: {ex.Message}");
            }
        }
    }
}
