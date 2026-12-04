using UnityEngine;

namespace PCBuilder2D
{
    /// <summary>
    /// Постоянный менеджер звука: эффекты интерфейса/сборки и зацикленный шум кулеров.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource fanLoopSource;

        private AudioClip clickClip;
        private AudioClip installClip;
        private AudioClip removeClip;
        private AudioClip errorClip;
        private AudioClip postOkClip;
        private AudioClip postFailClip;
        private AudioClip victoryClip;
        private AudioClip fanLoopClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.volume = 0.72f;

            fanLoopSource = gameObject.AddComponent<AudioSource>();
            fanLoopSource.playOnAwake = false;
            fanLoopSource.loop = true;
            fanLoopSource.volume = 0.25f;

            LoadClips();
            IsMuted = PlayerPrefs.GetInt("PCBuilder_Muted", 0) == 1;
            ApplyMute();
        }

        private void LoadClips()
        {
            clickClip = Resources.Load<AudioClip>("Audio/sfx_click");
            installClip = Resources.Load<AudioClip>("Audio/sfx_install");
            removeClip = Resources.Load<AudioClip>("Audio/sfx_remove");
            errorClip = Resources.Load<AudioClip>("Audio/sfx_error");
            postOkClip = Resources.Load<AudioClip>("Audio/sfx_post_ok");
            postFailClip = Resources.Load<AudioClip>("Audio/sfx_post_fail");
            victoryClip = Resources.Load<AudioClip>("Audio/sfx_victory");
            fanLoopClip = Resources.Load<AudioClip>("Audio/loop_fans");
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt("PCBuilder_Muted", IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMute();
        }

        private void ApplyMute()
        {
            if (sfxSource != null) sfxSource.mute = IsMuted;
            if (fanLoopSource != null) fanLoopSource.mute = IsMuted;
        }

        public void PlayClick() => PlayOneShot(clickClip);
        public void PlayInstall() => PlayOneShot(installClip);
        public void PlayRemove() => PlayOneShot(removeClip);
        public void PlayError() => PlayOneShot(errorClip);
        public void PlayPostSuccess() => PlayOneShot(postOkClip);
        public void PlayPostFail() => PlayOneShot(postFailClip);
        public void PlayVictory() => PlayOneShot(victoryClip);

        public void SetFanLoopActive(bool active)
        {
            if (fanLoopSource == null || fanLoopClip == null) return;
            if (active)
            {
                if (!fanLoopSource.isPlaying)
                {
                    fanLoopSource.clip = fanLoopClip;
                    fanLoopSource.Play();
                }
            }
            else
            {
                if (fanLoopSource.isPlaying)
                {
                    fanLoopSource.Stop();
                }
            }
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (clip != null && sfxSource != null && !IsMuted)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
