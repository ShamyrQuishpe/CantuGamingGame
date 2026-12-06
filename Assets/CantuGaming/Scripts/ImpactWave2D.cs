using UnityEngine;


public class ImpactWave2D : MonoBehaviour
{
    private const float Duration = 0.35f;
    private const int Segments = 40;
    private const int SparkCount = 8;

    private static Material sharedMaterial;

    private LineRenderer line;
    private Transform[] sparks;
    private SpriteRenderer[] sparkRenderers;
    private Vector2[] sparkDirections;
    private Color color;
    private float size;
    private float time;

    public static void Spawn(Vector2 position, Color color, float size)
    {
        GameObject go = new GameObject("Onda de choque");
        go.transform.position = position;
        go.AddComponent<ImpactWave2D>().Setup(color, size);
    }

    private void Setup(Color waveColor, float waveSize)
    {
        color = waveColor;
        size = Mathf.Max(0.2f, waveSize);

        if (sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) sharedMaterial = new Material(shader);
        }

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Segments;
        line.sortingOrder = 25;
        if (sharedMaterial != null) line.sharedMaterial = sharedMaterial;

        sparks = new Transform[SparkCount];
        sparkRenderers = new SpriteRenderer[SparkCount];
        sparkDirections = new Vector2[SparkCount];
        float offset = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < SparkCount; i++)
        {
            float angle = offset + i * Mathf.PI * 2f / SparkCount;
            sparkDirections[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.7f, 1.2f);
            GameObject spark = new GameObject("Chispa");
            spark.transform.SetParent(transform, false);
            spark.transform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 45f);
            sparks[i] = spark.transform;
            sparkRenderers[i] = spark.AddComponent<SpriteRenderer>();
            sparkRenderers[i].sprite = ShieldPrimitiveSprite.Square;
            sparkRenderers[i].sortingOrder = 26;
        }
        UpdateVisual(0f);
    }

    private void Update()
    {
        time += Time.deltaTime;
        float p = Mathf.Clamp01(time / Duration);
        UpdateVisual(p);
        if (p >= 1f) Destroy(gameObject);
    }

    private void UpdateVisual(float p)
    {
        float eased = 1f - (1f - p) * (1f - p);
        float radius = Mathf.Lerp(0.15f, 0.9f, eased) * size;
        float width = Mathf.Lerp(0.14f, 0.02f, p) * size;
        Color c = new Color(color.r, color.g, color.b, 1f - p);

        line.startWidth = width;
        line.endWidth = width;
        line.startColor = c;
        line.endColor = c;
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }

        Color sparkColor = Color.Lerp(Color.white, color, p);
        sparkColor.a = 1f - p;
        float sparkScale = Mathf.Lerp(0.16f, 0.04f, p) * size;
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i].localPosition = sparkDirections[i] * (radius * 1.25f);
            sparks[i].localScale = Vector3.one * sparkScale;
            sparkRenderers[i].color = sparkColor;
        }
    }
}
