using UnityEngine;

namespace PinFootball.Runtime.Audio
{
    public class CrowdAudioManager : MonoBehaviour
    {
        public static CrowdAudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        public AudioSource ambientSource;
        public AudioSource reactionSource;

        [Header("Clips")]
        public AudioClip idleAmbience;
        public AudioClip intenseAmbience;
        public AudioClip goalCheer;
        public AudioClip missSigh;

        private float _intensity;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            if (ambientSource != null)
                PlayAmbience(idleAmbience);
        }

        public void SetIntensity(float intensity)
        {
            _intensity = Mathf.Clamp01(intensity);
            if (ambientSource == null) return;
            ambientSource.clip = _intensity > 0.7f ? intenseAmbience : idleAmbience;
            if (ambientSource.clip != null && !ambientSource.isPlaying) ambientSource.Play();
            
            // Crossfade or volume adjustment could be added here
            ambientSource.volume = 0.2f + (_intensity * 0.3f);
        }

        public void PlayGoalReaction()
        {
            if (reactionSource != null && goalCheer != null) reactionSource.PlayOneShot(goalCheer);
            SetIntensity(_intensity + 0.2f);
        }

        public void PlayMissReaction()
        {
            if (reactionSource != null && missSigh != null) reactionSource.PlayOneShot(missSigh);
        }

        private void PlayAmbience(AudioClip clip)
        {
            ambientSource.clip = clip;
            ambientSource.loop = true;
            if (clip != null) ambientSource.Play();
        }
    }
}
