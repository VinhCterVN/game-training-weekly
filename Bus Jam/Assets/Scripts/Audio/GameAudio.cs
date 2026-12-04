using UnityEngine;
using UnityEngine.Audio;

namespace BusJam
{
    public class GameAudio : MonoBehaviour
    {
        private const float DefaultSfxVolume = 0.36f;
        private const float DefaultBgmVolume = 0.09f;

        [SerializeField] private AudioConfig config;

        private AudioSource _uiSource;
        private AudioSource _gameplaySource;
        private AudioSource _bgmSource;
        private AudioClip[] _clips;
        private bool[] _isProceduralClip;
        private bool _isPausedMix;

        public bool Muted => !SettingsManager.IsSoundOn;
        public bool IsPausedMix => _isPausedMix;
        public AudioConfig Config => config;

        public void Initialize(AudioConfig audioConfig = null)
        {
            if (audioConfig != null) config = audioConfig;
            if (config == null) config = Resources.Load<AudioConfig>("AudioConfig");

            if (config != null && config.HasMixer)
            {
                // Unscaled time keeps snapshot crossfades working while Time.timeScale == 0 during pause.
                config.Mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;
            }

            _uiSource = CreateSource(loop: false, config != null ? config.GetOutputGroup(AudioBus.Ui) : null);
            _gameplaySource = CreateSource(loop: false, config != null ? config.GetOutputGroup(AudioBus.Gameplay) : null);
            _bgmSource = CreateSource(loop: true, config != null ? config.GetOutputGroup(AudioBus.Bgm) : null);

            if (config != null && config.Bgm != null)
            {
                _bgmSource.clip = config.Bgm;
            }

            int cueCount = System.Enum.GetValues(typeof(Cue)).Length;
            _clips = new AudioClip[cueCount];
            _isProceduralClip = new bool[cueCount];
            for (int i = 0; i < cueCount; i++)
            {
                var cue = (Cue)i;
                var clip = config != null ? config.GetClip(cue) : null;
                if (clip != null)
                {
                    _clips[i] = clip;
                    _isProceduralClip[i] = false;
                }
                else
                {
                    _clips[i] = Synthesize(cue);
                    _isProceduralClip[i] = true;
                }
            }

            SettingsManager.Changed -= ApplySettings;
            SettingsManager.Changed += ApplySettings;
            ApplySettings();
            SetPausedMix(false, instant: true);
        }

        public void Toggle()
        {
            SettingsManager.SetSound(!SettingsManager.IsSoundOn);
        }

        public void Play(Cue cue, float volumeScale = 1f)
        {
            if (!SettingsManager.IsSoundOn) return;

            var source = GetSourceForCue(cue);
            if (source == null) return;

            if (config != null && config.GetClip(cue) != null)
            {
                config.Play(cue, source, volumeScale);
            }
            else if (_clips != null && (int)cue < _clips.Length && _clips[(int)cue] != null)
            {
                bool routedThroughMixer = config != null && config.HasMixer && source.outputAudioMixerGroup != null;
                float scale = routedThroughMixer
                    ? Mathf.Clamp01(volumeScale)
                    : DefaultSfxVolume * SettingsManager.SoundVolume * SettingsManager.MasterVolume * Mathf.Clamp01(volumeScale);
                source.PlayOneShot(_clips[(int)cue], scale);
            }

            EnsureBgmPlayingIfEnabled();
        }

        public void SetPausedMix(bool paused, bool instant = false)
        {
            _isPausedMix = paused;
            if (config == null || !config.HasMixer) return;

            var target = paused ? config.PausedSnapshot : config.NormalSnapshot;
            if (target == null) return;

            float duration = instant ? 0f : config.SnapshotTransitionDuration;
            target.TransitionTo(duration);
        }

        public void TransitionToSnapshot(AudioMixerSnapshot snapshot, float duration = -1f)
        {
            if (snapshot == null) return;
            float time = duration >= 0f ? duration : (config != null ? config.SnapshotTransitionDuration : 0.25f);
            snapshot.TransitionTo(time);
        }

        public bool SetBusVolume(string exposedParameter, float linearVolume)
        {
            if (config == null || !config.HasMixer || string.IsNullOrEmpty(exposedParameter)) return false;
            return config.Mixer.SetFloat(exposedParameter, AudioMixerUtility.LinearToDecibels(linearVolume));
        }

        public void ApplySettings()
        {
            bool soundOn = SettingsManager.IsSoundOn;
            bool musicOn = SettingsManager.IsMusicOn;
            float masterVol = SettingsManager.MasterVolume;
            float soundVol = SettingsManager.SoundVolume;
            float musicVol = SettingsManager.MusicVolume;

            float baseSfx = config != null ? config.SfxVolume : DefaultSfxVolume;
            float baseBgm = config != null ? config.BgmVolume : DefaultBgmVolume;

            if (config != null && config.HasMixer)
            {
                var mixer = config.Mixer;
                mixer.SetFloat(config.MasterVolumeParam, AudioMixerUtility.LinearToDecibels(masterVol));
                mixer.SetFloat(config.BgmVolumeParam, AudioMixerUtility.ComputeChannelDecibels(musicOn, musicVol, baseBgm));
                mixer.SetFloat(config.SfxVolumeParam, AudioMixerUtility.ComputeChannelDecibels(soundOn, soundVol, baseSfx));
                mixer.SetFloat(config.UiVolumeParam, AudioMixerUtility.MaxDb);
                mixer.SetFloat(config.GameplayVolumeParam, AudioMixerUtility.MaxDb);

                if (_uiSource != null) _uiSource.volume = 1f;
                if (_gameplaySource != null) _gameplaySource.volume = 1f;
                if (_bgmSource != null) _bgmSource.volume = 1f;
            }
            else
            {
                if (_uiSource != null) _uiSource.volume = soundOn ? masterVol * soundVol * baseSfx : 0f;
                if (_gameplaySource != null) _gameplaySource.volume = soundOn ? masterVol * soundVol * baseSfx : 0f;
                if (_bgmSource != null) _bgmSource.volume = musicOn ? masterVol * musicVol * baseBgm : 0f;
            }

            if (_uiSource != null) _uiSource.mute = !soundOn;
            if (_gameplaySource != null) _gameplaySource.mute = !soundOn;
            if (_bgmSource != null)
            {
                _bgmSource.mute = !musicOn;
                if (musicOn)
                {
                    EnsureBgmPlayingIfEnabled();
                }
                else if (_bgmSource.isPlaying)
                {
                    _bgmSource.Pause();
                }
            }
        }

        private AudioSource CreateSource(bool loop, AudioMixerGroup outputGroup)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = 1f;
            source.outputAudioMixerGroup = outputGroup;
            return source;
        }

        private AudioSource GetSourceForCue(Cue cue)
        {
            return AudioMixerUtility.GetBusForCue(cue) == AudioBus.Ui ? _uiSource : _gameplaySource;
        }

        private void EnsureBgmPlayingIfEnabled()
        {
            if (_bgmSource == null || _bgmSource.clip == null) return;
            if (SettingsManager.IsMusicOn && !_bgmSource.isPlaying)
                _bgmSource.Play();
        }

        private void OnDestroy()
        {
            SettingsManager.Changed -= ApplySettings;
            if (_clips != null)
            {
                for (int i = 0; i < _clips.Length; i++)
                {
                    if (_isProceduralClip != null && _isProceduralClip[i] && _clips[i] != null)
                    {
                        Destroy(_clips[i]);
                    }
                }
            }

            if (_bgmSource != null && _bgmSource.clip != null && (config == null || _bgmSource.clip != config.Bgm))
            {
                Destroy(_bgmSource.clip);
            }
        }

        // Original lightweight synthesized cues, allocated once during startup as fallback when clips are unassigned.
        private static AudioClip Synthesize(Cue cue)
        {
            int rate = 22050;
            float duration = cue == Cue.Win ? 1.1f : cue == Cue.Lose ? .65f : cue == Cue.Engine ? .55f : cue == Cue.Purchase ? .38f : .15f;
            var data = new float[Mathf.CeilToInt(rate * duration)];
            float phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, p = t / duration;
                float hz = cue == Cue.Coin ? 1320 : cue == Cue.Tap ? 650 :
                    cue == Cue.Honk ? 330 :
                    cue == Cue.Step ? 950 :
                    cue == Cue.Bump ? 110 : 220;
                if (cue == Cue.Engine) hz = Mathf.Lerp(70, 220, p);
                if (cue == Cue.Win) hz = new[] { 523f, 659f, 784f, 1046f }[Mathf.Min(3, (int)(p * 4))];
                if (cue == Cue.Lose) hz = Mathf.Lerp(310, 130, p);
                if (cue == Cue.Purchase) hz = p < 0.42f ? 1174.66f : 1567.98f;
                phase += hz * 2 * Mathf.PI / rate;
                float envelope = Mathf.Min(t * 70, 1) * Mathf.Pow(1 - p, 1.5f);
                data[i] = (Mathf.Sin(phase) + .23f * Mathf.Sin(phase * 2)) * envelope * .6f;
            }

            var clip = AudioClip.Create(cue.ToString(), data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
