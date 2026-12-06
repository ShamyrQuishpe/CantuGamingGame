using UnityEngine;

// Aura de color que late debajo de un enemigo, para distinguirlo de lejos.
[DisallowMultipleComponent]
public class EnemyAura2D : MonoBehaviour
{
    [SerializeField] private Color color = new Color(0.3f, 0.6f, 1f, 0.55f);
    [SerializeField, Min(0.1f)] private float worldRadius = 0.6f;
    [SerializeField, Min(0f)] private float pulseSpeed = 4f;
    [SerializeField] private int sortingOrder = 9;

    private static Sprite glowSprite;
    private Transform aura;
    private SpriteRenderer auraRenderer;
    private float time;

    private void Awake()
    {
        aura = new GameObject("Aura").transform;
        aura.SetParent(transform, false);
        auraRenderer = aura.gameObject.AddComponent<SpriteRenderer>();
        auraRenderer.sprite = GlowSprite;
        auraRenderer.sortingOrder = sortingOrder;
        time = Random.Range(0f, 10f);
    }

    private void LateUpdate()
    {
        time += Time.deltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed);

        // El aura no gira con el personaje y conserva su tamaño en el mundo.
        aura.rotation = Quaternion.identity;
        Vector3 parentScale = transform.lossyScale;
        float diameter = worldRadius * 2f * Mathf.Lerp(0.9f, 1.1f, pulse);
        aura.localScale = new Vector3(diameter / Mathf.Max(0.0001f, parentScale.x),
            diameter / Mathf.Max(0.0001f, parentScale.y), 1f);
        auraRenderer.color = new Color(color.r, color.g, color.b, color.a * Mathf.Lerp(0.6f, 1f, pulse));
    }

    private static Sprite GlowSprite
    {
        get
        {
            if (glowSprite != null) return glowSprite;
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    
                    float alpha = Mathf.Clamp01(1f - d) * 0.6f + Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) * 8f) * 0.5f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            // pixelsPerUnit = size → el sprite mide 1 unidad.
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            glowSprite.name = "Aura enemigo";
            return glowSprite;
        }
    }
}
