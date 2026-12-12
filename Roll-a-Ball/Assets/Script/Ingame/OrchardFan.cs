using Roll_a_Ball.OutGame;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(AudioSource))]
public sealed class OrchardFan : MonoBehaviour
{
    private const float MotorVolumeScale = .2f;

    [SerializeField] private Transform rotor;
    [SerializeField] private Transform[] leaves;
    [SerializeField] private ParticleSystem gust;
    [SerializeField] private float acceleration;
    [SerializeField] private float phase;
    [SerializeField] private Transform windsock;
    private AudioSource motor;
    private float gustBoost;

    // The visible gust, the motor and the force all follow the same cycle.
    private float StrengthAt(float time) => Mathf.SmoothStep(.08f, 1f, .5f + .5f * Mathf.Sin(time * 1.32f + phase));

    private void Awake()
    {
        motor = GetComponent<AudioSource>();
        gustBoost = StageSelectionContext.SelectedStageId == "stage-3" ? 1.3f : 1f;
    }

    private void Update()
    {
        float power = StrengthAt(Time.time);
        // 羽根と吹き流しが先に動き、風が足場に届くまでに判断できる時間を作る。
        float leading = StrengthAt(Time.time + .55f);
        if (windsock != null)
        {
            windsock.localRotation = Quaternion.Euler(Mathf.Lerp(74f, 3f, leading) + Mathf.Sin(Time.time * 9) * 3, 0, 0);
        }

        rotor.Rotate(0, 0, -(74 + 420 * leading) * Time.deltaTime);
        // Several orchard fans can be audible together, so keep their motor bed below gameplay SE.
        motor.volume = (.08f + leading * acceleration * .055f) * MotorVolumeScale * GameSettings.SeVolume;
        motor.pitch = .65f + .48f * leading;
        var emission = gust.emission;
        emission.rateOverTime = 1 + 28 * power * gustBoost;
        var main = gust.main;
        main.startSpeed = 2 + 7 * power * gustBoost;
        for (int i = 0; i < leaves.Length; i++)
        {
            leaves[i].localRotation = Quaternion.Euler(8 + power * 44 + Mathf.Sin(Time.time * 8 + i) * 7, 0, i % 2 == 0 ? 9 : -12);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        var body = other.attachedRigidbody;
        if (body != null && !body.isKinematic && body.TryGetComponent(out Player player) && player.CanReceiveGameplayContact)
        {
            float strength = StrengthAt(Time.fixedTime);
            body.AddForce(transform.forward * (acceleration * strength * Mathf.Lerp(1, gustBoost, strength)), ForceMode.Acceleration);
        }
    }
}
