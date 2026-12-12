using UnityEngine;

public class JumpPad : MonoBehaviour
{
    [SerializeField] private Transform landing;
    [SerializeField, Tooltip("途中で跳ね返る足場。未設定なら直接着地")]
    private Transform rebound;
    [SerializeField, Min(.3f)] private float duration = 1.55f;
    [SerializeField, Min(.1f)] private float height = 3f;
    [SerializeField] private DeepForest forest;
    [SerializeField] private AudioClip launchSound;
    private Rigidbody passenger;
    private Vector3 origin;
    private float flightTime;
    private bool firstLeg;

    private void FixedUpdate()
    {
        if (passenger == null)
        {
            return;
        }

        flightTime += Time.fixedDeltaTime;
        float t = Mathf.Clamp01(flightTime / duration);
        Vector3 target = firstLeg ? rebound.position : landing.position;
        target.y = origin.y;
        Vector3 arc = Vector3.up * (4f * height * t * (1f - t));
        // 最初のコインまでに橋の中心線へ寄せる。
        Vector3 start = !firstLeg && rebound != null ? rebound.position : transform.position;
        Vector3 forward = Vector3.ProjectOnPlane(target - start, Vector3.up).normalized;
        Vector3 lateral = Vector3.ProjectOnPlane(origin - target, forward);
        float align = Mathf.SmoothStep(0f, 1f, t * 4f);
        passenger.MovePosition(Vector3.Lerp(origin, target, t) + lateral * (t - align) + arc);
        if (t >= 1f)
        {
            passenger.position = target;
            if (firstLeg)
            {
                firstLeg = false;
                origin = target;
                flightTime = 0f;
                LaunchFeedback();
                return;
            }
            Release();
        }
    }

    private void OnDisable() => Release();

    private void LaunchFeedback()
    {
        if (forest != null)
        {
            forest.Launch(origin, duration);
        }

        if (launchSound != null && TryGetComponent(out AudioSource audioSource))
        {
            audioSource.PlayOneShot(launchSound, Roll_a_Ball.OutGame.GameSettings.SeVolume);
        }
    }

    private void Release()
    {
        if (passenger == null)
        {
            return;
        }

        passenger.isKinematic = false;
        passenger.linearVelocity = Vector3.zero;
        if (forest != null)
        {
            forest.Land(passenger.position);
        }

        passenger = null;
    }

    [SerializeField, Tooltip("プレイヤーに与えるジャンプ力")]
    private float jumpForce = 10;//ジャンプするときに与える力

    [SerializeField, Tooltip("ジャンプ台のクールタイム")]
    private float jumpcool = 0.03f;

    // 経過した時間
    private float elapsedTime;

    /// <summary>
    /// ジャンプ台を再使用できるまでの経過時間を更新する
    /// </summary>
    private void Update()
    {
        if (elapsedTime < jumpcool)
        {
            elapsedTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// クールタイムを満たした接触でプレイヤーを跳ね上げる
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (elapsedTime < jumpcool)
        {
            return;
        }
        elapsedTime = 0f;

        if (!other.CompareTag("Player"))//プレイヤー以外との衝突の場合処理しない
        {
            return;
        }
        var player = other.GetComponent<Player>();//プレイヤー取得

        if (player != null)
        {
            if (landing == null)
            {
                player.Jump(jumpForce);
                return;
            }
            if (passenger != null || !player.CanReceiveGameplayContact)
            {
                return;
            }

            var body = player.GetComponent<Rigidbody>();
            if (body.isKinematic)
            {
                return;
            }

            passenger = body;
            firstLeg = rebound != null;
            origin = passenger.position;
            flightTime = 0f;
            passenger.isKinematic = true;
            LaunchFeedback();
        }
        else
        {
            Debug.LogWarning($"JumpPad: Player タグの接触オブジェクト {other.name} に Player コンポーネントがないためジャンプできません。", other);
        }
    }
}
