using UnityEngine;

namespace BusJam
{
    public enum AudioBus
    {
        Bgm,
        Ui,
        Gameplay
    }

    public static class AudioMixerUtility
    {
        public const float MinDb = -80f;
        public const float MaxDb = 0f;
        public const float MinLinear = 0.0001f;

        public const string MasterVolumeParam = "MasterVolume";
        public const string BgmVolumeParam = "BgmVolume";
        public const string SfxVolumeParam = "SfxVolume";
        public const string UiVolumeParam = "UiVolume";
        public const string GameplayVolumeParam = "GameplayVolume";

        public static float LinearToDecibels(float linear)
        {
            float clamped = Mathf.Clamp01(linear);
            if (clamped <= MinLinear) return MinDb;
            return Mathf.Clamp(Mathf.Log10(clamped) * 20f, MinDb, MaxDb);
        }

        public static float DecibelsToLinear(float decibels)
        {
            if (decibels <= MinDb) return 0f;
            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        }

        public static float ComputeChannelDecibels(bool enabled, float userVolume, float baseMixVolume = 1f)
        {
            if (!enabled) return MinDb;
            return LinearToDecibels(Mathf.Clamp01(userVolume) * Mathf.Clamp01(baseMixVolume));
        }

        public static AudioBus GetBusForCue(Cue cue) => cue switch
        {
            Cue.Tap => AudioBus.Ui,
            Cue.Coin => AudioBus.Ui,
            Cue.Purchase => AudioBus.Ui,
            _ => AudioBus.Gameplay
        };
    }
}
