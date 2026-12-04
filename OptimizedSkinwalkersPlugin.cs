namespace OptimizedSkinwalkers
{
    using BepInEx;
    using Dissonance;
    using System;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    // PluginInfo's values are set based on the .csproj values:
    // AssemblyName AND Version
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class OptimizedSkinwalkersPlugin : BaseUnityPlugin
    {
        public static OptimizedSkinwalkersPlugin Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            SkinwalkerLogger.Initialize(PluginInfo.PLUGIN_GUID);
            SkinwalkerLogger.Log($"SKINWALKER MOD STARTING UP {PluginInfo.PLUGIN_VERSION}");

            SkinwalkerConfig.InitConfig(Config);

            if (SkinwalkerConfig.VoiceLineFrequency.Value <= 0f)
            {
                SkinwalkerLogger.LogWarning("VoiceLineFrequency set to <= 0. Aborting mod initialization");
                return;
            }

            CreateSkinwalkerModPersistent();
            SetDissonanceLogLevel();

            SceneManager.sceneLoaded += SkinwalkerNetworkManagerHandler.OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SkinwalkerNetworkManagerHandler.OnSceneLoaded;
        }

        private void SetDissonanceLogLevel()
        {
            foreach (LogCategory category in Enum.GetValues(typeof(LogCategory)))
            {
                if (category == LogCategory.Core)
                {
                    continue;
                }

                Logs.SetLogLevel(category, Dissonance.LogLevel.Error);
            }
        }

        private void CreateSkinwalkerModPersistent()
        {
            GameObject modPersistent = new("Skinwalker Mod");
            modPersistent.AddComponent<SkinwalkerModPersistent>();
            modPersistent.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(modPersistent);
        }
    }
}
