using UnityEngine;

namespace WW1GrandStrategy.Core
{

    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string PrefMuted = "WW1_AudioMuted";
        private const string PrefBgmVol = "WW1_BgmVolume";
        private const string PrefSfxVol = "WW1_SfxVolume";

        [SerializeField] private GameAssetBank assetBank;

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;

        public bool IsMuted { get; private set; }
        public float BgmVolume { get; private set; } = 0.25f;
        public float SfxVolume { get; private set; } = 0.85f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
            BgmVolume = PlayerPrefs.GetFloat(PrefBgmVol, 0.25f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.85f);

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;

            ApplyVolumes();
        }

        private void Start()
        {
            if (assetBank == null) assetBank = GameAssetBank.Instance;
            PlayBgm("bgm_ww1_march_loop");
        }

        public void AssignAssetBank(GameAssetBank bank)
        {
            if (bank != null) assetBank = bank;
        }

        public void PlayBgm(string clipKey)
        {
            if (assetBank == null) assetBank = GameAssetBank.Instance;
            if (assetBank == null || _bgmSource == null) return;

            var clip = assetBank.GetAudio(clipKey);
            if (clip == null) return;
            if (_bgmSource.clip == clip && _bgmSource.isPlaying) return;

            _bgmSource.clip = clip;
            ApplyVolumes();
            _bgmSource.Play();
        }

        public void PlaySfx(string clipKey, float volumeScale = 1f)
        {
            if (IsMuted || _sfxSource == null) return;
            if (assetBank == null) assetBank = GameAssetBank.Instance;
            if (assetBank == null) return;

            var clip = assetBank.GetAudio(clipKey);
            if (clip != null)
                _sfxSource.PlayOneShot(clip, Mathf.Clamp01(SfxVolume * volumeScale));
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetVolumes(float bgm, float sfx)
        {
            BgmVolume = Mathf.Clamp01(bgm);
            SfxVolume = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_bgmSource != null)
            {
                _bgmSource.mute = IsMuted;
                _bgmSource.volume = BgmVolume;
            }
            if (_sfxSource != null)
            {
                _sfxSource.mute = IsMuted;
                _sfxSource.volume = SfxVolume;
            }
        }
    }
}
