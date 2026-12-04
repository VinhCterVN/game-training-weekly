using UnityEngine;
using UnityEngine.Audio;

namespace BusJam
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "Bus Jam/Audio Config")]
    public class AudioConfig : ScriptableObject
    {
        [Header("SFX Cues")]
        [SerializeField] private AudioClip _tap;
        [SerializeField] private AudioClip _honk;
        [SerializeField] private AudioClip _engine;
        [SerializeField] private AudioClip _step;
        [SerializeField] private AudioClip _bump;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _lose;
        [SerializeField] private AudioClip _coin;
        [SerializeField] private AudioClip _purchase;

        [Header("Music")]
        [SerializeField] private AudioClip _bgm;

        [Header("Volume Settings")]
        [Range(0f, 1f)] [SerializeField] private float _sfxVolume = 0.36f;
        [Range(0f, 1f)] [SerializeField] private float _bgmVolume = 0.09f;

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private AudioMixerGroup _masterGroup;
        [SerializeField] private AudioMixerGroup _bgmGroup;
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;
        [SerializeField] private AudioMixerGroup _gameplayGroup;

        [Header("Mixer Snapshots")]
        [SerializeField] private AudioMixerSnapshot _normalSnapshot;
        [SerializeField] private AudioMixerSnapshot _pausedSnapshot;
        [Min(0f)] [SerializeField] private float _snapshotTransitionDuration = 0.25f;

        [Header("Exposed Parameter Names")]
        [SerializeField] private string _masterVolumeParam = AudioMixerUtility.MasterVolumeParam;
        [SerializeField] private string _bgmVolumeParam = AudioMixerUtility.BgmVolumeParam;
        [SerializeField] private string _sfxVolumeParam = AudioMixerUtility.SfxVolumeParam;
        [SerializeField] private string _uiVolumeParam = AudioMixerUtility.UiVolumeParam;
        [SerializeField] private string _gameplayVolumeParam = AudioMixerUtility.GameplayVolumeParam;

        public float SfxVolume => _sfxVolume;
        public float BgmVolume => _bgmVolume;
        public AudioClip Bgm => _bgm;

        public AudioMixer Mixer => _mixer;
        public bool HasMixer => _mixer != null;
        public AudioMixerGroup MasterGroup => _masterGroup;
        public AudioMixerGroup BgmGroup => _bgmGroup;
        public AudioMixerGroup SfxGroup => _sfxGroup;
        public AudioMixerGroup UiGroup => _uiGroup != null ? _uiGroup : _sfxGroup;
        public AudioMixerGroup GameplayGroup => _gameplayGroup != null ? _gameplayGroup : _sfxGroup;

        public AudioMixerSnapshot NormalSnapshot => _normalSnapshot;
        public AudioMixerSnapshot PausedSnapshot => _pausedSnapshot;
        public float SnapshotTransitionDuration => _snapshotTransitionDuration;

        public string MasterVolumeParam => string.IsNullOrEmpty(_masterVolumeParam) ? AudioMixerUtility.MasterVolumeParam : _masterVolumeParam;
        public string BgmVolumeParam => string.IsNullOrEmpty(_bgmVolumeParam) ? AudioMixerUtility.BgmVolumeParam : _bgmVolumeParam;
        public string SfxVolumeParam => string.IsNullOrEmpty(_sfxVolumeParam) ? AudioMixerUtility.SfxVolumeParam : _sfxVolumeParam;
        public string UiVolumeParam => string.IsNullOrEmpty(_uiVolumeParam) ? AudioMixerUtility.UiVolumeParam : _uiVolumeParam;
        public string GameplayVolumeParam => string.IsNullOrEmpty(_gameplayVolumeParam) ? AudioMixerUtility.GameplayVolumeParam : _gameplayVolumeParam;

        public AudioClip GetClip(Cue cue) => cue switch
        {
            Cue.Tap => _tap,
            Cue.Honk => _honk,
            Cue.Engine => _engine,
            Cue.Step => _step,
            Cue.Bump => _bump,
            Cue.Win => _win,
            Cue.Lose => _lose,
            Cue.Coin => _coin,
            Cue.Purchase => _purchase,
            _ => null
        };

        public AudioMixerGroup GetOutputGroup(AudioBus bus) => bus switch
        {
            AudioBus.Bgm => _bgmGroup,
            AudioBus.Ui => UiGroup,
            _ => GameplayGroup
        };

        public AudioMixerGroup GetOutputGroup(Cue cue) => GetOutputGroup(AudioMixerUtility.GetBusForCue(cue));

        public void Play(Cue cue, AudioSource source = null, float volumeScale = 1f)
        {
            if (!SettingsManager.IsSoundOn) return;
            var clip = GetClip(cue);
            if (clip == null) return;

            if (source != null)
            {
                // Avoid double-attenuation when the AudioSource is already routed through the mixer.
                bool routedThroughMixer = HasMixer && source.outputAudioMixerGroup != null;
                float volume = routedThroughMixer
                    ? Mathf.Clamp01(volumeScale)
                    : _sfxVolume * SettingsManager.SoundVolume * SettingsManager.MasterVolume * Mathf.Clamp01(volumeScale);
                source.PlayOneShot(clip, volume);
            }
            else
            {
                float volume = _sfxVolume * SettingsManager.SoundVolume * SettingsManager.MasterVolume * Mathf.Clamp01(volumeScale);
                AudioSource.PlayClipAtPoint(clip, Vector3.zero, volume);
            }
        }

        public void Play(AudioSource source, Cue cue, float volumeScale = 1f)
        {
            Play(cue, source, volumeScale);
        }

        public void PlayMusic(AudioSource source)
        {
            if (source == null || _bgm == null) return;
            if (source.outputAudioMixerGroup == null && _bgmGroup != null)
                source.outputAudioMixerGroup = _bgmGroup;

            bool routedThroughMixer = HasMixer && source.outputAudioMixerGroup != null;
            source.clip = _bgm;
            source.loop = true;
            source.volume = routedThroughMixer
                ? 1f
                : _bgmVolume * SettingsManager.MusicVolume * SettingsManager.MasterVolume;

            if (SettingsManager.IsMusicOn && !source.isPlaying)
                source.Play();
        }
    }
}
