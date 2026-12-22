using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghost
{
    
    internal static class FacilityPlan
    {
        public static void Draw(Vector3? player = null)
        {
            if (Keyboard.current == null || !Keyboard.current.mKey.isPressed) return;
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 880f, Screen.height / 740f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f, Screen.height / 2f), Quaternion.identity, Vector3.one * scale);
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            void Box(float x, float y, float w, float h, Color color, string text)
            {
                Rect rect = new Rect(x - w / 2, y - h / 2, w, h);
                GUI.color = color;
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(rect, text, label);
            }
            var ink = new Color(.025f,.065f,.095f,.99f);
            var room = new Color(.09f,.21f,.29f);
            var target = new Color(.045f,.36f,.36f);
            Box(0,0,850,720,ink,"");
            Box(0,-326,810,40,ink,"AETHER CORP     /     THE RESTRICTED OFFICE                               NORTH   ^");
            Box(0,-273,184,48,target,"06   EXIT");
            Box(0,-207,138,72,room,"Corridor");
            Box(-148,-103,136,125,target,"04   PANEL");
            Box(0,-103,146,125,room,"05   VAULT");
            Box(148,-103,136,125,target,"03   SAFE");
            Box(0,-15,134,40,room,"Stairs");
            Box(-268,75,228,126,room,"West office");
            Box(0,75,294,126,target,"02   SEARCH");
            Box(268,75,228,126,room,"East office");
            Box(0,207,395,126,room,"01   LOBBY");
            if (player.HasValue)
            {
                Vector3 playerPosition = player.Value;
                Box(playerPosition.x * 13, 270 - playerPosition.z * 7.6f, 12, 12, Color.yellow, "");
            }
            Box(0,310,816,62,ink,"F   Open doors       E   Search both offices and corridors       Shift + E   Rush\nC   Crouch       G   Throw decoy       Q   Use ability once       Release M to return");
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }
    }
}
