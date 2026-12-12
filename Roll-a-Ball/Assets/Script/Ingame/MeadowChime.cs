using Roll_a_Ball.OutGame;
using UnityEngine;

/// <summary>林道のカーブ内側を抜けると風車が回り、順に音階が上がる。</summary>
[RequireComponent(typeof(AudioSource), typeof(BoxCollider))]
public sealed class MeadowChime : MonoBehaviour
{
    [SerializeField] private Transform[] pinwheels;
    [SerializeField] private ParticleSystem petals;
    private float remaining;

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<Player>();
        if (player == null || !player.CanReceiveGameplayContact)
        {
            return;
        }

        remaining = 1.6f;
        petals.Play();
        var bell = GetComponent<AudioSource>();
        bell.PlayOneShot(bell.clip, .58f * GameSettings.SeVolume);
        GetComponent<BoxCollider>().enabled = false;
    }

    private void Update()
    {
        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        float speed = 44 + 260 * remaining;
        foreach (var wheel in pinwheels)
        {
            wheel.Rotate(0, 0, -speed * Time.deltaTime);
        }
    }
}
