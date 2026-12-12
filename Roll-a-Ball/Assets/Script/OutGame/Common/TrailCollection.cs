using UnityEngine;
using UnityEngine.UI;

namespace Roll_a_Ball.OutGame
{
    // One HUD mesh for both groups. A large pickup fills one gold slot regardless of its price.
    public sealed class TrailCollection : MaskableGraphic
    {
        private GameManager manager;
        private int regular, bonus;
        private int blueCount, goldCount;
        private float pulse;
        private int latest = -1;

        protected override void Start()
        {
            base.Start();
            if (!Application.IsPlaying(gameObject))
            {
                return;
            }

            manager = GameManager.instance;
            if (manager == null)
            {
                return;
            }

            regular = manager.RegularTotal;
            bonus = manager.BonusTotal;
            Refresh();
            manager.CollectedCoinsChanged += Refresh;
        }

        protected override void OnDestroy()
        {
            if (manager != null)
            {
                manager.CollectedCoinsChanged -= Refresh;
            }

            base.OnDestroy();
        }

        private void Refresh()
        {
            if (blueCount != manager.RegularCount || goldCount != manager.BonusCount)
            {
                latest = goldCount != manager.BonusCount
                    ? regular + manager.BonusCount - 1 : manager.RegularCount - 1;
                pulse = manager.HasFullCollection ? 1.1f : .36f;
            }
            blueCount = manager.RegularCount;
            goldCount = manager.BonusCount;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (pulse <= 0)
            {
                return;
            }

            pulse = Mathf.Max(0, pulse - Time.deltaTime);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            int count = regular + bonus;
            if (count == 0)
            {
                return;
            }

            var rect = rectTransform.rect;
            float gap = regular > 0 && bonus > 0 ? 7 : 0;
            float step = (rect.width - gap) / count;
            for (int i = 0; i < count; i++)
            {
                bool gold = i >= regular;
                bool filled = gold ? i - regular < goldCount : i < blueCount;
                float size = Mathf.Min(step * .38f, rect.height * .37f);
                if (gold)
                {
                    size *= 1.15f;
                }

                bool complete = blueCount + goldCount == count;
                float beat = complete ? 1.1f - pulse - i * .68f / count : i == latest ? pulse : 0;
                size *= 1 + .32f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(beat / .36f));
                float x = rect.xMin + (i + .5f) * step + (gold ? gap : 0);
                var tint = gold ? new Color32(188, 106, 13, 255) : new Color32(27, 81, 150, 255);
                if (complete)
                {
                    tint = new Color32(160, 94, 6, 255);
                }

                Diamond(mesh, x, rect.center.y, size, tint);
                if (!filled)
                {
                    Diamond(mesh, x, rect.center.y, size * .66f, new Color32(245, 241, 220, 255));
                }
                else
                {
                    Diamond(mesh, x, rect.center.y + 2, size * .48f,
                    gold || complete ? new Color32(255, 211, 68, 255) : new Color32(95, 215, 255, 255));
                }
            }
        }

        private static void Diamond(VertexHelper mesh, float x, float y, float r, Color32 tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x - r, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, y + r * 1.25f), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x + r, y), tint, Vector2.zero);
            mesh.AddVert(new Vector3(x, y - r * 1.25f), tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
