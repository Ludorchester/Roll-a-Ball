using UnityEngine;
using UnityEngine.Rendering;

namespace Roll_a_Ball.OutGame
{
    // Unit-diameter presentation shared by the product renderer and the live player.
    public sealed class OrbDisplay : MonoBehaviour
    {
        private Transform ball, buddy, left, right, eyes, leaf, ring;
        private string[] slots;
        private Renderer shell;
        public Renderer Shell => shell;
        private Material finish;
        private MaterialPropertyBlock props;
        private AtelierEffects fx;
        private Vector3 follow, lastVelocity, lean;
        private float cheer;
        private bool initialized;
        public Transform Ball => ball;
        public Transform Buddy => buddy;
        public static Color Paint(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;

        public Transform Node(string label, Transform parent, Vector3 at)
        {
            var go = new GameObject(label) { layer = gameObject.layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go.transform;
        }

        private Transform Part(Transform parent, Vector3 at, Vector3 size, string hex, int style = 0)
        {
            var part = Node("Enamel", parent, at);
            var sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            part.localScale = size / sphere.bounds.size.x;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = sphere;
            var r = part.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = finish;
            r.shadowCastingMode = style == 0 ? ShadowCastingMode.Off : ShadowCastingMode.On;
            props.Clear();
            props.SetColor("_Tint", Paint(hex));
            props.SetFloat("_Style", style);
            r.SetPropertyBlock(props);
            return part;
        }

        public void Build(string[] outfit, bool preview)
        {
            props = new MaterialPropertyBlock();
            slots = (string[])outfit.Clone();
            finish = Resources.Load<Material>("Atelier/Orb");
            ball = Node("Ball", transform, Vector3.zero);
            int style = System.Array.IndexOf(new[] { "", "aqua", "apple", "football", "wood", "crystal", "cosmos", "gold" }, slots[0]);
            if (preview || style > 0)
            {
                shell = Part(ball, Vector3.zero, Vector3.one, "B3DE44", Mathf.Max(0, style)).GetComponent<Renderer>();
                shell.shadowCastingMode = ShadowCastingMode.On;
            }
            if (style == 2)
            {
                Part(ball, new Vector3(0, .525f, 0), new Vector3(.052f, .21f, .052f), "683219").localRotation = Quaternion.Euler(0, 0, -13);
                leaf = Part(ball, new Vector3(.135f, .58f, 0), new Vector3(.32f, .12f, .146f), "74BF39");
            }
            if (style == 6)
            {
                ring = Node("Orbit", transform, Vector3.zero);
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * Mathf.PI / 12;
                    Part(ring, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .658f, new Vector3(.029f, .034f, .192f), i % 6 == 0 ? "FFF0A1" : "B1E6FF")
                        .localRotation = Quaternion.Euler(0, -15 * i, 0);
                }
                Part(ring, new Vector3(.66f, 0, 0), Vector3.one * .124f, "FFD382");
            }
            if (!string.IsNullOrEmpty(slots[2]))
            {
                BuildBuddy(slots[2]);
            }

            fx = new AtelierEffects(this, slots);
        }

        private void BuildBuddy(string id)
        {
            buddy = Node("Companion", transform, Vector3.zero);
            bool chick = id == "chick", fairy = id == "spirit";
            if (chick)
            {
                Part(buddy, new Vector3(0, -.1f, 0), new Vector3(.41f, .4f, .39f), "F4A82C");
                Part(buddy, new Vector3(0, -.09f, -.105f), new Vector3(.31f, .35f, .24f), "FFF0AE");
                Part(buddy, new Vector3(0, .08f, 0), new Vector3(.52f, .46f, .47f), "FFD65A");
                Part(buddy, new Vector3(0, .052f, -.236f), new Vector3(.125f, .069f, .111f), "F47C22");
                for (int i = 0; i < 3; i++)
                {
                    Part(buddy, new Vector3(.049f * (i - 1), .292f, 0), new Vector3(.054f, .13f, .049f), "FFB227").localRotation = Quaternion.Euler(0, 0, 25 * (1 - i));
                }
            }
            else if (fairy)
            {
                Part(buddy, Vector3.zero, new Vector3(.47f, .56f, .42f), "9AFFDD");
                Part(buddy, new Vector3(0, .012f, -.133f), new Vector3(.389f, .31f, .19f), "155469");
                Part(buddy, new Vector3(0, .297f, 0), new Vector3(.038f, .156f, .038f), "6DC784");
            }
            else
            {
                Part(buddy, Vector3.zero, new Vector3(.088f, .35f, .096f), "211863");
            }

            eyes = Node("Eyes", buddy, new Vector3(0, chick ? .099f : .03f, -.204f));
            for (int s = -1; s <= 1; s += 2)
            {
                Transform wing = Node("Wing", buddy, new Vector3(s * (chick ? .184f : fairy ? .17f : .014f), -.036f, 0));
                if (s < 0)
                {
                    left = wing;
                }
                else
                {
                    right = wing;
                }

                if (chick || fairy)
                {
                    Part(eyes, new Vector3(.098f * s, 0, 0), new Vector3(.052f, .082f, .047f), fairy ? "FFF8AC" : "301D28");
                    Part(eyes, new Vector3(.098f * s - .009f, .019f, -.022f), Vector3.one * .019f, "FFFFFF");
                    Part(buddy, new Vector3(.157f * s, .038f, -.175f), new Vector3(.064f, .031f, .035f), fairy ? "72F9C7" : "FF9162");
                    if (chick)
                    {
                        Part(buddy, new Vector3(.095f * s, -.29f, -.049f), new Vector3(.14f, .066f, .185f), "F48721");
                    }
                    else
                    {
                        Part(buddy, new Vector3(.08f * s, .353f, 0), new Vector3(.224f, .091f, .102f), "BADC54").localRotation = Quaternion.Euler(0, 0, 32 * s);
                    }

                    Part(wing, new Vector3(.06f * s, 0, 0), new Vector3(.169f, .118f, .253f), chick ? "FFE38D" : "D7FFF0");
                }
                else
                {
                    for (int j = 0; j < 2; j++)
                    {
                        var p = new Vector3(s * (j == 0 ? .196f : .15f), j == 0 ? .14f : -.085f, 0);
                        var size = new Vector3(j == 0 ? .39f : .276f, j == 0 ? .333f : .24f, .046f);
                        Part(wing, p, size, "202959").localRotation = Quaternion.Euler(0, 0, 32 * s);
                        Part(wing, p + Vector3.back * .008f, Vector3.Scale(size, new Vector3(.82f, .82f, 1.12f)), j == 0 ? "44CCFF" : "8974FE").localRotation = Quaternion.Euler(0, 0, 32 * s);
                        Part(wing, p + new Vector3(.051f * s, .03f, -.029f), Vector3.one * .061f, "FFF4A3");
                    }
                    Part(buddy, new Vector3(.05f * s, .18f, 0), new Vector3(.02f, .175f, .02f), "362362").localRotation = Quaternion.Euler(0, 0, -s * 27);
                }
            }
        }

        public void Celebrate() => cheer = .85f;
        public void Spark(Vector3 at, bool purchase) { Celebrate(); fx.Spark(at, purchase); }
        public void ResetMotion() { initialized = false; lean = lastVelocity = Vector3.zero; fx.Clear(); }
        public void Burst(int slot, Vector3 position) { fx.Burst(slot, position); Celebrate(); }

        public void Pose(Vector3 center, Quaternion rotation, Vector3 velocity, float time, float dt, Camera view, bool flying)
        {
            ball.localPosition = center;
            ball.localRotation = rotation;
            if (leaf)
            {
                leaf.localRotation = Quaternion.Euler(0, 0, 18 + 10 * Mathf.Sin(time * 7));
            }

            if (ring)
            { ring.localPosition = center; ring.localRotation = Quaternion.Euler(22, time * 42, -26); }
            if (slots[0] == "aqua")
            {
                Vector3 impulse = velocity - lastVelocity;
                lean = Vector3.ClampMagnitude(lean * Mathf.Exp(-dt * 3) + impulse * .085f, .48f);
                lastVelocity = velocity;
                shell.GetPropertyBlock(props);
                props.SetVector("_Motion", new Vector4(lean.x + lean.y * .38f, lean.z, Mathf.Abs(lean.y) * 5, 0));
                shell.SetPropertyBlock(props);
            }
            cheer = Mathf.Max(0, cheer - dt);
            if (buddy)
            {
                bool chick = slots[2] == "chick";
                var horizontal = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
                var offset = horizontal * .95f - Vector3.ClampMagnitude(velocity * .09f, .32f);
                offset.y = chick ? -.165f : .53f;
                Vector3 target = offset;
                follow = initialized ? Vector3.Lerp(follow, target, 1 - Mathf.Exp(-dt * 9)) : target;
                var bounce = chick ? Mathf.Abs(Mathf.Sin(time * 13)) * Mathf.Min(.139f, velocity.magnitude * .038f) : Mathf.Sin(time * 3) * .118f;
                var separation = follow.normalized * Mathf.Max(.83f, follow.magnitude);

                buddy.localPosition = center + separation + Vector3.up * (bounce + Mathf.Sin(cheer * 3.696f) * .38f);
                buddy.rotation = Quaternion.LookRotation(view.transform.forward, Vector3.up) * Quaternion.Euler(-12, 16, slots[2] == "butterfly" ? 360 * cheer / .85f : Mathf.Sin(time * 4) * 6);
                float flap = Mathf.Sin(time * (chick ? 14 : 20)) * (chick ? 22 : 51);
                left.localRotation = Quaternion.Euler(0, -flap, chick ? flap : 0);
                right.localRotation = Quaternion.Euler(0, flap, chick ? -flap : 0);
                eyes.localScale = new Vector3(1, Mathf.Sin(time * 2.68f) > .984f ? .11f : 1, 1);
            }
            initialized = true;
            fx.Draw(center, velocity, time, dt, view, flying);
        }

        private void OnDestroy() => fx?.Dispose();
    }
}
