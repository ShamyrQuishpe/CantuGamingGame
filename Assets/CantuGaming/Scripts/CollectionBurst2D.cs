using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CollectionBurst2D : MonoBehaviour
{
    [SerializeField, Range(8, 15)] private int particleCount = 10;
    [SerializeField, Range(0.3f, 0.6f)] private float particleLifetime = 0.45f;
    [SerializeField, Min(0f)] private float particleSpeed = 2f;
    [SerializeField, Min(0.01f)] private float particleSize = 0.12f;
    [SerializeField] private int sortingOrder = 15;

    private static Material particleMaterial;
    private ParticleSystem particles;
    private bool played;

    private void Awake()
    {
        particles = GetComponent<ParticleSystem>();
        if (particles == null) particles = gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = particleLifetime;
        main.startLifetime = particleLifetime;
        main.startSpeed = 0f;
        main.startSize = particleSize;
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpeed = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.useUnscaledTime = true;
        main.maxParticles = particleCount;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = GetComponent<ParticleSystemRenderer>();
        if (renderer == null) renderer = gameObject.AddComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.maxParticleSize = 1f;
        renderer.sortingLayerID = 0; // Default, la capa usada por los recolectables.
        renderer.sortingOrder = sortingOrder;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            if (particleMaterial == null) particleMaterial = new Material(shader);
            renderer.sharedMaterial = particleMaterial;
        }
    }

    public static void Spawn(CollectionBurst2D prefab, Vector3 position, params Color[] colors)
    {
        if (prefab == null) return;
        CollectionBurst2D burst = Instantiate(prefab, position, Quaternion.identity);
        burst.Play(colors, Vector2.zero, false);
    }

    public static void SpawnImpact(CollectionBurst2D prefab, Vector3 position, Vector2 normal, Color[] colors)
    {
        if (prefab == null) return;
        CollectionBurst2D burst = Instantiate(prefab, position, Quaternion.identity);
        burst.Play(colors, normal.normalized, true);
    }

    private void Play(Color[] colors, Vector2 normal, bool directional)
    {
        if (played) return;
        played = true;
        particles.Play();

        float phase = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < particleCount; i++)
        {
            float angle = directional
                ? Mathf.Atan2(normal.y, normal.x) + (i / (float)(particleCount - 1) - 0.5f) * Mathf.PI * 0.75f
                : phase + i * Mathf.PI * 2f / particleCount;
            ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams();
            particle.position = Vector3.zero;
            particle.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * particleSpeed;
            particle.startColor = colors != null && colors.Length > 0 ? colors[i % colors.Length] : Color.white;
            particle.startLifetime = particleLifetime;
            particle.startSize = particleSize;
            particles.Emit(particle, 1);
        }

        StartCoroutine(Cleanup());
    }

    private IEnumerator Cleanup()
    {
        yield return new WaitForSecondsRealtime(particleLifetime + 0.1f);
        Destroy(gameObject);
    }
}
