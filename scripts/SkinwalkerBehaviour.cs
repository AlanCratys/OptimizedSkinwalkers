namespace SkinwalkersCompat
{
    using UnityEngine;

    public class SkinwalkerBehaviour : MonoBehaviour
    {
        private AudioSource audioSource;

        public const float PLAY_INTERVAL_MIN = 15f;
        public const float PLAY_INTERVAL_MAX = 40f;
        private const float MAX_DIST = 100f;

        private float nextTimeToPlayAudio;

        private EnemyAI ai;

        public void Initialize(EnemyAI ai)
        {
            this.ai = ai;
            audioSource = ai.creatureVoice;
            SetNextTime();
        }

        private void Update()
        {
            if (Time.time > nextTimeToPlayAudio)
            {
                AttemptPlaySound();
                SetNextTime();
            }
        }

        private void AttemptPlaySound()
        {
            if (StartOfRound.Instance == null ||
                StartOfRound.Instance.localPlayerController == null ||
                SkinwalkerModPersistent.Instance == null ||
                ai == null ||
                ai.isEnemyDead ||
                audioSource == null)
            {
                return;
            }

            if (ai is DressGirlAI girlAi)
            {
                if (girlAi.hauntingPlayer != StartOfRound.Instance.localPlayerController ||
                    (!girlAi.staringInHaunt && !girlAi.moveTowardsDestination))
                {
                    return;
                }
            }

            Vector3 listenerPosition;
            if (StartOfRound.Instance.localPlayerController.isPlayerDead)
            {
                if (StartOfRound.Instance.spectateCamera == null)
                {
                    return;
                }

                listenerPosition = StartOfRound.Instance.spectateCamera.transform.position;
            }
            else
            {
                listenerPosition = StartOfRound.Instance.localPlayerController.transform.position;
            }

            if (Vector3.Distance(listenerPosition, transform.position) < MAX_DIST &&
                SkinwalkerModPersistent.Instance.TryGetSample(out AudioClip sample, out bool shouldDestroyAfterPlay))
            {
                audioSource.PlayOneShot(sample);
                if (shouldDestroyAfterPlay)
                {
                    SkinwalkerModPersistent.Instance.ScheduleDestroyAfterPlayback(sample);
                }
            }
        }

        private void SetNextTime()
        {
            float frequency = SkinwalkerNetworkManager.Instance != null
                ? SkinwalkerNetworkManager.Instance.VoiceLineFrequency
                : SkinwalkerConfig.VoiceLineFrequency.Value;

            if (frequency <= 0f)
            {
                nextTimeToPlayAudio = float.PositiveInfinity;
                return;
            }

            float random = Random.Range(PLAY_INTERVAL_MIN, PLAY_INTERVAL_MAX);
            nextTimeToPlayAudio = Time.time + random / frequency;
        }
    }
}
