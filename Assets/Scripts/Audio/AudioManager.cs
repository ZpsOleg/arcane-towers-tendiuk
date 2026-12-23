using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Audio
{
    public enum SfxType
    {
        CardSelect,
        CardDeploy,
        MeleeHit,
        RangedShot,
        TowerShot,
        Fireball,
        FireballCharge,
        TeslaCharge,
        TeslaPulse,
        Heal,
        TowerDestroy,
        Victory,
        Defeat,
        Draw,
        InvalidClick
    }

    /// <summary>
    /// Centralized audio manager for background music and rate-limited SFX.
    /// Prevents audio spam during intense combat using per-clip cooldown tracking.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        private static bool s_hasPersistedMuteState;
        private static bool s_isMuted;
        private static bool s_isMusicMuted;
        private static bool s_isSfxMuted;

        [Header("Volumes")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.26f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.72f;
        [SerializeField] private bool isMuted;
        [SerializeField] private bool isMusicMuted;
        [SerializeField] private bool isSfxMuted;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Music")]
        [SerializeField] private AudioClip backgroundMusic;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip cardSelectClip;
        [SerializeField] private AudioClip cardDeployClip;
        [SerializeField] private AudioClip meleeHitClip;
        [SerializeField] private AudioClip rangedShotClip;
        [SerializeField] private AudioClip towerShotClip;
        [SerializeField] private AudioClip fireballClip;
        [SerializeField] private AudioClip fireballChargeClip;
        [SerializeField] private AudioClip teslaChargeClip;
        [SerializeField] private AudioClip teslaPulseClip;
        [SerializeField] private AudioClip healClip;
        [SerializeField] private AudioClip towerDestroyClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;
        [SerializeField] private AudioClip drawClip;
        [SerializeField] private AudioClip invalidClickClip;

        private readonly Dictionary<SfxType, float> lastPlayedUnscaled = new Dictionary<SfxType, float>();

        public bool IsMuted => isMuted || (isMusicMuted && isSfxMuted);
        public bool IsMusicMuted => isMuted || isMusicMuted;
        public bool IsSfxMuted => isMuted || isSfxMuted;
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (s_hasPersistedMuteState)
            {
                isMuted = s_isMuted;
                isMusicMuted = s_isMusicMuted;
                isSfxMuted = s_isSfxMuted;
            }
            else
            {
                SavePersistedMuteState();
            }
            EnsureSources();
            ApplyVolumes();
            StartBackgroundMusic();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void StartBackgroundMusic()
        {
            if (musicSource == null || backgroundMusic == null)
            {
                return;
            }

            if (musicSource.clip != backgroundMusic)
            {
                musicSource.clip = backgroundMusic;
            }

            musicSource.loop = true;
            musicSource.pitch = 1f;
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }

        public void StopBackgroundMusic()
        {
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Stop();
            }
        }

        public void SetDoubleTimeMusic(bool active)
        {
            if (musicSource != null)
            {
                musicSource.pitch = active ? 1.07f : 1f;
            }
        }

        public void ToggleMute()
        {
            isMuted = !isMuted;
            isMusicMuted = isMuted;
            isSfxMuted = isMuted;
            SavePersistedMuteState();
            ApplyVolumes();
        }

        public void ToggleMusicMute()
        {
            if (isMuted)
            {
                isMuted = false;
                isMusicMuted = false;
            }
            else
            {
                isMusicMuted = !isMusicMuted;
            }
            SavePersistedMuteState();
            ApplyVolumes();
        }

        public void ToggleSfxMute()
        {
            if (isMuted)
            {
                isMuted = false;
                isSfxMuted = false;
            }
            else
            {
                isSfxMuted = !isSfxMuted;
            }
            SavePersistedMuteState();
            ApplyVolumes();
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            isMusicMuted = muted;
            isSfxMuted = muted;
            SavePersistedMuteState();
            ApplyVolumes();
        }

        private void SavePersistedMuteState()
        {
            s_hasPersistedMuteState = true;
            s_isMuted = isMuted;
            s_isMusicMuted = isMusicMuted;
            s_isSfxMuted = isSfxMuted;
        }

        public void PlaySfx(SfxType type)
        {
            if (IsSfxMuted || sfxSource == null)
            {
                return;
            }

            AudioClip clip = GetClip(type);
            if (clip == null)
            {
                return;
            }

            float minInterval = GetMinRepeatInterval(type);
            float now = Time.unscaledTime;
            if (lastPlayedUnscaled.TryGetValue(type, out float lastTime) && (now - lastTime) < minInterval)
            {
                return;
            }

            lastPlayedUnscaled[type] = now;

            float volumeScale = GetVolumeScale(type);
            sfxSource.pitch = IsCombatSfx(type) ? Random.Range(0.95f, 1.05f) : 1f;
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
        }

        private void EnsureSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.loop = false;
                sfxSource.spatialBlend = 0f;
            }
        }

        private void ApplyVolumes()
        {
            if (musicSource != null)
            {
                musicSource.volume = IsMusicMuted ? 0f : musicVolume;
            }

            if (sfxSource != null)
            {
                sfxSource.volume = IsSfxMuted ? 0f : 1f;
            }
        }

        private AudioClip GetClip(SfxType type)
        {
            return type switch
            {
                SfxType.CardSelect => cardSelectClip,
                SfxType.CardDeploy => cardDeployClip,
                SfxType.MeleeHit => meleeHitClip,
                SfxType.RangedShot => rangedShotClip,
                SfxType.TowerShot => towerShotClip,
                SfxType.Fireball => fireballClip,
                SfxType.FireballCharge => fireballChargeClip,
                SfxType.TeslaCharge => teslaChargeClip,
                SfxType.TeslaPulse => teslaPulseClip,
                SfxType.Heal => healClip,
                SfxType.TowerDestroy => towerDestroyClip,
                SfxType.Victory => victoryClip,
                SfxType.Defeat => defeatClip,
                SfxType.Draw => drawClip,
                SfxType.InvalidClick => invalidClickClip,
                _ => null
            };
        }

        private static float GetMinRepeatInterval(SfxType type)
        {
            return type switch
            {
                SfxType.MeleeHit => 0.11f,
                SfxType.RangedShot => 0.10f,
                SfxType.TowerShot => 0.14f,
                SfxType.CardSelect => 0.05f,
                SfxType.InvalidClick => 0.15f,
                _ => 0.06f
            };
        }

        private static float GetVolumeScale(SfxType type)
        {
            return type switch
            {
                SfxType.MeleeHit => 0.65f,
                SfxType.RangedShot => 0.58f,
                SfxType.TowerShot => 0.72f,
                SfxType.CardSelect => 0.55f,
                SfxType.Fireball => 0.95f,
                SfxType.FireballCharge => 0.72f,
                SfxType.TeslaCharge => 0.68f,
                SfxType.TeslaPulse => 0.92f,
                SfxType.TowerDestroy => 1.0f,
                SfxType.Victory => 0.95f,
                SfxType.Defeat => 0.90f,
                _ => 0.80f
            };
        }

        private static bool IsCombatSfx(SfxType type)
        {
            return type == SfxType.MeleeHit || type == SfxType.RangedShot || type == SfxType.TowerShot;
        }
    }
}
