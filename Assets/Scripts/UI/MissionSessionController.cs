using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghost
{
    public class MissionSessionController : MonoBehaviour
    {
        [Header("Scene Integration")]
        public GameObject StandInBackdrop;
        public PauseMenuController PauseMenu;
        public ObjectivesScreenController ObjectivesScreen;
        public SafePanelUIController SafePanel;
        public MissionDevTestBar DevTestBar;

        bool levelDetected;

        void Start()
        {
            GameSettings.Load();

            if (MissionSession.Loadout == null || MissionSession.Ended)
                MissionSession.Begin(BundleGenerator.PreviewMedium());

            AudioDirector.Instance?.PlayMissionMusic();

            levelDetected = FindAnyObjectByType<LevelPresent>() != null;
            if (StandInBackdrop != null)
                StandInBackdrop.SetActive(!levelDetected);
            if (DevTestBar != null)
                DevTestBar.SetVisibleByDefault(!levelDetected);
        }

        void Update()
        {
            if (MissionSession.Ended) return;

            MissionSession.Tick(Time.deltaTime);

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (!levelDetected && keyboard.f1Key.wasPressedThisFrame && DevTestBar != null)
                DevTestBar.Toggle();

            if (!MissionSession.IsPaused && !MissionSession.AuthorityClaimed && keyboard.gKey.wasPressedThisFrame && SafePanel != null)
            {
                AudioDirector.Instance?.PlayUi(UiSound.Click);
                SafePanel.Toggle();
            }

            if (!MissionSession.IsPaused && (keyboard.tabKey.wasPressedThisFrame || keyboard.oKey.wasPressedThisFrame))
            {
                if (ObjectivesScreen != null)
                {
                    AudioDirector.Instance?.PlayUi(UiSound.Click);
                    ObjectivesScreen.Toggle();
                }
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SafePanel != null && SafePanel.IsOpen && !MissionSession.IsPaused)
                {
                    AudioDirector.Instance?.PlayUi(UiSound.Back);
                    SafePanel.Close();
                }
                else if (ObjectivesScreen != null && ObjectivesScreen.IsOpen && !MissionSession.IsPaused)
                {
                    AudioDirector.Instance?.PlayUi(UiSound.Back);
                    ObjectivesScreen.SetOpen(false);
                }
                else if (PauseMenu != null)
                {
                    PauseMenu.HandleEscape();
                }
            }

            if (!MissionSession.IsPaused && !MissionSession.AbilityInputClaimed && keyboard.fKey.wasPressedThisFrame)
            {
                if (MissionHooks.TryUseAbility())
                    AudioDirector.Instance?.PlayUi(UiSound.Confirm);
            }
        }
    }
}
