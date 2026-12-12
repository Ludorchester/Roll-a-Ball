using Roll_a_Ball.OutGame;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class DeepForest : MonoBehaviour
{
    [SerializeField] private AudioSource effects;
    [SerializeField] private AudioClip fracture;
    [SerializeField] private AudioClip recovery;
    [SerializeField] private AudioClip checkpoint;
    [SerializeField] private Volume flightVolume;
    [SerializeField] private TrailRenderer wake;
    [SerializeField] private Transform ripple;
    private float rippleAge = 1f;
    private float airborneUntil;
    private Player player;
    private bool respawning;
    private Vector3 lastSpawn;

    public void Launch(Vector3 position, float duration)
    {
        airborneUntil = Time.time + duration;
        if (wake != null)
        {
            if (!wake.emitting)
            {
                wake.Clear();
            }

            wake.transform.position = position;
            wake.emitting = true;
        }
        Pulse(position);
    }

    public void Land(Vector3 position)
    {
        airborneUntil = 0f;
        if (wake != null)
        {
            wake.emitting = false;
        }

        Pulse(position);
    }

    private void Pulse(Vector3 position)
    {
        if (ripple == null)
        {
            return;
        }

        ripple.position = position - Vector3.up * .24f;
        rippleAge = 0f;
        ripple.localScale = Vector3.one * .3f;
        ripple.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        if (player == null)
        {
            return;
        }

        if (wake != null && wake.emitting)
        {
            wake.transform.position = player.transform.position;
        }

        if (flightVolume != null)
        {
            flightVolume.weight = Mathf.MoveTowards(flightVolume.weight,
                Time.time < airborneUntil && !player.IsRespawning ? 1f : 0f, Time.deltaTime * 4f);
        }

        if (ripple != null && rippleAge < 1f)
        {
            rippleAge += Time.deltaTime * 2.6f;
            ripple.localScale = Vector3.one * Mathf.Lerp(.3f, 4f, rippleAge);
            if (rippleAge >= 1f)
            {
                ripple.gameObject.SetActive(false);
            }
        }
    }

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        player.TryGetCheckpointPose(out lastSpawn, out _);
        var sun = RenderSettings.sun;
        if (sun == null)
        {
            sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
        }

        if (sun != null)
        {
            sun.intensity = 0.82f;
            sun.color = new Color(0.78f, 0.94f, 1f);
        }
    }

    private void Update()
    {
        if (player == null)
        {
            return;
        }

        if (respawning != player.IsRespawning)
        {
            respawning = player.IsRespawning;
            effects.PlayOneShot(respawning ? fracture : recovery, GameSettings.SeVolume);
        }
        if (player.TryGetCheckpointPose(out var spawn, out _) && spawn != lastSpawn)
        {
            lastSpawn = spawn;
            effects.PlayOneShot(checkpoint, GameSettings.SeVolume);
        }
    }
}
