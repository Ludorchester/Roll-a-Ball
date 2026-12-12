using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roll_a_Ball.OutGame
{
    // Positions are expressed in ball diameters. Keep the ribbon and bursts in one dynamic mesh.
    internal sealed class AtelierEffects
    {
        private readonly Mesh mesh = new Mesh { name = "Atelier particles" };
        private readonly List<Vector3> vertices = new List<Vector3>(1024), uv = new List<Vector3>(1024);
        private readonly List<Color> colors = new List<Color>(1024);
        private readonly List<int> indices = new List<int>(1536);
        private readonly List<Vector3> history = new List<Vector3>(40);
        private readonly string[] slots;
        private readonly OrbDisplay owner;
        private readonly Color[] rainbow = { C("FF4665"), C("FF9435"), C("FFE64A"), C("56E682"), C("40DDED"), C("7091FF"), C("C574FF") };
        private static readonly Color mint = C("52FFE1"), yellow = C("FFD65C"), pink = C("FF94BD"), blue = C("5DD4FF"), green = C("68D654");
        private static Color C(string s) => OrbDisplay.Paint(s);
        private Vector3 right, up, origin;
        private float age, length, sample;
        private string effect;

        public AtelierEffects(OrbDisplay root, string[] gear)
            : this(root.Node("Particle brush", root.transform, Vector3.zero).gameObject)
        {
            owner = root;
            slots = gear;
        }

        internal AtelierEffects(GameObject go)
        {
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("Atelier/Confetti");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(mesh);
            }
            else
            {
                Object.DestroyImmediate(mesh);
            }
        }
        public void Spark(Vector3 point, bool purchase)
        {
            origin = point;
            age = 0;
            length = purchase ? 1.25f : .7f;
            effect = purchase ? "purchase" : "equip";
        }
        public void Burst(int slot, Vector3 at)
        {
            effect = slots[slot];
            origin = at;
            age = 0;
            length = slot == 3 ? 1.38f : 2.3f;
        }
        public void Clear() { history.Clear(); effect = null; mesh.Clear(); }
        private static float Rand(int i) => Mathf.Repeat(Mathf.Sin(i * 43.177f) * 391.7f, 1);
        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint, int mode)
        {
            int i = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            uv.Add(new Vector3(-1, -1, mode));
            uv.Add(new Vector3(1, -1, mode));
            uv.Add(new Vector3(1, 1, mode));
            uv.Add(new Vector3(-1, 1, mode));
            for (int j = 0; j < 4; j++)
            {
                colors.Add(tint);
            }

            indices.Add(i);
            indices.Add(i + 1);
            indices.Add(i + 2);
            indices.Add(i);
            indices.Add(i + 2);
            indices.Add(i + 3);
        }
        internal void Stamp(Vector3 p, float size, Color color, int type, float angle = 0, float ratio = 1)
        {
            var x = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * size * ratio;
            var y = (up * Mathf.Cos(angle) - right * Mathf.Sin(angle)) * size;
            Quad(p - x - y, p + x - y, p + x + y, p - x + y, color, type);
        }
        internal void Ring(Vector3 p, float size, Color tint)
        {
            var x = Vector3.right * size;
            var z = (up.y > .99f ? Vector3.forward + Vector3.up * .35f : Vector3.forward) * size;
            Quad(p - x - z, p + x - z, p + x + z, p - x + z, tint, 4);
        }

        internal void Begin(Camera cam)
        {
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            uv.Clear();
            right = cam.transform.right;
            up = cam.transform.up;
        }
        public void Draw(Vector3 center, Vector3 velocity, float time, float dt, Camera cam, bool flying)
        {
            Begin(cam);
            if (!string.IsNullOrEmpty(slots[1]))
            {
                Trail(center, velocity, time, dt, flying);
            }

            if (slots[2] == "spirit")
            {
                var pt = owner.Buddy.localPosition + cam.transform.forward * .24f;
                Stamp(pt, .68f, mint, 1);
                for (int i = 0; i < 5; i++)
                {
                    Stamp(pt + right * (.41f * Mathf.Cos(i * 2 + time)) + up * (.36f * Mathf.Sin(i * 5 + time)), .055f, yellow, 6);
                }
            }
            if (!string.IsNullOrEmpty(effect) && (age += dt) < length)
            {
                Celebration(age / length, time);
            }

            Flush();
        }
        internal void Flush()
        {
            mesh.Clear();
            if (vertices.Count == 0)
            {
                return;
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private void Trail(Vector3 center, Vector3 velocity, float t, float dt, bool flying)
        {
            sample += dt;
            if (sample >= .032f)
            {
                sample %= .032f;
                if (history.Count >= 36)
                {
                    history.RemoveAt(35);
                }

                history.Insert(0, center);
            }
            string id = slots[1];
            float speed = Mathf.Clamp01(velocity.magnitude / 4);
            var axis = up;
            if (history.Count > 3 && (history[0] - history[3]).sqrMagnitude > .001f)
            {
                axis = Vector3.Cross(history[0] - history[3], Vector3.Cross(up, right)).normalized;
            }

            if (id == "rainbow" || id == "comet" || id == "surf")
            {
                float width = id == "rainbow" ? (flying ? .49f : .26f) : .19f;
                int bands = id == "rainbow" ? 7 : 1;
                if (id == "surf" && up.y < .99f)
                {
                    axis = Vector3.Cross(velocity.normalized, Vector3.up);
                }

                for (int j = 1; j < history.Count; j++)
                {
                    float f = 1 - j / 36f;
                    for (int k = 0; k < bands; k++)
                    {
                        var tint = bands == 7 ? rainbow[k] : id == "surf" ? blue : Color.Lerp(rainbow[0], yellow, f);
                        tint.a = f * (id == "surf" ? .44f : 1);
                        var a = axis * ((2f * k / bands - 1) * width);
                        var b = axis * ((2f * (k + 1) / bands - 1) * width);
                        var offset = id == "surf" ? Vector3.down * .467f : Vector3.zero;
                        var q = history[j - 1] + offset;
                        var p = history[j] + offset;
                        Quad(q + a * (f + .028f), q + b * (f + .028f), p + b * f, p + a * f, tint, 0);
                    }
                }
            }
            for (int j = 1; j < history.Count; j++)
            {
                var p = history[j];
                if ((p - center).sqrMagnitude < .15f)
                {
                    continue;
                }

                float f = j / 36f;
                int seed = Mathf.FloorToInt(t / .032f) - j;
                float r = Rand(seed);
                p += right * ((r - .5f) * f * .93f);
                Color col = id == "leaf" ? Color.Lerp(green, yellow, r) : id == "bloom" ? Color.Lerp(pink, Color.white, r) : id == "surf" ? blue : id == "comet" ? rainbow[1] : id == "wisp" ? mint : yellow;
                col.a = 1 - f * f;
                if (id == "leaf" || id == "bloom")
                {
                    p.y += .5f * Mathf.Sin(f * 4.1f) * r - .24f;
                    Stamp(p, .055f + .091f * r, col, id == "leaf" ? 3 : 2, t * 3 + seed, .68f);
                }
                else if (id == "surf")
                {
                    p.y += -.36f + Mathf.Sin(f * Mathf.PI) * r * .66f;
                    Stamp(p, .033f + r * .052f, col, 7);
                }
                else
                {
                    p.y += Mathf.Sin(j * .6f + t) * .12f + f * r * .53f;
                    Stamp(p, id == "comet" ? .19f * (1 - f) * (.6f + speed) : .105f, col, id == "wisp" || id == "comet" ? 1 : 6);
                }
            }
        }

        private void Celebration(float f, float t)
        {
            if (effect == "rune" || effect == "ripple")
            {
                for (int k = 0; k < 3; k++)
                {
                    var c = effect == "rune" ? Color.Lerp(rainbow[6], pink, k * .46f) : blue;
                    c.a = 1 - f;
                    Ring(origin - Vector3.up * .42f, (.32f + f * 1.91f) * (1 - k * .19f), c);
                }
            }
            int num = effect == "fireworks" ? 120 : effect == "swarm" ? 21 : 55;
            for (int i = 0; i < num; i++)
            {
                float a = i * 2.39996f, r = Rand(i), b = Rand(i + 101);
                Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var c = rainbow[i % 7];
                var p = origin;
                float size = .118f;
                int type = 6;
                switch (effect)
                {
                    case "purchase":
                    case "equip":
                        float radius = effect == "purchase" ? .28f + Mathf.Sqrt(f) * (.56f + r) : 1.25f - .82f * f;
                        a += f * 2;
                        p += (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius;
                        c = effect == "purchase" ? Color.Lerp(yellow, Color.white, r) : mint;
                        size = (.04f + .09f * b) * (1 - f);
                        break;
                    case "fireworks":
                        int burst = i % 3;
                        float s = Mathf.Clamp01(f * 1.55f - burst * .24f);
                        if (s <= 0 || s >= 1)
                        {
                            continue;
                        }

                        p += right * ((burst - 1) * 1.52f) + Vector3.up * (1.4f + burst * .43f);
                        p += (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Sqrt(s) * (1 + r * .92f) - Vector3.up * s * s;
                        c = Color.Lerp(rainbow[burst * 2], Color.white, b * .6f);
                        size = .13f * (1 - s);
                        type = 1;
                        break;
                    case "swarm":
                        a += t * 2;
                        p += right * (Mathf.Sin(a) * (1.74f - f * .48f)) + Vector3.up * (f * 3.3f + b - .6f);
                        c.a = 1 - f * f;
                        Stamp(p, .22f, c, 5, Mathf.Sin(i + t) * .65f, .26f + .9f * Mathf.Abs(Mathf.Cos(t * 13 + i)));
                        continue;
                    case "sakura":
                        p += right * ((r - .5f) * 5.2f) + up * (.38f + 4.6f * Mathf.Sin(f * 3.34f) * b - f);
                        c = Color.Lerp(pink, Color.white, r);
                        type = 2;
                        size = .09f + .09f * b;
                        break;
                    case "rune":
                        p += radial * (1.42f * f + .32f) + Vector3.up * (.55f * Mathf.Sin(a * 4 + t) + f);
                        c = Color.Lerp(pink, rainbow[6], r);
                        break;
                    case "gather":
                        p += (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (.9f + b * 1.8f) * (1 - f);
                        c = yellow;
                        type = i % 3 == 0 ? 6 : 1;
                        break;
                    default:
                        p += radial * (f * 1.7f) + Vector3.up * (Mathf.Sin(f * 3.2f) * r * 1.7f - .41f);
                        type = 7;
                        c = blue;
                        size = .077f;
                        break;
                }
                c.a = Mathf.Min(1, (1 - f) * 3);
                Stamp(p, size, c, type, a + t * 2);
            }
        }
    }
}
