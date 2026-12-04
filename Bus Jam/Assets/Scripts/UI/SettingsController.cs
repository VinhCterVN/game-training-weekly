using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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

        [Header("Slider Visuals")]
        [SerializeField] private Color masterFillColor = new Color(1f, 0.78f, 0.22f, 1f);
        [SerializeField] private Color soundFillColor = new Color(0.28f, 0.88f, 0.45f, 1f);
        [SerializeField] private Color musicFillColor = new Color(0.22f, 0.82f, 1f, 1f);
        [SerializeField] private Color mutedFillColor = new Color(0.43f, 0.49f, 0.61f, 1f);
        [SerializeField] private Color activeValueColor = new Color(1f, 0.91f, 0.54f, 1f);
        [SerializeField] private Color mutedValueColor = new Color(0.55f, 0.63f, 0.76f, 1f);
        [SerializeField] private float handlePressScale = 1.16f;

        private bool _handleFeedbackBound;

        private void Awake()
        {
            BindHandleFeedback(masterSlider);
            BindHandleFeedback(soundSlider);
            BindHandleFeedback(musicSlider);
            _handleFeedbackBound = true;
        }

        private void OnEnable()
        {
            if (!_handleFeedbackBound)
            {
                BindHandleFeedback(masterSlider);
                BindHandleFeedback(soundSlider);
                BindHandleFeedback(musicSlider);
                _handleFeedbackBound = true;
            }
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
            ResetHandleScale(masterSlider);
            ResetHandleScale(soundSlider);
            ResetHandleScale(musicSlider);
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

            SyncSlider(masterSlider, masterValueLabel, masterVol, masterVol > MuteThreshold, masterFillColor);
            SyncSlider(soundSlider, soundValueLabel, soundVol, soundOn, soundFillColor);
            SyncSlider(musicSlider, musicValueLabel, musicVol, musicOn, musicFillColor);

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
            SyncSlider(soundSlider, soundValueLabel, SettingsManager.SoundVolume, value, soundFillColor);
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
            SyncSlider(musicSlider, musicValueLabel, SettingsManager.MusicVolume, value, musicFillColor);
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
            bool active = value > MuteThreshold;
            UpdateVolumeLabel(masterValueLabel, value, active);
            ApplySliderVisual(masterSlider, masterFillColor, active);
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
            ApplySliderVisual(soundSlider, soundFillColor, shouldBeOn);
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
            ApplySliderVisual(musicSlider, musicFillColor, shouldBeOn);
        }

        private void SyncSlider(Slider slider, TMP_Text label, float volume, bool enabled, Color activeFill)
        {
            float display = enabled ? volume : 0f;
            if (slider != null) slider.SetValueWithoutNotify(display);
            bool active = enabled && display > MuteThreshold;
            UpdateVolumeLabel(label, display, active);
            ApplySliderVisual(slider, activeFill, active);
        }

        private void UpdateVolumeLabel(TMP_Text label, float volume, bool active)
        {
            if (label == null) return;
            int percent = active ? Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f) : 0;
            label.text = $"{percent}%";
            label.color = active ? activeValueColor : mutedValueColor;
        }

        private void ApplySliderVisual(Slider slider, Color activeFill, bool active)
        {
            if (slider == null) return;
            if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fill))
                fill.color = active ? activeFill : mutedFillColor;
            if (slider.handleRect != null && slider.handleRect.TryGetComponent(out Image handle))
                handle.color = active ? activeFrameColor : inactiveFrameColor;
        }

        private void BindHandleFeedback(Slider slider)
        {
            if (slider == null || slider.handleRect == null) return;
            var trigger = slider.gameObject.GetComponent<EventTrigger>() ?? slider.gameObject.AddComponent<EventTrigger>();
            AddTrigger(trigger, EventTriggerType.PointerDown, () => AnimateHandle(slider.handleRect, handlePressScale, Ease.OutBack));
            AddTrigger(trigger, EventTriggerType.PointerUp, () => AnimateHandle(slider.handleRect, 1f, Ease.OutSine));
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action callback)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => callback());
            trigger.triggers.Add(entry);
        }

        private void AnimateHandle(RectTransform handle, float targetScale, Ease ease)
        {
            if (handle == null) return;
            handle.DOKill();
            handle.DOScale(targetScale, 0.1f).SetEase(ease).SetUpdate(true).SetLink(handle.gameObject);
        }

        private static void ResetHandleScale(Slider slider)
        {
            if (slider == null || slider.handleRect == null) return;
            slider.handleRect.DOKill();
            slider.handleRect.localScale = Vector3.one;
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
