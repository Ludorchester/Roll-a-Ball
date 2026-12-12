using UnityEngine;

namespace Roll_a_Ball.OutGame
{
    public sealed class AtelierPreview : MonoBehaviour
    {
        private const int DisplayLayer = 30;
        private Camera lens;
        private OrbDisplay model;
        private Transform backdrop;
        private Renderer background;
        private int slot;
        private float elapsed;
        private bool icon, jumping;
        private Vector3 last;
        public RenderTexture Texture { get; private set; }

        public void Open(int width, int height, bool thumbnail = false)
        {
            icon = thumbnail;
            transform.position = new Vector3(0, -3000, 0);
            gameObject.layer = DisplayLayer;
            Texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Atelier view" };
            lens = new GameObject("Product lens", typeof(Camera)).GetComponent<Camera>();
            lens.transform.SetParent(transform, false);
            lens.transform.localPosition = Vector3.back * 9;
            lens.orthographic = true;
            lens.targetTexture = Texture;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.black;
            lens.nearClipPlane = .1f;
            lens.farClipPlane = 18;
            lens.cullingMask = 1 << DisplayLayer;
            lens.enabled = !thumbnail;
            lens.allowHDR = false;
            var bg = new GameObject("Studio", typeof(MeshFilter), typeof(MeshRenderer)) { layer = DisplayLayer };
            backdrop = bg.transform;
            backdrop.SetParent(transform, false);
            backdrop.localPosition = Vector3.forward * 5;
            bg.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            background = bg.GetComponent<MeshRenderer>();
            background.sharedMaterial = AtelierTheme.Load()?.StagePreviewMaterial;
        }

        public void Show(string[] outfit, int category, Color color)
        {
            if (model)
            {
                model.gameObject.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(model.gameObject);
                }
                else
                {
                    DestroyImmediate(model.gameObject);
                }
            }
            slot = category;
            var go = new GameObject("Display model") { layer = DisplayLayer };
            go.transform.SetParent(transform, false);
            model = go.AddComponent<OrbDisplay>();
            model.Build(outfit, true);
            var mp = new MaterialPropertyBlock();
            mp.SetColor("_Hue", color);
            background.SetPropertyBlock(mp);
            lens.orthographicSize = slot >= 3 ? (slot == 3 ? 1.93f : 2.48f) : slot == 1 ? (icon ? 1.36f : 1.42f) : slot == 2 ? (icon ? .54f : .96f) : .91f;
            if (!icon && slot <= 2 && model.Buddy)
            {
                lens.orthographicSize = slot == 1 ? 1.68f : 1.16f;
            }

            float h = lens.orthographicSize * 2;
            backdrop.localScale = new Vector3(h * Texture.width / Texture.height, h, 1);
            Replay();
        }

        public void Replay()
        {
            elapsed = 0;
            jumping = false;
            model.ResetMotion();
            last = Position(0);
            if (slot >= 3)
            {
                model.Burst(slot, last);
            }
        }

        public void Reward(bool purchase)
        {
            Replay();
            model.Spark(last, purchase);
        }

        public void Jump()
        {
            Replay();
            jumping = true;
            model.Celebrate();
        }

        private Vector3 Position(float t)
        {
            if (slot == 1)
            {
                float x = Mathf.Sin(t * 1.65f - 1.35f) * (icon ? .89f : 1.39f);
                return new Vector3(x - (model.Buddy ? .31f : 0), Mathf.Sin(t * 3.3f) * .31f + .09f, 0);
            }
            if (slot >= 3)
            {
                return Vector3.down * (slot == 4 ? .87f : .38f);
            }

            if (slot == 2 && icon)
            {
                return Vector3.zero;
            }

            float offset = model.Buddy ? -.38f : 0;
            return new Vector3(offset + .11f * Mathf.Sin(t * 2), model.Buddy ? -.17f : -.06f, 0);
        }

        private void Update()
        {
            if (!icon && model)
            {
                Advance(Time.unscaledDeltaTime);
            }
        }

        public void Advance(float dt)
        {
            elapsed += dt;
            if (elapsed > (slot == 3 ? 2 : slot == 4 ? 3.2f : 8))
            {
                Replay();
            }

            var pos = Position(elapsed);
            bool airborne = jumping && elapsed < .93f;
            if (airborne)
            {
                pos.y += Mathf.Sin(Mathf.PI * elapsed / .93f) * (model.Buddy ? .24f : .34f);
            }

            var velocity = (pos - last) / Mathf.Max(.0001f, dt);
            if (slot != 1 && !airborne)
            {
                velocity.x = 3.3f * Mathf.Cos(elapsed * 2);
            }

            model.Pose(pos, Quaternion.Euler(8, elapsed * 37, -elapsed * (slot == 1 ? 144 : 32)), velocity, elapsed, dt, lens, airborne);
            if (slot == 2 && icon)
            {
                model.Ball.gameObject.SetActive(false);
                model.Buddy.localPosition = Vector3.zero;
            }
            last = pos;
        }

        public void RenderIcon() => lens.Render();

        private void OnDestroy()
        {
            if (lens)
            {
                lens.targetTexture = null;
            }

            if (Texture)
            {
                Texture.Release();
                if (Application.isPlaying)
                {
                    Destroy(Texture);
                }
                else
                {
                    DestroyImmediate(Texture);
                }
            }
        }
    }
}
