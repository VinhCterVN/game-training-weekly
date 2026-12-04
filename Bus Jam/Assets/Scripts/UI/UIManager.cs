using System;
using UnityEngine;

namespace BusJam
{
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private ScreenView _homeScreen;
        [SerializeField] private ScreenView _shopScreen;
        [SerializeField] private ScreenView _collectionScreen;
        [SerializeField] private GameObject _gameplayHud;
        [SerializeField] private GameObject _bottomNavBar;
        [SerializeField] private RectTransform _navSelectionHighlight;
        [SerializeField] private float _navHighlightHorizontalExpand = 8f;
        [SerializeField] private RectTransform _homeTabAnchor;
        [SerializeField] private RectTransform _shopTabAnchor;
        [SerializeField] private RectTransform _collectionTabAnchor;

        [Header("Popups")]
        [SerializeField] private PopupView _result;
        [SerializeField] private PopupView _settings;

        public bool ModalVisible => (_result != null && _result.Visible) || (_settings != null && _settings.Visible);
        public bool MenuVisible =>
            (_homeScreen != null && _homeScreen.Visible) ||
            (_shopScreen != null && _shopScreen.Visible) ||
            (_collectionScreen != null && _collectionScreen.Visible);

        public void ShowHome(bool instant = false)
        {
            if (_shopScreen != null) _shopScreen.Hide(instant: true);
            if (_collectionScreen != null) _collectionScreen.Hide(instant: true);
            if (_gameplayHud != null) _gameplayHud.SetActive(false);
            if (_bottomNavBar != null) _bottomNavBar.SetActive(true);
            MoveNavHighlight(_homeTabAnchor);
            if (_homeScreen != null) _homeScreen.Show(instant);
        }

        public void ShowShop(bool instant = false)
        {
            if (_homeScreen != null) _homeScreen.Hide(instant: true);
            if (_collectionScreen != null) _collectionScreen.Hide(instant: true);
            if (_gameplayHud != null) _gameplayHud.SetActive(false);
            if (_bottomNavBar != null) _bottomNavBar.SetActive(true);
            MoveNavHighlight(_shopTabAnchor);
            if (_shopScreen != null) _shopScreen.Show(instant);
        }

        public void ShowCollections(bool instant = false)
        {
            if (_homeScreen != null) _homeScreen.Hide(instant: true);
            if (_shopScreen != null) _shopScreen.Hide(instant: true);
            if (_gameplayHud != null) _gameplayHud.SetActive(false);
            if (_bottomNavBar != null) _bottomNavBar.SetActive(true);
            MoveNavHighlight(_collectionTabAnchor);
            if (_collectionScreen != null) _collectionScreen.Show(instant);
        }

        public void ShowGameplay(Action completed = null)
        {
            if (_bottomNavBar != null) _bottomNavBar.SetActive(false);
            if (_shopScreen != null) _shopScreen.Hide(instant: true);
            if (_collectionScreen != null) _collectionScreen.Hide(instant: true);
            if (_gameplayHud != null) _gameplayHud.SetActive(true);
            if (_homeScreen != null && _homeScreen.Visible)
                _homeScreen.Hide(completed);
            else
                completed?.Invoke();
        }

        public void ShowGameplayInstant()
        {
            if (_bottomNavBar != null) _bottomNavBar.SetActive(false);
            if (_homeScreen != null) _homeScreen.Hide(instant: true);
            if (_shopScreen != null) _shopScreen.Hide(instant: true);
            if (_collectionScreen != null) _collectionScreen.Hide(instant: true);
            if (_gameplayHud != null) _gameplayHud.SetActive(true);
        }

        public void ShowResult(bool isWin) => _result.Open(isWin: isWin);
        public void CloseResult(Action completed = null) => _result.Close(completed);
        public void ShowSettings(bool withOptions = false) => _settings.Open(withOptions);
        public void CloseSettings(Action completed = null) => _settings.Close(completed);

        private void MoveNavHighlight(RectTransform target)
        {
            if (_navSelectionHighlight == null || target == null) return;
            float bottom = _navSelectionHighlight.offsetMin.y;
            float top = _navSelectionHighlight.offsetMax.y;
            float leftExpand = target.anchorMin.x > 0f ? _navHighlightHorizontalExpand : 0f;
            float rightExpand = target.anchorMax.x < 1f ? _navHighlightHorizontalExpand : 0f;
            _navSelectionHighlight.anchorMin = new Vector2(target.anchorMin.x, _navSelectionHighlight.anchorMin.y);
            _navSelectionHighlight.anchorMax = new Vector2(target.anchorMax.x, _navSelectionHighlight.anchorMax.y);
            _navSelectionHighlight.offsetMin = new Vector2(target.offsetMin.x - leftExpand, bottom);
            _navSelectionHighlight.offsetMax = new Vector2(target.offsetMax.x + rightExpand, top);
        }
    }
}
