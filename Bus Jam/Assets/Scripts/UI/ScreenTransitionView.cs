using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BusJam
{
    public sealed class ScreenTransitionView : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private TMP_Text percentLabel;
        [SerializeField] private RectTransform progressTrack;
        [SerializeField] private Image progressFill;
        [SerializeField] private RectTransform busBadgeRect;

        [Header("Timing")]
        [SerializeField] private float startupLoadDuration = 1.2f;
        [SerializeField] private float startupHoldDuration = 0.14f;
        [SerializeField] private float fadeInDuration = 0.22f;
        [SerializeField] private float levelSweepDuration = 0.36f;
        [SerializeField] private float fadeOutDuration = 0.28f;

        public bool IsTransitioning { get; private set; }

        private Sequence _sequence;
        private float _progress;

        public static string FormatLevelBanner(int zeroBasedLevelIndex) =>
            $"LEVEL {Math.Max(0, zeroBasedLevelIndex) + 1}";

        public static float ComputeProgressFill(float normalized) =>
            normalized < 0f ? 0f : (normalized > 1f ? 1f : normalized);

        public static string FormatPercent(float normalized) =>
            $"{Math.Max(0, Math.Min(100, (int)Math.Round(ComputeProgressFill(normalized) * 100f)))}%";

        private void Awake()
        {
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
            KillSequence();
            IsTransitioning = true;
            gameObject.SetActive(true);

            if (titleLabel != null) titleLabel.text = "BUS JAM";
            if (subtitleLabel != null) subtitleLabel.text = "LOADING...";
            SetProgress(0f);

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 1f;
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
            if (cardRect != null) cardRect.localScale = Vector3.one * 0.92f;

            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (cardRect != null)
                _sequence.Join(cardRect.DOScale(1f, 0.32f).SetEase(Ease.OutBack));

            _sequence.Join(DOTween.To(() => _progress, SetProgress, 1f, startupLoadDuration).SetEase(Ease.OutCubic));
            _sequence.AppendCallback(() => onReadyToReveal?.Invoke());
            _sequence.AppendInterval(startupHoldDuration);
            if (overlayGroup != null)
                _sequence.Append(overlayGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InOutQuad));
            _sequence.OnComplete(() => FinishTransition(onCompleted));
        }

        public void PlayLevelTransition(int zeroBasedLevelIndex, Action onMidpointLoad, Action onCompleted = null)
        {
            if (IsTransitioning) return;

            KillSequence();
            IsTransitioning = true;
            gameObject.SetActive(true);

            if (titleLabel != null) titleLabel.text = FormatLevelBanner(zeroBasedLevelIndex);
            if (subtitleLabel != null) subtitleLabel.text = "GET READY!";
            SetProgress(0f);

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
            if (cardRect != null) cardRect.localScale = Vector3.one * 0.88f;

            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (overlayGroup != null)
                _sequence.Join(overlayGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad));
            if (cardRect != null)
                _sequence.Join(cardRect.DOScale(1f, fadeInDuration + 0.06f).SetEase(Ease.OutBack));

            _sequence.AppendCallback(() => onMidpointLoad?.Invoke());
            _sequence.Append(DOTween.To(() => _progress, SetProgress, 1f, levelSweepDuration).SetEase(Ease.OutCubic));
            _sequence.AppendInterval(0.08f);
            if (overlayGroup != null)
                _sequence.Append(overlayGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InOutQuad));
            _sequence.OnComplete(() => FinishTransition(onCompleted));
        }

        private void SetProgress(float value)
        {
            _progress = ComputeProgressFill(value);
            if (progressFill != null)
            {
                var rt = progressFill.rectTransform;
                rt.anchorMax = new Vector2(_progress, rt.anchorMax.y);
            }
            if (percentLabel != null)
                percentLabel.text = FormatPercent(_progress);

            if (busBadgeRect != null && progressTrack != null)
            {
                float trackWidth = progressTrack.rect.width;
                if (trackWidth > 0f)
                {
                    float x = (_progress - 0.5f) * trackWidth;
                    busBadgeRect.anchoredPosition = new Vector2(x, busBadgeRect.anchoredPosition.y);
                }
            }
        }

        private void FinishTransition(Action onCompleted)
        {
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

        private void KillSequence()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        private void OnDisable()
        {
            KillSequence();
        }

        private void OnDestroy()
        {
            KillSequence();
        }
    }
}
