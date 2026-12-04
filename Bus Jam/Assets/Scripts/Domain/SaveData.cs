using UnityEngine;

namespace BusJam
{
    // Single owner of persisted player progress. UI never touches these; it is only handed values to display.
    public static class SaveData
    {
        private const string LevelKey = "BusJam.Level";
        private const string CoinsKey = "BusJam.Coins";
        private const string BalanceCentsKey = "BusJam.BalanceCents";
        private const string OfferPurchasedPrefix = "BusJam.OfferPurchased.";
        public const int DefaultBalanceCents = 1000;

        public static int Level
        {
            get => PlayerPrefs.GetInt(LevelKey, 0);
            set { PlayerPrefs.SetInt(LevelKey, value); PlayerPrefs.Save(); }
        }

        public static int Coins
        {
            get => PlayerPrefs.GetInt(CoinsKey, 0);
            set { PlayerPrefs.SetInt(CoinsKey, value); PlayerPrefs.Save(); }
        }

        public static int BalanceCents
        {
            get => PlayerPrefs.GetInt(BalanceCentsKey, DefaultBalanceCents);
            set { PlayerPrefs.SetInt(BalanceCentsKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static bool IsOfferPurchased(string offerId) =>
            !string.IsNullOrEmpty(offerId) && PlayerPrefs.GetInt(OfferPurchasedPrefix + offerId, 0) != 0;

        public static void MarkOfferPurchased(string offerId)
        {
            if (string.IsNullOrEmpty(offerId)) return;
            PlayerPrefs.SetInt(OfferPurchasedPrefix + offerId, 1);
            PlayerPrefs.Save();
        }
    }
}
