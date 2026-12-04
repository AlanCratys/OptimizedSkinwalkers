namespace OptimizedSkinwalkers
{
    using UnityEngine;
    using UnityEngine.SceneManagement;

    public static class SkinwalkerNetworkManagerHandler
    {
        private static GameObject networkManagerInstance;

        public static void OnSceneLoaded(Scene scene, LoadSceneMode _)
        {
            if (scene.name == "SampleSceneRelay")
            {
                EnsureInstance();
                SkinwalkerNetworkManager.Instance.InitializeForLobby();
            }
            else if (scene.name == "MainMenu" && SkinwalkerNetworkManager.Instance != null)
            {
                SkinwalkerNetworkManager.Instance.CleanupForMenu();
            }
        }

        private static void EnsureInstance()
        {
            if (SkinwalkerNetworkManager.Instance != null)
            {
                return;
            }

            if (networkManagerInstance != null)
            {
                Object.Destroy(networkManagerInstance);
                networkManagerInstance = null;
            }

            networkManagerInstance = new GameObject("SkinwalkerNetworkManager");
            networkManagerInstance.AddComponent<SkinwalkerNetworkManager>();
            networkManagerInstance.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(networkManagerInstance);

            SkinwalkerLogger.Log("Initialized SkinwalkerNetworkManager");
        }
    }
}
