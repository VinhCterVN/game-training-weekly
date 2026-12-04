using System;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BusJam
{
    public enum PurchaseStatus
    {
        Success,
        InsufficientBalance,
        AlreadyOwned,
        InvalidOffer
    }

    public readonly struct PurchaseOutcome
    {
        public readonly PurchaseStatus Status;
        public readonly int NewBalanceCents;
        public readonly int NewCoins;
        public readonly int ShortfallCents;

        public PurchaseOutcome(PurchaseStatus status, int newBalanceCents, int newCoins, int shortfallCents = 0)
        {
            Status = status;
            NewBalanceCents = newBalanceCents;
            NewCoins = newCoins;
            ShortfallCents = shortfallCents;
        }
    }

    public sealed class ShopController : MonoBehaviour
    {
        [Serializable]
        public struct OfferBinding
        {
            public string offerId;
            public string displayName;
            public int coins;
            public int priceCents;
            public bool oneTimeOnly;
            public Button buyButton;
            public TMP_Text priceLabel;
        }

        [SerializeField] private OfferBinding[] offers;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text walletBalanceLabel;
        [SerializeField] private float noticeDuration = 1.6f;

        [Header("Purchase Receipt Dialog")]
        [SerializeField] private GameObject purchaseDialogRoot;
        [SerializeField] private CanvasGroup purchaseDialogBackdrop;
        [SerializeField] private RectTransform purchaseDialogCard;
        [SerializeField] private TMP_Text dialogTitleLabel;
        [SerializeField] private TMP_Text dialogPackLabel;
        [SerializeField] private TMP_Text dialogCoinsLabel;
        [SerializeField] private TMP_Text dialogDetailsLabel;
        [SerializeField] private Button dialogCloseButton;
        [SerializeField] private Button dialogBackdropButton;
        [SerializeField] private Color successTitleColor = new Color(0.45f, 1f, 0.58f, 1f);
        [SerializeField] private Color errorTitleColor = new Color(1f, 0.45f, 0.45f, 1f);

        public event Action<string> OfferSelected;

        private Sequence _noticeSeq;
        private Sequence _dialogSeq;

        public static PurchaseOutcome EvaluatePurchase(
            int priceCents,
            int coins,
            bool oneTimeOnly,
            bool alreadyOwned,
            int currentBalanceCents,
            int currentCoins)
        {
            if (priceCents < 0 || coins <= 0)
                return new PurchaseOutcome(PurchaseStatus.InvalidOffer, currentBalanceCents, currentCoins);
            if (oneTimeOnly && alreadyOwned)
                return new PurchaseOutcome(PurchaseStatus.AlreadyOwned, currentBalanceCents, currentCoins);
            if (currentBalanceCents < priceCents)
                return new PurchaseOutcome(
                    PurchaseStatus.InsufficientBalance,
                    currentBalanceCents,
                    currentCoins,
                    priceCents - currentBalanceCents);

            return new PurchaseOutcome(
                PurchaseStatus.Success,
                currentBalanceCents - priceCents,
                currentCoins + coins);
        }

        public static string FormatUsd(int cents)
        {
            int clamped = Math.Max(0, cents);
            return string.Format(CultureInfo.InvariantCulture, "${0}.{1:00}", clamped / 100, clamped % 100);
        }

        private void Awake()
        {
            if (statusLabel != null) statusLabel.alpha = 0f;
            if (purchaseDialogRoot != null) purchaseDialogRoot.SetActive(false);

            if (dialogCloseButton != null)
                dialogCloseButton.onClick.AddListener(ClosePurchaseDialog);
            if (dialogBackdropButton != null)
                dialogBackdropButton.onClick.AddListener(ClosePurchaseDialog);

            if (offers == null) return;
            for (int i = 0; i < offers.Length; i++)
            {
                var offer = offers[i];
                if (offer.buyButton == null) continue;
                int capturedIndex = i;
                offer.buyButton.onClick.AddListener(() => OnOfferClicked(capturedIndex));
            }
        }

        private void OnEnable()
        {
            RefreshShopState();
        }

        private void OnDisable()
        {
            _noticeSeq?.Kill();
            _dialogSeq?.Kill();
            if (statusLabel != null) statusLabel.alpha = 0f;
            if (purchaseDialogRoot != null) purchaseDialogRoot.SetActive(false);
        }

        public void RefreshShopState()
        {
            if (walletBalanceLabel != null)
                walletBalanceLabel.text = FormatUsd(SaveData.BalanceCents);

            if (offers == null) return;
            for (int i = 0; i < offers.Length; i++)
            {
                var offer = offers[i];
                bool owned = offer.oneTimeOnly && SaveData.IsOfferPurchased(offer.offerId);
                if (offer.buyButton != null)
                    offer.buyButton.interactable = !owned;
                if (offer.priceLabel != null)
                    offer.priceLabel.text = owned ? "OWNED" : FormatUsd(offer.priceCents);
            }
        }

        private void OnOfferClicked(int index)
        {
            if (offers == null || index < 0 || index >= offers.Length) return;
            var offer = offers[index];
            var ui = GetComponentInParent<GameUI>();

            if (offer.buyButton != null)
            {
                offer.buyButton.transform.DOKill();
                offer.buyButton.transform.localScale = Vector3.one;
                offer.buyButton.transform.DOPunchScale(Vector3.one * 0.08f, 0.18f, 1)
                    .SetUpdate(true)
                    .SetLink(offer.buyButton.gameObject);
            }

            OfferSelected?.Invoke(offer.offerId);

            bool alreadyOwned = SaveData.IsOfferPurchased(offer.offerId);
            var outcome = EvaluatePurchase(
                offer.priceCents,
                offer.coins,
                offer.oneTimeOnly,
                alreadyOwned,
                SaveData.BalanceCents,
                SaveData.Coins);

            string packName = string.IsNullOrEmpty(offer.displayName) ? offer.offerId : offer.displayName;

            if (outcome.Status == PurchaseStatus.Success)
            {
                SaveData.BalanceCents = outcome.NewBalanceCents;
                SaveData.Coins = outcome.NewCoins;
                if (offer.oneTimeOnly) SaveData.MarkOfferPurchased(offer.offerId);

                if (ui != null)
                {
                    ui.SetCoins(outcome.NewCoins);
                    ui.PlayCue(Cue.Purchase);
                }
                HapticFeedback.Play(HapticCue.Success);
                RefreshShopState();

                string details =
                    $"Paid: -{FormatUsd(offer.priceCents)}\n" +
                    $"Balance Left: {FormatUsd(outcome.NewBalanceCents)}\n" +
                    $"Total Coins: {outcome.NewCoins:N0}";
                ShowPurchaseDialog("PAYMENT SUCCESSFUL!", packName, $"+{offer.coins:N0} COINS", details, true);
                return;
            }

            if (outcome.Status == PurchaseStatus.InsufficientBalance)
            {
                if (ui != null) ui.PlayCue(Cue.Bump);
                HapticFeedback.Play(HapticCue.Warning);
                string details =
                    $"Price: {FormatUsd(offer.priceCents)}\n" +
                    $"Your Balance: {FormatUsd(outcome.NewBalanceCents)}\n" +
                    $"Need {FormatUsd(outcome.ShortfallCents)} More";
                ShowPurchaseDialog("INSUFFICIENT BALANCE", packName, "PAYMENT DECLINED", details, false);
                return;
            }

            if (outcome.Status == PurchaseStatus.AlreadyOwned)
            {
                if (ui != null) ui.ClickFeedback();
                ShowNotice("Already Owned!");
            }
        }

        private void ShowPurchaseDialog(string title, string packName, string highlight, string details, bool success)
        {
            if (purchaseDialogRoot == null)
            {
                ShowNotice($"{title} {highlight}");
                return;
            }

            if (dialogTitleLabel != null)
            {
                dialogTitleLabel.text = title;
                dialogTitleLabel.color = success ? successTitleColor : errorTitleColor;
            }
            if (dialogPackLabel != null) dialogPackLabel.text = packName;
            if (dialogCoinsLabel != null) dialogCoinsLabel.text = highlight;
            if (dialogDetailsLabel != null) dialogDetailsLabel.text = details;

            _dialogSeq?.Kill();
            purchaseDialogRoot.SetActive(true);
            if (purchaseDialogBackdrop != null) purchaseDialogBackdrop.alpha = 0f;
            if (purchaseDialogCard != null) purchaseDialogCard.localScale = Vector3.one * 0.82f;

            _dialogSeq = DOTween.Sequence().SetUpdate(true).SetLink(purchaseDialogRoot);
            if (purchaseDialogBackdrop != null)
                _dialogSeq.Join(purchaseDialogBackdrop.DOFade(1f, 0.18f));
            if (purchaseDialogCard != null)
                _dialogSeq.Join(purchaseDialogCard.DOScale(1f, 0.24f).SetEase(Ease.OutBack));
        }

        public void ClosePurchaseDialog()
        {
            if (purchaseDialogRoot == null || !purchaseDialogRoot.activeSelf) return;
            var ui = GetComponentInParent<GameUI>();
            if (ui != null) ui.ClickFeedback();

            _dialogSeq?.Kill();
            _dialogSeq = DOTween.Sequence().SetUpdate(true).SetLink(purchaseDialogRoot);
            if (purchaseDialogBackdrop != null)
                _dialogSeq.Join(purchaseDialogBackdrop.DOFade(0f, 0.14f));
            if (purchaseDialogCard != null)
                _dialogSeq.Join(purchaseDialogCard.DOScale(0.86f, 0.14f).SetEase(Ease.InQuad));
            _dialogSeq.OnComplete(() =>
            {
                if (purchaseDialogRoot != null) purchaseDialogRoot.SetActive(false);
            });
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
            _dialogSeq?.Kill();
        }
    }
}
