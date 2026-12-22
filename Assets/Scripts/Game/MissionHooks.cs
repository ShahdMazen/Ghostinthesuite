namespace Ghost
{

    public static class MissionHooks
    {
        public static Loadout Loadout => MissionSession.Loadout;
        public static float Detection => MissionSession.Detection;
        public static int Chances => MissionSession.Chances;
        public static float Countdown => MissionSession.Countdown;
        public static int Distractions => MissionSession.Distractions;
        public static bool AbilityAvailable => MissionSession.AbilityAvailable;
        public static bool AlarmActive => MissionSession.AlarmActive;
        public static float AlarmRemaining => MissionSession.AlarmRemaining;
        public static bool HasKeycard => MissionSession.HasKeycard;
        public static bool HasFragmentA => MissionSession.HasFragmentA;
        public static bool HasFragmentB => MissionSession.HasFragmentB;
        public static bool HasFileLocation => MissionSession.HasFileLocation;
        public static bool SafeOpen => MissionSession.SafeOpen;
        public static bool CamerasDisabled => MissionSession.CamerasDisabled;
        public static bool HasFile => MissionSession.HasFile;
        public static bool IsPaused => MissionSession.IsPaused;
        public static bool Ended => MissionSession.Ended;
        public static MissionEndReason? EndReason => MissionSession.EndReason;
        public static MissionScore? LastScore => MissionSession.LastScore;

        public static void ClaimAuthority()
        {
            MissionSession.AuthorityClaimed = true;
        }

        public static void ClaimAbilityInput()
        {
            MissionSession.AbilityInputClaimed = true;
        }

        public static void SetDetection(float value) => MissionSession.SetDetection(value);
        public static void AddDetection(float delta) => MissionSession.SetDetection(MissionSession.Detection + delta);
        public static void NotifyCaught() => MissionSession.NotifyCaught();
        public static bool TryUseAbility() => MissionSession.TryUseAbility();
        public static bool SpendDistraction() => MissionSession.SpendDistraction();
        public static void SetDistractions(int count) => MissionSession.SetDistractions(count);
        public static void CompleteChallenge(int oneBased) => MissionSession.CompleteObjective(oneBased - 1);
        public static void SetObjectiveText(string text) => MissionSession.ObjectiveOverride = text;
        public static void SetPanelStatus(string text)
        {
            MissionSession.PanelStatusText = text;
        }
        public static void SetInteractPrompt(bool visible, string text = "[ E ] Hold to interact")
        {
            MissionSession.InteractPromptVisible = visible;
            if (!string.IsNullOrEmpty(text)) MissionSession.InteractPromptText = text;
        }
        public static void OpenSafePanel() => MissionSession.RequestSafePanel();
        public static void SetKeycard(bool value) => MissionSession.SetKeycard(value);
        public static void SetClues(bool fragmentA, bool fragmentB, bool fileLocation) => MissionSession.SetClues(fragmentA, fragmentB, fileLocation);
        public static void SetSafeOpen(bool value) => MissionSession.SetSafeOpen(value);
        public static void SetCamerasDisabled(bool value) => MissionSession.SetCamerasDisabled(value);
        public static void SetFile(bool value) => MissionSession.SetFile(value);
        public static void ReachExit() => MissionSession.ReachExit();

        public static void PlayFootstep(MoveStance stance)
        {
            if (AudioDirector.Instance != null)
                AudioDirector.Instance.PlayFootstep(stance);
        }
    }

    public class LevelPresent : UnityEngine.MonoBehaviour
    {
    }
}
