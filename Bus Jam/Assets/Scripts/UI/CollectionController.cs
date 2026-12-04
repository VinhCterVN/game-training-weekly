using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BusJam
{
    public enum CollectionActionStatus
    {
        PurchasedAndEquipped,
        Equipped,
        AlreadyEquipped,
        InsufficientCoins,
        InvalidSet
    }

    public readonly struct CollectionActionOutcome
    {
        public readonly CollectionActionStatus Status;
        public readonly int NewCoins;
        public readonly int ShortfallCoins;

        public CollectionActionOutcome(CollectionActionStatus status, int newCoins, int shortfallCoins = 0)
        {
            Status = status;
            NewCoins = newCoins;
            ShortfallCoins = shortfallCoins;
        }
    }

    public sealed class CollectionController : MonoBehaviour
    {
        [Serializable]
        public struct ItemBinding
        {
            public string setId;
            public string displayName;
            public VehicleKind kind;
            public int priceCoins;
            public ColorID previewColor;
            public Image previewImage;
            public Button actionButton;
            public TMP_Text actionLabel;
            public Image actionButtonImage;
            public Image cardFrameImage;
        }

        [SerializeField] private GameCatalog catalog;
        [SerializeField] private ItemBinding[] items;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private float noticeDuration = 1.8f;

        [Header("State Colors")]
        [SerializeField] private Color buyReadyButtonColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color buyLockedButtonColor = new Color(0.76f, 0.78f, 0.84f, 1f);
        [SerializeField] private Color equipButtonColor = new Color(0.32f, 0.78f, 1f, 1f);
        [SerializeField] private Color equippedButtonColor = new Color(0.55f, 0.92f, 0.72f, 1f);
        [SerializeField] private Color normalCardColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color equippedCardColor = new Color(0.86f, 1f, 0.92f, 1f);

        private Sequence _noticeSeq;

        public static CollectionActionOutcome EvaluateAction(
            int priceCoins,
            bool isOwned,
            bool isEquipped,
            int currentCoins)
        {
            if (priceCoins < 0)
                return new CollectionActionOutcome(CollectionActionStatus.InvalidSet, currentCoins);

            if (isOwned)
            {
                return isEquipped
                    ? new CollectionActionOutcome(CollectionActionStatus.AlreadyEquipped, currentCoins)
                    : new CollectionActionOutcome(CollectionActionStatus.Equipped, currentCoins);
            }

            if (currentCoins < priceCoins)
                return new CollectionActionOutcome(
                    CollectionActionStatus.InsufficientCoins,
                    currentCoins,
                    priceCoins - currentCoins);

            return new CollectionActionOutcome(
                CollectionActionStatus.PurchasedAndEquipped,
                currentCoins - priceCoins);
        }

        private void Awake()
        {
            if (statusLabel != null) statusLabel.alpha = 0f;
            if (items == null) return;

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item.actionButton == null) continue;
                int capturedIndex = i;
                item.actionButton.onClick.AddListener(() => OnItemClicked(capturedIndex));
            }
        }

        private void OnEnable()
        {
            RefreshState();
        }

        private void OnDisable()
        {
            _noticeSeq?.Kill();
            if (statusLabel != null) statusLabel.alpha = 0f;
        }

        public void RefreshState()
        {
            if (items == null) return;

            int coins = SaveData.Coins;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                bool owned = SaveData.IsVehicleSetOwned(item.setId);
                string equippedId = SaveData.GetEquippedSet(item.kind);
                bool equipped = string.Equals(equippedId, item.setId, StringComparison.Ordinal) ||
                    (string.IsNullOrEmpty(equippedId) && item.setId == SaveData.DefaultVehicleSetId);

                if (item.previewImage != null && catalog != null)
                {
                    var preview = catalog.GetSetPreviewSprite(item.kind, item.setId, item.previewColor);
                    if (preview != null)
                    {
                        item.previewImage.sprite = preview;
                        item.previewImage.preserveAspect = true;
                    }
                }

                if (item.actionButton != null)
                    item.actionButton.interactable = !equipped;

                if (item.actionLabel != null)
                {
                    if (equipped)
                        item.actionLabel.text = "EQUIPPED";
                    else if (owned)
                        item.actionLabel.text = "EQUIP";
                    else
                        item.actionLabel.text = $"{item.priceCoins:N0}";
                }

                if (item.actionButtonImage != null)
                {
                    if (equipped)
                        item.actionButtonImage.color = equippedButtonColor;
                    else if (owned)
                        item.actionButtonImage.color = equipButtonColor;
                    else
                        item.actionButtonImage.color = coins >= item.priceCoins ? buyReadyButtonColor : buyLockedButtonColor;
                }

                if (item.cardFrameImage != null)
                    item.cardFrameImage.color = equipped ? equippedCardColor : normalCardColor;
            }
        }

        private void OnItemClicked(int index)
        {
            if (items == null || index < 0 || index >= items.Length) return;
            var item = items[index];
            var ui = GetComponentInParent<GameUI>();

            if (item.actionButton != null)
            {
                item.actionButton.transform.DOKill();
                item.actionButton.transform.localScale = Vector3.one;
                item.actionButton.transform.DOPunchScale(Vector3.one * 0.08f, 0.18f, 1)
                    .SetUpdate(true)
                    .SetLink(item.actionButton.gameObject);
            }

            bool owned = SaveData.IsVehicleSetOwned(item.setId);
            string equippedId = SaveData.GetEquippedSet(item.kind);
            bool equipped = string.Equals(equippedId, item.setId, StringComparison.Ordinal);

            var outcome = EvaluateAction(item.priceCoins, owned, equipped, SaveData.Coins);
            string kindLabel = item.kind == VehicleKind.Car ? "Car" : "Bus";
            string label = string.IsNullOrEmpty(item.displayName) ? item.setId : item.displayName;

            if (outcome.Status == CollectionActionStatus.PurchasedAndEquipped)
            {
                SaveData.Coins = outcome.NewCoins;
                SaveData.MarkVehicleSetOwned(item.setId);
                SaveData.SetEquippedSet(item.kind, item.setId);

                if (ui != null)
                {
                    ui.SetCoins(outcome.NewCoins);
                    ui.PlayCue(Cue.Purchase);
                }
                HapticFeedback.Play(HapticCue.Success);
                RefreshState();
                ShowNotice($"{label} {kindLabel} Set Unlocked & Equipped!");
                return;
            }

            if (outcome.Status == CollectionActionStatus.Equipped)
            {
                SaveData.SetEquippedSet(item.kind, item.setId);
                if (ui != null) ui.ClickFeedback();
                RefreshState();
                ShowNotice($"{label} {kindLabel} Set Equipped!");
                return;
            }

            if (outcome.Status == CollectionActionStatus.InsufficientCoins)
            {
                if (ui != null) ui.PlayCue(Cue.Bump);
                HapticFeedback.Play(HapticCue.Warning);
                ShowNotice($"Need {outcome.ShortfallCoins:N0} more coins!");
            }
        }

        public void ShowNotice(string message)
        {
            if (statusLabel == null) return;
            _noticeSeq?.Kill();
            statusLabel.text = message;
            statusLabel.alpha = 1f;
            _noticeSeq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            _noticeSeq.AppendInterval(noticeDuration);
            _noticeSeq.Append(statusLabel.DOFade(0f, 0.25f));
        }

        private void OnDestroy()
        {
            _noticeSeq?.Kill();
        }
    }
}
