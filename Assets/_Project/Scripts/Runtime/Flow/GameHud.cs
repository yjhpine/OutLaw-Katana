using UnityEngine;

namespace OutlawKatana
{
    /// <summary>임시 HUD. 구역 이름, 체력, 남은 적, 포탈 이름, 화면 밖 출구 방향을 표시한다.</summary>
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private GameFlow flow;
        [SerializeField] private Health player;
        [SerializeField] private PixelCamera pixelCamera;

        private GUIStyle infoStyle;
        private GUIStyle labelStyle;

        private void OnGUI()
        {
            if (infoStyle == null)
            {
                infoStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                labelStyle = new GUIStyle(infoStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
            }

            string info = flow.AreaName + "\nHP " + player.Current + " / " + player.Max;
            if (flow.EnemiesLeft > 0)
            {
                info += "\n남은 적 " + flow.EnemiesLeft;
            }

            GUI.Label(new Rect(14f, 10f, 400f, 90f), info, infoStyle);

            Area area = flow.CurrentArea;
            if (area == null)
            {
                return;
            }

            foreach (Portal portal in area.Portals)
            {
                if (portal != null)
                {
                    DrawPortal(portal, portal == flow.Exit);
                }
            }
        }

        private void DrawPortal(Portal portal, bool isExit)
        {
            Vector3 viewport = pixelCamera.Camera.WorldToViewportPoint(portal.transform.position);
            bool onScreen = viewport.x > 0.03f && viewport.x < 0.97f && viewport.y > 0.05f && viewport.y < 0.95f;
            string text = portal.IsOpen ? portal.Label : portal.Label + " (잠김)";

            if (!onScreen)
            {
                if (!isExit)
                {
                    return;
                }

                // 화면 밖 출구는 가장자리에 방향과 거리를 표시한다.
                Vector3 toExit = portal.transform.position - player.transform.position;
                toExit.y = 0f;
                text += " " + Mathf.RoundToInt(toExit.magnitude) + "m";
                viewport.x = Mathf.Clamp(viewport.x, 0.08f, 0.92f);
                viewport.y = Mathf.Clamp(viewport.y, 0.08f, 0.92f);
            }

            float x = viewport.x * Screen.width;
            float y = (1f - viewport.y) * Screen.height;

            if (!onScreen)
            {
                Color previous = GUI.color;
                GUI.color = portal.IsOpen ? Color.green : Color.red;
                GUI.DrawTexture(new Rect(x - 7f, y - 7f, 14f, 14f), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            GUI.Label(new Rect(x - 150f, y - 40f, 300f, 24f), text, labelStyle);
        }
    }
}
