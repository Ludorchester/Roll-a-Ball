using Roll_a_Ball.OutGame;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The water plane is also the upper face of a trigger, never a solid floor.
[DefaultExecutionOrder(3000)]
public sealed class RiverCurrent : MonoBehaviour
{
    [SerializeField] private Renderer surface;
    public Bounds SurfaceBounds => surface.bounds;
    [SerializeField] private ParticleSystem splash;
    [SerializeField] private AudioSource stream, feedback;
    [SerializeField] private AudioClip splashSound, recovery, checkpoint;
    [SerializeField] private Transform wheel;
    private Camera view, mirror;
    private UniversalAdditionalCameraData cameraData;
    private CameraOverrideOption depthOption, colorOption;
    private RenderTexture reflection;
    private MaterialPropertyBlock properties;
    private Player player;
    private Vector3 lastSpawn;
    private bool submerged;

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        player.TryGetCheckpointPose(out lastSpawn, out _);
        properties = new MaterialPropertyBlock();
        view = Camera.main;
        if (view == null)
        {
            return;
        }

        cameraData = view.GetUniversalAdditionalCameraData();
        depthOption = cameraData.requiresDepthOption;
        colorOption = cameraData.requiresColorOption;
        cameraData.requiresDepthOption = CameraOverrideOption.On;
        cameraData.requiresColorOption = CameraOverrideOption.On;
        var obj = new GameObject("River reflection", typeof(Camera)) { hideFlags = HideFlags.HideAndDontSave };
        mirror = obj.GetComponent<Camera>();
        mirror.enabled = false;
        var data = mirror.GetUniversalAdditionalCameraData();
        data.renderShadows = false;
        data.requiresColorOption = CameraOverrideOption.Off;
        data.requiresDepthOption = CameraOverrideOption.Off;
        data.renderPostProcessing = false;
    }

    private void OnDestroy()
    {
        if (cameraData != null)
        {
            cameraData.requiresDepthOption = depthOption;
            cameraData.requiresColorOption = colorOption;
        }
        if (mirror != null)
        {
            Destroy(mirror.gameObject);
        }

        if (reflection != null)
        { reflection.Release(); Destroy(reflection); }
    }

    private void OnTriggerStay(Collider other)
    {
        if (player == null || other.GetComponentInParent<Player>() != player || player.IsRespawning)
        {
            return;
        }

        if (!player.GetComponent<PlayerRespawnController>().TryDie(.52f))
        {
            return;
        }

        submerged = true;
        Vector3 hit = player.transform.position;
        hit.y = transform.position.y;
        splash.transform.position = hit;
        splash.Play(true);
        feedback.PlayOneShot(splashSound, GameSettings.SeVolume);
        properties.SetVector("_Impact", new Vector4(hit.x, hit.z, Time.time, 1));
        surface.SetPropertyBlock(properties);
    }

    private void LateUpdate()
    {
        if (player == null)
        {
            return;
        }

        wheel.Rotate(Vector3.forward, -22f * Time.deltaTime);
        float distance = Mathf.Max(0, player.transform.position.y - transform.position.y);
        stream.volume = Mathf.Lerp(.47f, .13f, distance / 2.5f) * GameSettings.SeVolume;
        if (submerged && !player.IsRespawning)
        {
            submerged = false;
            feedback.PlayOneShot(recovery, GameSettings.SeVolume);
        }
        if (player.TryGetCheckpointPose(out var pos, out _) && pos != lastSpawn)
        {
            lastSpawn = pos;
            feedback.PlayOneShot(checkpoint, GameSettings.SeVolume);
        }
        if (view == null || mirror == null || !surface.isVisible)
        {
            return;
        }

        RenderReflection();
    }

    private void RenderReflection()
    {
        if (reflection == null)
        {
            int width = Mathf.Clamp(view.pixelWidth / 2, 320, 896);
            reflection = new RenderTexture(width, Mathf.RoundToInt(width / view.aspect), 24)
            { name = "River reflection", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }
        float level = transform.position.y;
        mirror.CopyFrom(view);
        mirror.enabled = false;
        mirror.targetTexture = reflection;
        mirror.cullingMask = view.cullingMask & ~(1 << surface.gameObject.layer) & ~(1 << 5);
        mirror.useOcclusionCulling = false;
        mirror.allowMSAA = false;
        mirror.clearFlags = CameraClearFlags.SolidColor;
        mirror.backgroundColor = new Color(.64f, .84f, .96f);
        var flip = Matrix4x4.Scale(new Vector3(1, -1, 1));
        flip.m13 = 2 * level;
        mirror.transform.position = flip.MultiplyPoint(view.transform.position);
        var matrix = view.worldToCameraMatrix * flip;
        mirror.worldToCameraMatrix = matrix;
        var normal = matrix.MultiplyVector(Vector3.up);
        var point = matrix.MultiplyPoint(Vector3.up * (level + .025f));
        mirror.projectionMatrix = view.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, point)));
        var invert = GL.invertCulling;
        try
        {
            GL.invertCulling = !invert;
            RenderPipeline.SubmitRenderRequest(mirror, new UniversalRenderPipeline.SingleCameraRequest { destination = reflection });
        }
        finally { GL.invertCulling = invert; }
        properties.SetTexture("_Reflection", reflection);
        properties.SetFloat("_MirrorReady", 1);
        surface.SetPropertyBlock(properties);
    }
}
