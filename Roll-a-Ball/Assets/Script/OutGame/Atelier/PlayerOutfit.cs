using UnityEngine;

namespace Roll_a_Ball.OutGame
{
    [RequireComponent(typeof(Player))]
    public sealed class PlayerOutfit : MonoBehaviour
    {
        private OrbDisplay display;
        public Renderer Skin => display ? display.Shell : null;
        private Player player;
        private MeshRenderer original;
        private Camera view;
        private GameManager manager;
        private AudioSource timber;
        private bool dead, wasFlying, goal;
        private Vector3 last, motion;
        private Rigidbody body;
        private float diameter;

        public void Wear(string[] items)
        {
            player = GetComponent<Player>();
            body = GetComponent<Rigidbody>();
            original = GetComponent<MeshRenderer>();
            view = Camera.main;
            manager = GameManager.instance;
            diameter = original.bounds.size.x;
            var host = new GameObject("Travel outfit");
            host.transform.localScale = Vector3.one * diameter;
            display = host.AddComponent<OrbDisplay>();
            display.Build(items, false);
            last = transform.position;
            if (!string.IsNullOrEmpty(items[0]))
            {
                original.forceRenderingOff = true;
            }

            if (items[0] == "wood")
            {
                timber = host.AddComponent<AudioSource>();
                timber.clip = Resources.Load<AudioClip>("Atelier/Timber");
                timber.volume = 0;
                timber.loop = true;
                timber.Play();
            }
            if (manager != null)
            {
                manager.CollectedCoinsChanged += display.Celebrate;
            }
        }

        private void LateUpdate()
        {
            if (!display || !view || (Time.deltaTime <= 0 && !player.AtGoal))
            {
                return;
            }

            float dt = player.AtGoal ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0)
            {
                return;
            }

            if (player.IsRespawning)
            {
                display.gameObject.SetActive(false);
                dead = true;
                return;
            }
            Vector3 center = transform.position / diameter;
            if (dead)
            {
                display.gameObject.SetActive(true);
                display.ResetMotion();
                display.Burst(3, center);
                last = transform.position;
                dead = false;
                motion = Vector3.zero;
                wasFlying = false;
                if (timber)
                {
                    timber.Play();
                }
            }
            if (player.AtGoal && !goal)
            {
                goal = true;
                display.Burst(4, center);
            }
            var raw = body.isKinematic ? (transform.position - last) / dt : body.linearVelocity;
            motion = Vector3.Lerp(motion, Vector3.ClampMagnitude(raw, 24), 1 - Mathf.Exp(-18 * dt));
            var velocity = motion;
            bool flying = (player.IsJumping || body.isKinematic) && !goal;
            if (wasFlying && !flying)
            {
                display.Celebrate();
            }

            wasFlying = flying;
            display.Pose(center, transform.rotation, velocity, Time.time, dt, view, flying);
            last = transform.position;
            if (timber)
            {
                timber.volume = flying || goal ? 0 : Mathf.Clamp01(velocity.magnitude / 4) * GameSettings.SeVolume * .29f;
            }
        }

        private void OnDestroy()
        {
            if (manager != null && display != null)
            {
                manager.CollectedCoinsChanged -= display.Celebrate;
            }

            if (display != null)
            {
                Destroy(display.gameObject);
            }

            if (original != null)
            {
                original.forceRenderingOff = false;
            }
        }
    }
}
