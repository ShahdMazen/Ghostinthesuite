using UnityEngine;
using UnityEngine.UI;

namespace Ghost
{
    public class MissionDevTestBar : MonoBehaviour
    {
        public GameObject BarPanel;

        [Header("Simulation Buttons")]
        public Button AddDetectionButton;
        public Button TriggerCaughtButton;
        public Button StepWalkButton;
        public Button StepRunButton;
        public Button NextObjectiveButton;
        public Button SpendDecoyButton;
        public Button OpenSafeButton;
        public Button WinButton;
        public Button LoseTimeButton;

        bool isOpen;

        void Awake()
        {
            if (AddDetectionButton != null)
                AddDetectionButton.onClick.AddListener(() => MissionHooks.AddDetection(25f));
            if (TriggerCaughtButton != null)
                TriggerCaughtButton.onClick.AddListener(MissionHooks.NotifyCaught);
            if (StepWalkButton != null)
                StepWalkButton.onClick.AddListener(() => MissionHooks.PlayFootstep(MoveStance.Walk));
            if (StepRunButton != null)
                StepRunButton.onClick.AddListener(() => MissionHooks.PlayFootstep(MoveStance.Run));
            if (NextObjectiveButton != null)
                NextObjectiveButton.onClick.AddListener(AdvanceNextObjective);
            if (SpendDecoyButton != null)
                SpendDecoyButton.onClick.AddListener(() => MissionHooks.SpendDistraction());
            if (OpenSafeButton != null)
                OpenSafeButton.onClick.AddListener(MissionHooks.OpenSafePanel);
            if (WinButton != null)
                WinButton.onClick.AddListener(() =>
                {
                    MissionHooks.SetFile(true);
                    MissionHooks.ReachExit();
                });
            if (LoseTimeButton != null)
                LoseTimeButton.onClick.AddListener(() => MissionSession.EndMission(MissionEndReason.Lockdown));
        }

        public void SetVisibleByDefault(bool visible)
        {
            isOpen = visible;
            if (BarPanel != null) BarPanel.SetActive(isOpen);
        }

        public void Toggle()
        {
            isOpen = !isOpen;
            if (BarPanel != null) BarPanel.SetActive(isOpen);
        }

        void AdvanceNextObjective()
        {
            int objectiveIndex = MissionSession.FirstOpenObjective();
            if (objectiveIndex < 0) return;
            MissionSession.CompleteObjective(objectiveIndex);
            AudioDirector.Instance?.PlayUi(UiSound.Confirm);
        }
    }
}
