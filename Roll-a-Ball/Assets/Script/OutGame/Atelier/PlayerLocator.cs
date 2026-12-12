using UnityEngine;
using UnityEngine.UI;

namespace Roll_a_Ball.OutGame
{
    public sealed class PlayerLocator : MonoBehaviour
    {
        private Canvas hud;
        private RectTransform marker;
        private Player player;
        private Camera lens;

        private void Start()
        {
            player = GetComponent<Player>();
            lens = Camera.main;
            hud = new GameObject("Player locator", typeof(Canvas)).GetComponent<Canvas>();
            hud.renderMode = RenderMode.ScreenSpaceOverlay;
            hud.sortingOrder = -10;
            marker = new GameObject("Pointer", typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(hud.transform, false);
            var sprite = Resources.Load<Sprite>("Atelier/Panel");
            for (int i = 0; i < 2; i++)
            {
                var dot = new GameObject("Beacon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                dot.transform.SetParent(marker, false);
                dot.sprite = sprite;
                dot.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                dot.raycastTarget = false;
                dot.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 19 : 13);
                dot.color = i == 0 ? new Color(.06f, .12f, .09f, .92f) : new Color(1, .94f, .48f);
            }
        }

        private void LateUpdate()
        {
            if (!lens)
            {
                return;
            }

            var p = lens.WorldToScreenPoint(transform.position);
            hud.enabled = p.z > 0 && player.CanReceiveGameplayContact && !UiInputScope.BlocksPlayer;
            float scale = Screen.height / 1080f;
            marker.localScale = Vector3.one * scale;
            marker.position = new Vector3(p.x, p.y + (69 + 3 * Mathf.Sin(Time.time * 3)) * scale, 0);
        }
        private void OnDestroy()
        {
            if (hud)
            {
                Destroy(hud.gameObject);
            }
        }
    }
}
