using Roll_a_Ball.OutGame;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class LogCrossing : MonoBehaviour
{
    [SerializeField] private Transform logs;
    [SerializeField] private AudioClip creak;
    [SerializeField, Range(0f, .25f), Tooltip("丸太の揺れに合わせて入力へ加える横ブレ。最大値 0.12 は約 7 度のずれです。")]
    private float steeringDriftAmount = .12f;
    private AudioSource roll;
    private Rigidbody ball;
    private float weight;

    public Vector3 PlayerSteeringDrift =>
        transform.right * (Mathf.Sin(Time.time * 6f) * weight * steeringDriftAmount);

    private void Awake() => roll = GetComponent<AudioSource>();
    private void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody == null || !other.attachedRigidbody.TryGetComponent<Player>(out _))
        {
            return;
        }

        ball = other.attachedRigidbody;
        AudioSource.PlayClipAtPoint(creak, ball.position, .55f * GameSettings.SeVolume);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.attachedRigidbody == ball)
        {
            ball = null;
        }
    }

    private void Update()
    {
        bool onDeck = ball != null && !ball.isKinematic;
        weight = Mathf.MoveTowards(weight, onDeck ? 1 : 0, Time.deltaTime * 4f);
        float speed = onDeck ? Mathf.Clamp01(ball.linearVelocity.magnitude / 4) : 0;
        roll.volume = speed * .42f * GameSettings.SeVolume;
        roll.pitch = .62f + .68f * speed;
        // Keep the collision deck stable while the timber flexes.
        logs.localRotation = Quaternion.Euler(0, 0, weight * Mathf.Sin(Time.time * 6) * 1.65f);
        logs.localPosition = Vector3.down * (.025f * weight);
    }
}
