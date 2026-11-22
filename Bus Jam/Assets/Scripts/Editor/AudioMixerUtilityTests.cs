#if UNITY_EDITOR
using NUnit.Framework;

namespace BusJam.Editor
{
    public sealed class AudioMixerUtilityTests
    {
        [Test]
        public void LinearToDecibels_ClampsZeroAndNegativeToSilenceFloor()
        {
            Assert.AreEqual(AudioMixerUtility.MinDb, AudioMixerUtility.LinearToDecibels(0f), 0.001f);
            Assert.AreEqual(AudioMixerUtility.MinDb, AudioMixerUtility.LinearToDecibels(-0.5f), 0.001f);
            Assert.AreEqual(AudioMixerUtility.MinDb, AudioMixerUtility.LinearToDecibels(AudioMixerUtility.MinLinear), 0.001f);
        }

        [Test]
        public void LinearToDecibels_ReturnsZeroDbAtFullScaleAndAbove()
        {
            Assert.AreEqual(0f, AudioMixerUtility.LinearToDecibels(1f), 0.001f);
            Assert.AreEqual(0f, AudioMixerUtility.LinearToDecibels(2f), 0.001f);
        }

        [Test]
        public void LinearToDecibels_MatchesLogarithmicScaleAtHalfAmplitude()
        {
            // 20 * log10(0.5) ~= -6.0206 dB
            Assert.AreEqual(-6.0206f, AudioMixerUtility.LinearToDecibels(0.5f), 0.01f);
        }

        [Test]
        public void DecibelsToLinear_RoundTripsInteriorValues()
        {
            float[] samples = { 0.05f, 0.25f, 0.5f, 0.75f, 1f };
            foreach (float expected in samples)
            {
                float db = AudioMixerUtility.LinearToDecibels(expected);
                float actual = AudioMixerUtility.DecibelsToLinear(db);
                Assert.AreEqual(expected, actual, 0.001f);
            }
            Assert.AreEqual(0f, AudioMixerUtility.DecibelsToLinear(AudioMixerUtility.MinDb), 0.0001f);
        }

        [Test]
        public void ComputeChannelDecibels_ReturnsMinDbWhenDisabled()
        {
            Assert.AreEqual(AudioMixerUtility.MinDb, AudioMixerUtility.ComputeChannelDecibels(false, 1f, 1f), 0.001f);
        }

        [Test]
        public void ComputeChannelDecibels_MultipliesUserAndBaseMixVolume()
        {
            float expected = AudioMixerUtility.LinearToDecibels(0.5f * 0.36f);
            float actual = AudioMixerUtility.ComputeChannelDecibels(true, 0.5f, 0.36f);
            Assert.AreEqual(expected, actual, 0.001f);
        }

        [Test]
        public void GetBusForCue_RoutesUiAndGameplayCuesSeparately()
        {
            Assert.AreEqual(AudioBus.Ui, AudioMixerUtility.GetBusForCue(Cue.Tap));
            Assert.AreEqual(AudioBus.Ui, AudioMixerUtility.GetBusForCue(Cue.Coin));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Honk));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Engine));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Step));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Bump));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Win));
            Assert.AreEqual(AudioBus.Gameplay, AudioMixerUtility.GetBusForCue(Cue.Lose));
        }
    }
}
#endif
