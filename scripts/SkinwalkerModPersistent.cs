namespace SkinwalkersCompat
{
    using Dissonance.Config;
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using UnityEngine;
    using UnityEngine.Networking;
    using static UnityEngine.Networking.UnityWebRequest;

    public class SkinwalkerModPersistent : MonoBehaviour
    {
        private const int MAX_CACHED_AUDIO = 200;

        private readonly List<AudioClip> cachedRecordedAudio = new();
        private readonly List<AudioClip> cachedCustomAudio = new();
        private readonly HashSet<Type> loggedModdedEnemyTypes = new();
        private readonly HashSet<string> inFlightAudioPaths = new(StringComparer.OrdinalIgnoreCase);
        private RoundManager roundManager;

        private bool isCleaningAudioCache;

        private string recordedAudioFolderPath;
        private string customAudioFolderPath;
        private bool recordedFolderCreated;
        private bool customFolderCreated;

        private int skinwalkerCheckedCount;
        private float nextTimeToCheckEnemies;
        private const float ENEMY_SCAN_INTERVAL = 0.5f;

        private float folderScanRate;
        private float nextTimeToCheckFolder;

        public static SkinwalkerModPersistent Instance { get; private set; }

        private bool IsVoiceRecordingEnabled => !(SkinwalkerConfig.AddCustomFiles.Value && SkinwalkerConfig.CustomSoundFrequency.Value >= SkinwalkerConfig.CUSTOM_SOUND_FREQUENCY_MAX);
        private bool AreCustomSoundsEnabled => SkinwalkerConfig.AddCustomFiles.Value && SkinwalkerConfig.CustomSoundFrequency.Value > SkinwalkerConfig.CUSTOM_SOUND_FREQUENCY_MIN;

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

            SkinwalkerLogger.Log("SkinwalkerModPersistent Initialized");
            SkinwalkerLogger.Log($"IsVoiceRecordingEnabled {IsVoiceRecordingEnabled}");
            SkinwalkerLogger.Log($"AreCustomSoundsEnabled {AreCustomSoundsEnabled}");

            transform.position = Vector3.zero;

            recordedAudioFolderPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Dissonance_Diagnostics"));
            customAudioFolderPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Custom_Sounds"));
            InitializeAudioFolders();

            folderScanRate = Mathf.Max(SkinwalkerConfig.DEFAULT_FOLDER_SCAN_INTERVAL, SkinwalkerConfig.TimeForFileCaching.Value);

            if (IsVoiceRecordingEnabled)
            {
                EnableRecording();
            }
        }

        private void Update()
        {
            if ((IsVoiceRecordingEnabled && !recordedFolderCreated) ||
                (AreCustomSoundsEnabled && !customFolderCreated))
            {
                return;
            }

            if (IsVoiceRecordingEnabled && Time.realtimeSinceStartup > nextTimeToCheckFolder)
            {
                nextTimeToCheckFolder = Time.realtimeSinceStartup + folderScanRate;
                ScanThenCacheWavFiles(recordedAudioFolderPath, cachedRecordedAudio, true);
            }

            HandleRoundManagerState();
            HandleSkinwalkerBehaviour();
        }

        private void OnApplicationQuit()
        {
            DisableRecording();

            if (!SkinwalkerConfig.KeepFilesBetweenSessions.Value && Directory.Exists(recordedAudioFolderPath))
            {
                try
                {
                    Directory.Delete(recordedAudioFolderPath, recursive: true);
                }
                catch (Exception ex)
                {
                    SkinwalkerLogger.LogWarning($"Could not clean up {recordedAudioFolderPath} on quit: {ex.Message}");
                }
            }
        }

        private void HandleRoundManagerState()
        {
            if (roundManager != RoundManager.Instance)
            {
                roundManager = RoundManager.Instance;
                skinwalkerCheckedCount = 0;
                nextTimeToCheckEnemies = 0f;
            }
        }

        private void HandleSkinwalkerBehaviour()
        {
            if (RoundManager.Instance == null || RoundManager.Instance.SpawnedEnemies == null)
            {
                return;
            }

            int enemiesCount = RoundManager.Instance.SpawnedEnemies.Count;
            if (enemiesCount == 0)
            {
                skinwalkerCheckedCount = 0;
                return;
            }

            bool countChanged = skinwalkerCheckedCount != enemiesCount;
            if (!countChanged && Time.realtimeSinceStartup < nextTimeToCheckEnemies)
            {
                return;
            }

            nextTimeToCheckEnemies = Time.realtimeSinceStartup + ENEMY_SCAN_INTERVAL;
            skinwalkerCheckedCount = enemiesCount;

            foreach (EnemyAI enemy in RoundManager.Instance.SpawnedEnemies)
            {
                if (enemy != null && IsEnemyEnabled(enemy) && !enemy.TryGetComponent<SkinwalkerBehaviour>(out _))
                {
                    enemy.gameObject.AddComponent<SkinwalkerBehaviour>().Initialize(enemy);
                }
            }
        }

        private void InitializeAudioFolders()
        {
            if (IsVoiceRecordingEnabled)
            {
                if (!Directory.Exists(recordedAudioFolderPath))
                {
                    Directory.CreateDirectory(recordedAudioFolderPath);
                }
                else if (!SkinwalkerConfig.KeepFilesBetweenSessions.Value)
                {
                    try
                    {
                        Directory.Delete(recordedAudioFolderPath, true);
                    }
                    catch (Exception ex)
                    {
                        SkinwalkerLogger.LogWarning($"Failed to clear previous recordings: {ex.Message}");
                    }

                    Directory.CreateDirectory(recordedAudioFolderPath);
                }
            }

            if (AreCustomSoundsEnabled)
            {
                if (!Directory.Exists(customAudioFolderPath))
                {
                    Directory.CreateDirectory(customAudioFolderPath);
                }
            }

            StartCoroutine(CheckForFolderCreation());
        }

        private IEnumerator CheckForFolderCreation()
        {
            while (IsVoiceRecordingEnabled && !recordedFolderCreated)
            {
                recordedFolderCreated = Directory.Exists(recordedAudioFolderPath);

                if (!recordedFolderCreated)
                {
                    yield return new WaitForSecondsRealtime(1f);
                }
            }

            while (AreCustomSoundsEnabled && !customFolderCreated)
            {
                customFolderCreated = Directory.Exists(customAudioFolderPath);

                if (customFolderCreated)
                {
                    ScanThenCacheWavFiles(customAudioFolderPath, cachedCustomAudio, false);
                }
                else
                {
                    yield return new WaitForSecondsRealtime(1f);
                }
            }
        }

        private void EnableRecording()
        {
            if (DebugSettings.Instance == null)
            {
                return;
            }

            DebugSettings.Instance.EnablePlaybackDiagnostics = true;
            DebugSettings.Instance.RecordFinalAudio = true;
        }

        private void ScanThenCacheWavFiles(string path, List<AudioClip> cacheList, bool deleteAfterCaching)
        {
            if (!Directory.Exists(path))
            {
                return;
            }

            string[] audioFilePaths = Directory.GetFiles(path, "*.wav");

            if (audioFilePaths.Length > 0)
            {
                StartCoroutine(CacheWavFile(audioFilePaths, cacheList, deleteAfterCaching));
            }
        }

        private bool IsEnemyEnabled(EnemyAI enemy)
        {
            if (enemy == null)
            {
                SkinwalkerLogger.LogError("enemy was null");
                return false;
            }

            SkinwalkerNetworkManager netManager = SkinwalkerNetworkManager.Instance;
            Type enemyType = enemy.GetType();

            HashSet<string> blacklist = netManager != null
                ? netManager.ModdedEnemiesBlacklist
                : SkinwalkerConfig.ParseEnemyNameList(SkinwalkerConfig.ModdedEnemiesBlacklist.Value);
            if (SkinwalkerConfig.MatchesEnemyNameSet(enemy, blacklist))
            {
                LogModdedEnemyOnce(enemy, false, "blacklist");
                return false;
            }

            HashSet<string> whitelist = netManager != null
                ? netManager.ModdedEnemiesWhitelist
                : SkinwalkerConfig.ParseEnemyNameList(SkinwalkerConfig.ModdedEnemiesWhitelist.Value);
            if (SkinwalkerConfig.MatchesEnemyNameSet(enemy, whitelist))
            {
                LogModdedEnemyOnce(enemy, true, "whitelist");
                return true;
            }

            if (netManager != null && netManager.EnemyEnabledDict.TryGetValue(enemyType, out bool syncedEnabled))
            {
                return syncedEnabled;
            }

            if (netManager == null && SkinwalkerConfig.EnemyEntries.TryGetValue(enemyType, out EnemyConfigEntry localEntry))
            {
                return localEntry.configEntry.Value;
            }

            bool insideAllowed = netManager != null ? netManager.InsideModdedEnemies : SkinwalkerConfig.InsideModdedEnemies.Value;
            bool outsideAllowed = netManager != null ? netManager.OutsideModdedEnemies : SkinwalkerConfig.OutsideModdedEnemies.Value;
            bool daytimeAllowed = netManager != null ? netManager.DayTimeModdedEnemies : SkinwalkerConfig.DayTimeModdedEnemies.Value;
            bool nighttimeAllowed = netManager != null ? netManager.NightTimeModdedEnemies : SkinwalkerConfig.NightTimeModdedEnemies.Value;
            bool unspecifiedAllowed = netManager != null ? netManager.UnspecifiedModdedEnemies : SkinwalkerConfig.UnspecifiedModdedEnemies.Value;

            bool enabled;
            if (enemy.enemyType != null)
            {
                if (enemy.enemyType.isOutsideEnemy && !outsideAllowed)
                {
                    enabled = false;
                }
                else if (!enemy.enemyType.isOutsideEnemy && !insideAllowed)
                {
                    enabled = false;
                }
                else if (enemy.enemyType.isDaytimeEnemy && !daytimeAllowed)
                {
                    enabled = false;
                }
                else if (!enemy.enemyType.isDaytimeEnemy && !nighttimeAllowed)
                {
                    enabled = false;
                }
                else
                {
                    enabled = true;
                }
            }
            else
            {
                enabled = unspecifiedAllowed;
            }

            LogModdedEnemyOnce(enemy, enabled, "category");
            return enabled;
        }

        private void LogModdedEnemyOnce(EnemyAI enemy, bool enabled, string source)
        {
            Type enemyType = enemy.GetType();
            if (SkinwalkerConfig.EnemyEntries.ContainsKey(enemyType) || !loggedModdedEnemyTypes.Add(enemyType))
            {
                return;
            }

            string enemyName = enemy.enemyType != null ? enemy.enemyType.enemyName : "<null>";
            SkinwalkerLogger.Log($"Modded enemy detected: enemyName='{enemyName}', type='{enemyType.Name}', fullName='{enemyType.FullName}' -> enabled={enabled} ({source})");
        }

        private IEnumerator CacheWavFile(string[] paths, List<AudioClip> referencedList, bool deleteAfterCaching)
        {
            foreach (string path in paths)
            {
                if (!File.Exists(path) || !inFlightAudioPaths.Add(path))
                {
                    continue;
                }

                try
                {
                    string fileUri = new Uri(Path.GetFullPath(path)).AbsoluteUri;
                    using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(fileUri, AudioType.WAV))
                    {
                        yield return request.SendWebRequest();

                        if (request.result != Result.Success)
                        {
                            SkinwalkerLogger.LogWarning($"Request failed for file at path: {path}\n Request Result: {request.result}");
                            continue;
                        }

                        AudioClip audioClip = DownloadHandlerAudioClip.GetContent(request);
                        if (audioClip != null)
                        {
                            if (!deleteAfterCaching || audioClip.length > 0.9f)
                            {
                                referencedList.Add(audioClip);
                            }
                            else
                            {
                                Destroy(audioClip);
                            }
                        }
                    }

                    if (deleteAfterCaching)
                    {
                        try
                        {
                            File.Delete(path);
                        }
                        catch (IOException)
                        {
                            // File may still be held open by Dissonance; it will be picked up on the next scan.
                        }
                        catch (Exception ex)
                        {
                            SkinwalkerLogger.LogWarning($"Failed to delete cached wav file {path}: {ex.Message}");
                        }
                    }
                }
                finally
                {
                    inFlightAudioPaths.Remove(path);
                }
            }

            if (!isCleaningAudioCache && cachedRecordedAudio.Count > MAX_CACHED_AUDIO)
            {
                StartCoroutine(CleanAudioCache());
            }
        }

        private void DisableRecording()
        {
            if (DebugSettings.Instance == null)
            {
                return;
            }

            DebugSettings.Instance.EnablePlaybackDiagnostics = false;
            DebugSettings.Instance.RecordFinalAudio = false;
        }

        public bool TryGetSample(out AudioClip audioClip)
        {
            audioClip = null;
            List<AudioClip> chosenList;
            bool removeOncePlayed;

            if (IsVoiceRecordingEnabled && AreCustomSoundsEnabled)
            {
                float random = UnityEngine.Random.Range(SkinwalkerConfig.CUSTOM_SOUND_FREQUENCY_MIN, SkinwalkerConfig.CUSTOM_SOUND_FREQUENCY_MAX + 1);
                removeOncePlayed = random > SkinwalkerConfig.CustomSoundFrequency.Value;
                chosenList = removeOncePlayed ? cachedRecordedAudio : cachedCustomAudio;

                if (chosenList.Count == 0)
                {
                    removeOncePlayed = !removeOncePlayed;
                    chosenList = removeOncePlayed ? cachedRecordedAudio : cachedCustomAudio;
                }
            }
            else if (IsVoiceRecordingEnabled)
            {
                chosenList = cachedRecordedAudio;
                removeOncePlayed = true;
            }
            else
            {
                chosenList = cachedCustomAudio;
                removeOncePlayed = false;
            }

            if (chosenList.Count == 0)
            {
                return false;
            }

            int index = UnityEngine.Random.Range(0, chosenList.Count);
            audioClip = chosenList[index];

            if (removeOncePlayed)
            {
                chosenList.RemoveAt(index);
            }

            if (audioClip == null)
            {
                SkinwalkerLogger.LogWarning("TryGetSample.audioClip was null");
                return false;
            }

            return true;
        }

        private IEnumerator CleanAudioCache()
        {
            isCleaningAudioCache = true;

            while (cachedRecordedAudio.Count > MAX_CACHED_AUDIO)
            {
                int removeIndex = UnityEngine.Random.Range(0, cachedRecordedAudio.Count);
                AudioClip clip = cachedRecordedAudio[removeIndex];
                cachedRecordedAudio.RemoveAt(removeIndex);
                if (clip != null)
                {
                    Destroy(clip);
                }
                yield return null;
            }

            isCleaningAudioCache = false;
        }

        public void ClearCache()
        {
            foreach (AudioClip clip in cachedRecordedAudio)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }

            cachedRecordedAudio.Clear();
        }
    }
}
