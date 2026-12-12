using System.Collections.Generic;
using UnityEngine;

namespace Roll_a_Ball.OutGame
{
    // Each site stays where it was discovered, even after its pickup disappears.
    public sealed class WoodlandEncounters : MonoBehaviour
    {
        private sealed class Site
        {
            public Vector3 point;
            public float phase, bloom, quiet;
            public bool heard, water;
        }

        private readonly List<Site> sites = new List<Site>();
        private Camera lens;
        private Rigidbody body;
        private Player player;
        private GameObject brush;
        private AtelierEffects fx;
        private AudioSource song;
        private AudioClip bell;
        private RiverCurrent river;
        private bool twilight;
        private int discoveries;
        private float finale = -10;
        private Vector3 clearing;
        private Vector3 right, up;
        private static readonly Color Honey = new Color(1, .79f, .24f);
        private static readonly Color Mint = new Color(.24f, 1, .76f);
        private static readonly Color Sky = new Color(.36f, .81f, 1);
        private static readonly float[] Scale = { 1, 1.125f, 1.25f, 1.5f, 1.66667f, 2 };

        private void Start()
        {
            lens = Camera.main;
            player = GetComponent<Player>();
            body = GetComponent<Rigidbody>();
            twilight = StageSelectionContext.SelectedStageId == "stage-2";
            river = FindFirstObjectByType<RiverCurrent>();
            brush = new GameObject("Forest encounters");
            fx = new AtelierEffects(brush);
            song = brush.AddComponent<AudioSource>();
            song.playOnAwake = false;
            bell = AudioClip.Create("Dewdrop", 26460, 1, 22050, false);
            var samples = new float[bell.samples];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 22050f, a = 2 * Mathf.PI * 523.25f * t;
                samples[i] = Mathf.Min(1, t * 80) * Mathf.Exp(-5 * t) * (Mathf.Sin(a) + .28f * Mathf.Sin(a * 2.01f) + .1f * Mathf.Sin(a * 3.98f)) * .5f;
            }
            bell.SetData(samples, 0);
            if (!lens)
            {
                return;
            }

            AddSite(transform.position);
            foreach (var coin in FindObjectsByType<Coin>(FindObjectsSortMode.InstanceID))
            {
                AddSite(coin.transform.position);
            }

            foreach (var checkpoint in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (checkpoint.name == "CheckPoint")
                {
                    AddSite(checkpoint.transform.position);
                }
            }
        }

        private void AddSite(Vector3 anchor)
        {
            // Skip high airborne pickups and keep each clearing separate.
            bool water = river && anchor.y < 1.85f;
            foreach (var other in sites)
            {
                if ((other.point - anchor).sqrMagnitude < 16)
                {
                    return;
                }
            }

            Vector3 side = Vector3.ProjectOnPlane(lens.transform.right, Vector3.up).normalized;
            Vector3 forward = Vector3.Cross(side, Vector3.up);
            if (sites.Count % 2 == 1)
            {
                side = -side;
            }

            for (int i = 0; i < 16; i++)
            {
                float angle = i * 2.4f;
                Vector3 candidate = anchor + (side * Mathf.Cos(angle) + forward * Mathf.Sin(angle)) *
                    (water ? 3.3f + i * .14f : 2.35f - i * .075f);
                bool floor = Physics.Raycast(candidate + Vector3.up * .6f, Vector3.down, out var hit, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (water)
                {
                    var bounds = river.SurfaceBounds;
                    candidate.y = bounds.center.y;
                    if (floor || !bounds.Contains(candidate) ||
                        Physics.CheckSphere(candidate + Vector3.up * .6f, .84f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!floor || hit.normal.y < .76f || hit.rigidbody || Mathf.Abs(hit.point.y - anchor.y) > 1.65f)
                    {
                        continue;
                    }

                    candidate = hit.point;
                }
                sites.Add(new Site { point = candidate, phase = sites.Count * 2.39996f, water = water });
                return;
            }
        }

        private void LateUpdate()
        {
            if (!lens || fx == null || Time.deltaTime <= 0)
            {
                return;
            }

            float time = Time.time;
            right = lens.transform.right;
            up = lens.transform.up;
            fx.Begin(lens);
            foreach (var site in sites)
            {
                float distance = Vector3.Distance(transform.position, site.point);
                if (distance > 17)
                { site.bloom = site.quiet = 0; continue; }
                float reach = site.water ? 6.5f : 4.2f;
                bool near = distance < reach && player.CanReceiveGameplayContact && !body.isKinematic;
                bool slow = near && body.linearVelocity.sqrMagnitude < 5.76f;
                site.bloom = Mathf.MoveTowards(site.bloom, near ? 1 : 0, Time.deltaTime * (near ? 1.5f : .42f));
                site.quiet = Mathf.MoveTowards(site.quiet, slow ? 1 : 0, Time.deltaTime * (slow ? .52f : .8f));
                if (site.quiet > .85f && !site.heard && !song.isPlaying)
                {
                    site.heard = true;
                    song.pitch = Scale[discoveries % Scale.Length] * (twilight ? .75f : 1);
                    song.PlayOneShot(bell, .21f * GameSettings.SeVolume);
                    if (++discoveries == 3)
                    {
                        clearing = transform.position;
                        finale = time;
                        StartCoroutine(Chord());
                    }
                }
                if (site.water)
                {
                    Stream(site, time);
                }
                else if (twilight)
                {
                    Fireflies(site, time);
                }
                else
                {
                    Meadow(site, time);
                }
            }
            if (time - finale < 5 && !player.IsRespawning)
            {
                Festival(time - finale);
            }

            fx.Flush();
        }

        private System.Collections.IEnumerator Chord()
        {
            for (int i = 3; i < Scale.Length; i++)
            {
                yield return new WaitForSeconds(.32f);
                song.pitch = Scale[i] * (twilight ? .75f : 1);
                song.PlayOneShot(bell, .18f * GameSettings.SeVolume);
            }
        }

        private void Festival(float seconds)
        {
            for (int i = 0; i < 72; i++)
            {
                float f = (seconds - i * .024f) / 3.22f;
                if (f <= 0 || f >= 1)
                {
                    continue;
                }

                float a = i * 2.4f + f * (twilight ? 5 : 2);
                float width = 1.2f + f * 3;
                var p = clearing + right * (Mathf.Cos(a) * width) + lens.transform.forward * (Mathf.Sin(a) * width);
                p += Vector3.up * (.32f + f * (2.3f + i % 5 * .5f));
                var color = twilight ? Color.Lerp(Mint, Honey, i % 3 * .5f) : river ? Color.Lerp(Sky, Color.white, i % 4 * .33f) :
                    Color.Lerp(new Color(1, .45f, .57f), Honey, i % 5 * .25f);
                color.a = Mathf.Sin(f * Mathf.PI);
                fx.Stamp(p, .16f, color, 1);
                fx.Stamp(p, .1f, color, twilight ? 6 : river ? 7 : 2, a, .75f);
            }
        }

        private void Meadow(Site site, float t)
        {
            for (int i = 0; i < 11; i++)
            {
                float a = site.phase + 2.4f * i;
                float spread = .11f * Mathf.Sqrt(i);
                Vector3 p = site.point + new Vector3(Mathf.Cos(a) * spread, .08f, Mathf.Sin(a) * spread);
                float size = .04f + .065f * Mathf.SmoothStep(0, 1, site.bloom * 2 - i * .09f);
                fx.Stamp(p, .11f, new Color(.33f, .7f, .19f), 3, .7f * Mathf.Sin(a), .41f);
                p += Vector3.up * (size * 1.7f) + right * (.025f * Mathf.Sin(2 * t + a));
                Color tint = Color.Lerp(new Color(1, .49f, .53f), new Color(1, .98f, .74f), .5f + .5f * Mathf.Cos(a));
                for (int k = 0; k < 5; k++)
                {
                    float b = k * 1.25664f + a;
                    fx.Stamp(p + (right * Mathf.Cos(b) + up * Mathf.Sin(b)) * size * .64f, size * .53f, tint, 7);
                }
                fx.Stamp(p - lens.transform.forward * .02f, size * .45f, Honey, 7);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = t * (1.2f + i * .17f) + site.phase + i * 2.4f;
                float f = i == 0 ? site.bloom : Mathf.Clamp01(site.quiet * 2 - i * .32f);
                Vector3 p = site.point + right * (Mathf.Sin(a) * (.28f + f * .95f)) + Vector3.up * (.48f + f * (.78f + .32f * Mathf.Cos(a * 2)));
                fx.Stamp(p, .13f * (1 + f * .55f), i % 2 == 0 ? Honey : Sky, 8, Mathf.Cos(a) * .56f, .28f + Mathf.Abs(Mathf.Sin(t * 10 + i)));
            }
        }

        private void Fireflies(Site site, float t)
        {
            for (int i = 0; i < 54; i++)
            {
                float a = i * 2.4f + site.phase;
                Vector3 air = site.point + new Vector3(Mathf.Cos(a + t * .47f), .98f + .74f * Mathf.Sin(t * .78f + a), Mathf.Sin(a + t * .36f)) * (.5f + i * .017f);
                float b = i * Mathf.PI / 27;
                float wing = .52f + 2.5f * Mathf.Abs(Mathf.Sin(2 * b)) + .45f * Mathf.Cos(b);
                Vector3 shape = site.point + Vector3.up * (1.34f + .1f * Mathf.Sin(t * 2)) +
                    (right * (Mathf.Sin(b) * (1.04f + .19f * Mathf.Cos(t * 4))) + up * Mathf.Cos(b) * .77f) * wing * .39f;
                float f = Mathf.SmoothStep(0, 1, site.quiet);
                Vector3 p = Vector3.Lerp(air, shape, f);
                var tint = Color.Lerp(Mint, Honey, .5f + .5f * Mathf.Sin(a));
                tint.a = (.18f + .82f * site.bloom) * (.65f + .35f * Mathf.Sin(a + t * 3));
                fx.Stamp(p, .095f, tint, 1);
                fx.Stamp(p, .025f, tint, 7);
            }
        }

        private void Stream(Site site, float t)
        {
            var water = site.point + Vector3.up * .07f;
            for (int i = 0; i < 3; i++)
            {
                float f = Mathf.Repeat(t * .34f + i / 3f + site.phase, 1);
                var c = Color.Lerp(Sky, Mint, site.bloom);
                c.a = (1 - f) * (.32f + .65f * site.bloom);
                fx.Ring(water, .14f + f * 1.36f, c);
            }
            if (site.quiet < .35f)
            {
                return;
            }

            float arc = Mathf.Repeat(t * .37f + site.phase, 1) * 2.5f;
            if (arc > 1)
            {
                return;
            }

            float strength = Mathf.SmoothStep(0, 1, (site.quiet - .35f) * 2);
            for (int i = 0; i < 12; i++)
            {
                float f = arc - i * .014f;
                if (f < 0)
                {
                    continue;
                }

                Vector3 p = water + right * ((f - .5f) * 1.65f) + Vector3.up * (4 * f * (1 - f) * 1.6f * strength);
                fx.Stamp(p, (.17f - .01f * i) * strength, Color.Lerp(Honey, Mint, i / 12f), 1);
                fx.Stamp(p, .074f * strength, Honey, 7);
                if (i == 0)
                {
                    fx.Stamp(p, .18f * strength, Honey, 3, Mathf.Atan2((1 - 2 * f) * 6.4f, 1.65f) - 1.57f, .46f);
                }
            }
        }

        private void OnDestroy()
        {
            fx?.Dispose();
            if (brush)
            {
                Destroy(brush);
            }

            if (bell)
            {
                Destroy(bell);
            }
        }
    }
}
