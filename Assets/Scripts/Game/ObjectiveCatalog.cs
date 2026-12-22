namespace Ghost
{

    public static class ObjectiveCatalog
    {
        public const int Count = 10;
        public const int KeycardIndex = 2;
        public const int ClueIndex = 4;
        public const int SafeIndex = 5;
        public const int CameraIndex = 6;
        public const int FileIndex = 7;

        public static readonly string[] Titles =
        {
            "Bypass entrance security",
            "Avoid the patrolling guards",
            "Find the access keycard",
            "Reach the restricted floor",
            "Find the file clues",
            "Unlock the safe",
            "Disable the cameras",
            "Take the confidential file",
            "Cross the final corridor",
            "Leave through the emergency exit"
        };

        public static readonly string[] Details =
        {
            "Pass the lobby scanner and the receptionist without the meter hitting 100.",
            "Reach the office wing. Distractions are optional.",
            "Hold E at cabinets in both offices and corridors. Shift speeds up a search but makes noise.",
            "Climb the central stairs. Use F to open doors.",
            "Search both offices and corridors for fragments A and B and the file location.",
            "East upstairs. Press E and read the two fragments. A wrong code raises detection.",
            "Hold E at the west panel. The restricted cameras go dark for 40 seconds.",
            "Use E at the central server vault while the panel is offline.",
            "The exit door stays shut until the file is in your hands.",
            "Reach the emergency exit with the file. That is the only win."
        };

        public static readonly string[] Groups =
        {
            "1  ·  INFILTRATE",
            "1  ·  INFILTRATE",
            "1  ·  INFILTRATE",
            "1  ·  INFILTRATE",
            "2  ·  THE FILE",
            "2  ·  THE FILE",
            "2  ·  THE FILE",
            "2  ·  THE FILE",
            "3  ·  ESCAPE",
            "3  ·  ESCAPE"
        };
    }
}
