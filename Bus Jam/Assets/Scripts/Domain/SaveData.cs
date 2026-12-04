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
        private const string VehicleSetOwnedPrefix = "BusJam.VehicleSetOwned.";
        private const string EquippedCarSetKey = "BusJam.EquippedCarSet";
        private const string EquippedBusSetKey = "BusJam.EquippedBusSet";
        public const int DefaultBalanceCents = 1000;
        public const string DefaultVehicleSetId = "default";
        public const int VehicleSetPriceCoins = 3500;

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

        public static bool IsVehicleSetOwned(string setId)
        {
            if (string.IsNullOrEmpty(setId) || setId == DefaultVehicleSetId) return true;
            return PlayerPrefs.GetInt(VehicleSetOwnedPrefix + setId, 0) != 0;
        }

        public static void MarkVehicleSetOwned(string setId)
        {
            if (string.IsNullOrEmpty(setId) || setId == DefaultVehicleSetId) return;
            PlayerPrefs.SetInt(VehicleSetOwnedPrefix + setId, 1);
            PlayerPrefs.Save();
        }

        public static string EquippedCarSet
        {
            get => PlayerPrefs.GetString(EquippedCarSetKey, DefaultVehicleSetId);
            set
            {
                PlayerPrefs.SetString(EquippedCarSetKey, string.IsNullOrEmpty(value) ? DefaultVehicleSetId : value);
                PlayerPrefs.Save();
            }
        }

        public static string EquippedBusSet
        {
            get => PlayerPrefs.GetString(EquippedBusSetKey, DefaultVehicleSetId);
            set
            {
                PlayerPrefs.SetString(EquippedBusSetKey, string.IsNullOrEmpty(value) ? DefaultVehicleSetId : value);
                PlayerPrefs.Save();
            }
        }

        public static string GetEquippedSet(VehicleKind kind) =>
            kind == VehicleKind.Car ? EquippedCarSet : EquippedBusSet;

        public static void SetEquippedSet(VehicleKind kind, string setId)
        {
            if (kind == VehicleKind.Car) EquippedCarSet = setId;
            else EquippedBusSet = setId;
        }
    }
}
