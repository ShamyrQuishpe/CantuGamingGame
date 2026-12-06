using UnityEngine;


[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator2D : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.1f)] private float framesPerSecond = 10f;
    [SerializeField, Min(0f)] private float idleSpeedThreshold = 0.1f;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private float time;

    public void Setup(Sprite[] newFrames, float fps)
    {
        frames = newFrames;
        framesPerSecond = Mathf.Max(0.1f, fps);
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0) spriteRenderer.sprite = frames[0];
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponentInParent<Rigidbody2D>();
        time = Random.Range(0f, 1f);
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        bool moving = body == null || body.linearVelocity.sqrMagnitude > idleSpeedThreshold * idleSpeedThreshold;
        // Quieto sigue animando, pero a un tercio de la velocidad.
        time += Time.deltaTime * (moving ? 1f : 0.35f);
        int index = Mathf.FloorToInt(time * framesPerSecond) % frames.Length;
        if (frames[index] != null) spriteRenderer.sprite = frames[index];
    }
}
