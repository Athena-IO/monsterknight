using UnityEngine;

namespace MonsterKnight.UI
{
    /// <summary>
    /// Shared lightweight helper that tracks modal UI screens so HUD overlays
    /// (ControlsHintOverlay, WaveSignpostUI) never render over Pause, MainMenu, Draft, Shop, or Winner screens.
    /// </summary>
    public sealed class UiModalGuard
    {
        private MainMenuUI _mainMenu;
        private LobbyRoomUI _lobbyRoom;
        private DraftPanelUI _draftPanel;
        private ShopPanelUI _shopPanel;
        private PauseMenuUI _pauseMenu;
        private WinnerScreenUI _winnerScreen;

        public void CacheReferences()
        {
            if (_mainMenu == null) _mainMenu = Object.FindAnyObjectByType<MainMenuUI>(FindObjectsInactive.Include);
            if (_lobbyRoom == null) _lobbyRoom = Object.FindAnyObjectByType<LobbyRoomUI>(FindObjectsInactive.Include);
            if (_draftPanel == null) _draftPanel = Object.FindAnyObjectByType<DraftPanelUI>(FindObjectsInactive.Include);
            if (_shopPanel == null) _shopPanel = Object.FindAnyObjectByType<ShopPanelUI>(FindObjectsInactive.Include);
            if (_pauseMenu == null) _pauseMenu = Object.FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (_winnerScreen == null) _winnerScreen = Object.FindAnyObjectByType<WinnerScreenUI>(FindObjectsInactive.Include);
        }

        public bool IsAnyModalVisible()
        {
            if (_pauseMenu == null || _mainMenu == null || _draftPanel == null || _shopPanel == null)
            {
                CacheReferences();
            }

            return (_mainMenu != null && _mainMenu.IsVisible)
                || (_lobbyRoom != null && _lobbyRoom.IsVisible)
                || (_draftPanel != null && _draftPanel.IsVisible)
                || (_shopPanel != null && _shopPanel.IsVisible)
                || (_pauseMenu != null && _pauseMenu.IsVisible)
                || (_winnerScreen != null && _winnerScreen.IsVisible);
        }
    }
}
