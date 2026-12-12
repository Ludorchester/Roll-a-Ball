using Roll_a_Ball.OutGame;
using UnityEngine;

public sealed class LeapingTrout : MonoBehaviour
{
    [SerializeField] private Transform fish;
    [SerializeField] private ParticleSystem spray;
    [SerializeField] private AudioClip splash;
    private Transform player;
    private float nextLeap;
    private float start;
    private const float Flight = .91f;

    private void Start()
    {
        player = FindFirstObjectByType<Player>().transform;
        fish.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (fish.gameObject.activeSelf)
        {
            float t = Mathf.Clamp01((Time.time - start) / Flight);
            fish.localPosition = new Vector3(0, 4.7f * t * (1 - t) - .16f, 3.1f * t);
            fish.localRotation = Quaternion.LookRotation(new Vector3(0, 4.7f * (1 - 2 * t), 3.1f));
            if (t >= 1)
            {
                fish.gameObject.SetActive(false);
                spray.Play();
                AudioSource.PlayClipAtPoint(splash, spray.transform.position, .15f * GameSettings.SeVolume);
                nextLeap = Time.time + 7.5f;
            }
        }
        else if (player != null && Time.time >= nextLeap &&
                 (player.position - transform.position).sqrMagnitude < 54f)
        {
            start = Time.time;
            fish.localPosition = Vector3.down * .16f;
            fish.gameObject.SetActive(true);
        }
    }
}
