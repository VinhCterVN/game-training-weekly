using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BusJam
{
    public sealed class SettingsController : MonoBehaviour
    {
        private const float MuteThreshold = 0.001f;

        [SerializeField] private Toggle sound;
        [SerializeField] private Toggle music;
        [SerializeField] private Toggle haptic;

        [Header("Volume Sliders")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider soundSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TMP_Text masterValueLabel;
        [SerializeField] private TMP_Text soundValueLabel;
        [SerializeField] private TMP_Text musicValueLabel;

        [Header("Toggle Visuals")]
        [SerializeField] private Image soundFrame;
        [SerializeField] private Image musicFrame;
        [SerializeField] private Image hapticFrame;
        [SerializeField] private Image soundIcon;
        [SerializeField] private Image musicIcon;
        [SerializeField] private Image hapticIcon;
        [SerializeField] private Color activeFrameColor = Color.white;
        [SerializeField] private Color inactiveFrameColor = new Color(0.55f, 0.58f, 0.65f, 1f);
        [SerializeField] private Color activeIconColor = Color.white;
        [SerializeField] private Color inactiveIconColor = new Color(0.75f, 0.78f, 0.82f, 0.55f);

        private void OnEnable()
        {
            SyncState();
            if (sound != null) sound.onValueChanged.AddListener(OnSoundChanged);
            if (music != null) music.onValueChanged.AddListener(OnMusicChanged);
            if (haptic != null) haptic.onValueChanged.AddListener(OnHapticChanged);
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            if (soundSlider != null) soundSlider.onValueChanged.AddListener(OnSoundVolumeChanged);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        private void OnDisable()
        {
            if (sound != null) sound.onValueChanged.RemoveListener(OnSoundChanged);
            if (music != null) music.onValueChanged.RemoveListener(OnMusicChanged);
            if (haptic != null) haptic.onValueChanged.RemoveListener(OnHapticChanged);
            if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            if (soundSlider != null) soundSlider.onValueChanged.RemoveListener(OnSoundVolumeChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        }

        private void SyncState()
        {
            bool soundOn = SettingsManager.IsSoundOn;
            bool musicOn = SettingsManager.IsMusicOn;
            bool hapticOn = SettingsManager.IsHapticOn;
            float masterVol = SettingsManager.MasterVolume;
            float soundVol = SettingsManager.SoundVolume;
            float musicVol = SettingsManager.MusicVolume;

            if (sound != null) sound.SetIsOnWithoutNotify(soundOn);
            if (music != null) music.SetIsOnWithoutNotify(musicOn);
            if (haptic != null) haptic.SetIsOnWithoutNotify(hapticOn);

            SyncSlider(masterSlider, masterValueLabel, masterVol, true);
            SyncSlider(soundSlider, soundValueLabel, soundVol, soundOn);
            SyncSlider(musicSlider, musicValueLabel, musicVol, musicOn);

            ApplyVisual(soundFrame, soundIcon, soundOn);
            ApplyVisual(musicFrame, musicIcon, musicOn);
            ApplyVisual(hapticFrame, hapticIcon, hapticOn);
        }

        private void OnSoundChanged(bool value)
        {
            if (value && SettingsManager.SoundVolume <= MuteThreshold)
            {
                SettingsManager.SetSoundVolume(1f);
            }
            SettingsManager.SetSound(value);
            ApplyVisual(soundFrame, soundIcon, value);
            SyncSlider(soundSlider, soundValueLabel, SettingsManager.SoundVolume, value);
            Feedback();
        }

        private void OnMusicChanged(bool value)
        {
            if (value && SettingsManager.MusicVolume <= MuteThreshold)
            {
                SettingsManager.SetMusicVolume(1f);
            }
            SettingsManager.SetMusic(value);
            ApplyVisual(musicFrame, musicIcon, value);
            SyncSlider(musicSlider, musicValueLabel, SettingsManager.MusicVolume, value);
            Feedback();
        }

        private void OnHapticChanged(bool value)
        {
            SettingsManager.SetHaptic(value);
            ApplyVisual(hapticFrame, hapticIcon, value);
            Feedback();
        }

        private void OnMasterVolumeChanged(float value)
        {
            SettingsManager.SetMasterVolume(value);
            UpdateVolumeLabel(masterValueLabel, value, true);
        }

        private void OnSoundVolumeChanged(float value)
        {
            bool shouldBeOn = value > MuteThreshold;
            SettingsManager.SetSoundVolume(value);
            if (SettingsManager.IsSoundOn != shouldBeOn)
            {
                SettingsManager.SetSound(shouldBeOn);
                if (sound != null) sound.SetIsOnWithoutNotify(shouldBeOn);
                ApplyVisual(soundFrame, soundIcon, shouldBeOn);
            }
            UpdateVolumeLabel(soundValueLabel, value, shouldBeOn);
        }

        private void OnMusicVolumeChanged(float value)
        {
            bool shouldBeOn = value > MuteThreshold;
            SettingsManager.SetMusicVolume(value);
            if (SettingsManager.IsMusicOn != shouldBeOn)
            {
                SettingsManager.SetMusic(shouldBeOn);
                if (music != null) music.SetIsOnWithoutNotify(shouldBeOn);
                ApplyVisual(musicFrame, musicIcon, shouldBeOn);
            }
            UpdateVolumeLabel(musicValueLabel, value, shouldBeOn);
        }

        private static void SyncSlider(Slider slider, TMP_Text label, float volume, bool enabled)
        {
            float display = enabled ? volume : 0f;
            if (slider != null) slider.SetValueWithoutNotify(display);
            UpdateVolumeLabel(label, display, enabled);
        }

        private static void UpdateVolumeLabel(TMP_Text label, float volume, bool enabled)
        {
            if (label == null) return;
            int percent = enabled ? Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f) : 0;
            label.text = $"{percent}%";
        }

        private void ApplyVisual(Image frame, Image icon, bool isOn)
        {
            if (frame != null) frame.color = isOn ? activeFrameColor : inactiveFrameColor;
            if (icon != null) icon.color = isOn ? activeIconColor : inactiveIconColor;
        }

        private void Feedback()
        {
            var ui = GetComponentInParent<GameUI>();
            if (ui != null) ui.ClickFeedback();
        }
    }
}
