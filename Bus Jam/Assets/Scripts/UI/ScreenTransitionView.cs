using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace BusJam
{
    public sealed class ScreenTransitionView : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private RectTransform vehicleTrack;
        [SerializeField] private RectTransform vehicleBadgeRect;

        [Header("Timing")]
        [SerializeField] private float startupLoadDuration = 1.25f;
        [SerializeField] private float fadeInDuration = 0.22f;
        [SerializeField] private float levelHoldDuration = 0.55f;
        [SerializeField] private float fadeOutDuration = 0.28f;

        [Header("Vehicle Loop Animation")]
        [SerializeField] private float vehicleLegDuration = 0.65f;
        [SerializeField] private float vehicleBobHeight = 5f;
        [SerializeField] private float vehicleBobDuration = 0.18f;

        public bool IsTransitioning { get; private set; }

        private Sequence _sequence;
        private Sequence _vehicleLoop;
        private Tween _vehicleBob;
        private float _vehicleBaseY;
        private bool _baseYCaptured;

        public static string FormatLevelBanner(int zeroBasedLevelIndex) =>
            $"LEVEL {Math.Max(0, zeroBasedLevelIndex) + 1}";

        public static float ComputeVehicleHalfSpan(float trackWidth, float badgeWidth) =>
            Math.Max(0f, (trackWidth - badgeWidth) * 0.5f);

        private void Awake()
        {
            CaptureBaseY();
            if (overlayGroup != null && !IsTransitioning)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
                gameObject.SetActive(false);
            }
        }

        public void PlayStartupLoading(Action onReadyToReveal, Action onCompleted = null)
        {
            KillTransitions();
            IsTransitioning = true;
            gameObject.SetActive(true);

            if (titleLabel != null) titleLabel.text = "BUS JAM";
            if (subtitleLabel != null) subtitleLabel.text = "LOADING...";

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 1f;
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
            if (cardRect != null) cardRect.localScale = Vector3.one * 0.92f;

            StartVehicleLoop();

            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (cardRect != null)
                _sequence.Join(cardRect.DOScale(1f, 0.32f).SetEase(Ease.OutBack));

            _sequence.AppendInterval(startupLoadDuration);
            _sequence.AppendCallback(() => onReadyToReveal?.Invoke());
            _sequence.AppendInterval(0.12f);
            if (overlayGroup != null)
                _sequence.Append(overlayGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InOutQuad));
            _sequence.OnComplete(() => FinishTransition(onCompleted));
        }

        public void PlayLevelTransition(int zeroBasedLevelIndex, Action onMidpointLoad, Action onCompleted = null)
        {
            if (IsTransitioning) return;

            KillTransitions();
            IsTransitioning = true;
            gameObject.SetActive(true);

            if (titleLabel != null) titleLabel.text = FormatLevelBanner(zeroBasedLevelIndex);
            if (subtitleLabel != null) subtitleLabel.text = "GET READY!";

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
            if (cardRect != null) cardRect.localScale = Vector3.one * 0.88f;

            StartVehicleLoop();

            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (overlayGroup != null)
                _sequence.Join(overlayGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad));
            if (cardRect != null)
                _sequence.Join(cardRect.DOScale(1f, fadeInDuration + 0.06f).SetEase(Ease.OutBack));

            _sequence.AppendCallback(() => onMidpointLoad?.Invoke());
            _sequence.AppendInterval(levelHoldDuration);
            if (overlayGroup != null)
                _sequence.Append(overlayGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InOutQuad));
            _sequence.OnComplete(() => FinishTransition(onCompleted));
        }

        private void CaptureBaseY()
        {
            if (!_baseYCaptured && vehicleBadgeRect != null)
            {
                _vehicleBaseY = vehicleBadgeRect.anchoredPosition.y;
                _baseYCaptured = true;
            }
        }

        private void StartVehicleLoop()
        {
            StopVehicleLoop();
            if (vehicleBadgeRect == null) return;

            CaptureBaseY();
            float trackW = vehicleTrack != null && vehicleTrack.rect.width > 0f ? vehicleTrack.rect.width : 580f;
            float badgeW = vehicleBadgeRect.rect.width > 0f ? vehicleBadgeRect.rect.width : 128f;
            float halfSpan = ComputeVehicleHalfSpan(trackW, badgeW);

            vehicleBadgeRect.anchoredPosition = new Vector2(-halfSpan, _vehicleBaseY);
            vehicleBadgeRect.localScale = Vector3.one;

            _vehicleLoop = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            _vehicleLoop.AppendCallback(() => vehicleBadgeRect.localScale = Vector3.one);
            _vehicleLoop.Append(vehicleBadgeRect.DOAnchorPosX(halfSpan, vehicleLegDuration).SetEase(Ease.InOutSine));
            _vehicleLoop.AppendCallback(() => vehicleBadgeRect.localScale = new Vector3(-1f, 1f, 1f));
            _vehicleLoop.Append(vehicleBadgeRect.DOAnchorPosX(-halfSpan, vehicleLegDuration).SetEase(Ease.InOutSine));
            _vehicleLoop.SetLoops(-1, LoopType.Restart);

            if (vehicleBobHeight > 0f && vehicleBobDuration > 0f)
            {
                _vehicleBob = vehicleBadgeRect
                    .DOAnchorPosY(_vehicleBaseY + vehicleBobHeight, vehicleBobDuration)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetLink(gameObject);
            }
        }

        private void StopVehicleLoop()
        {
            _vehicleLoop?.Kill();
            _vehicleLoop = null;
            _vehicleBob?.Kill();
            _vehicleBob = null;
            if (vehicleBadgeRect != null)
            {
                vehicleBadgeRect.localScale = Vector3.one;
                if (_baseYCaptured)
                    vehicleBadgeRect.anchoredPosition = new Vector2(vehicleBadgeRect.anchoredPosition.x, _vehicleBaseY);
            }
        }

        private void FinishTransition(Action onCompleted)
        {
            StopVehicleLoop();
            IsTransitioning = false;
            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
            onCompleted?.Invoke();
        }

        private void KillTransitions()
        {
            _sequence?.Kill();
            _sequence = null;
            StopVehicleLoop();
        }

        private void OnDisable()
        {
            KillTransitions();
        }

        private void OnDestroy()
        {
            KillTransitions();
        }
    }
}
