using UnityEngine;
using UnityEngine.Tilemaps;

public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Tilemap boundsTilemap;

    private float cameraZ;
    private Camera viewCamera;

    private static float shakeAmount;
    private static float shakeTime;
    private static float shakeDuration;

    // Sacudida corta de cámara para los choques.
    public static void Shake(float amount, float duration)
    {
        if (amount <= 0f || duration <= 0f) return;
        if (shakeTime > 0f && amount < shakeAmount * (shakeTime / shakeDuration)) return;
        shakeAmount = amount;
        shakeDuration = duration;
        shakeTime = duration;
    }

    public Transform Target => target;

    public void SetTarget(Transform followTarget)
    {
        target = followTarget;
    }

    private void Awake()
    {
        cameraZ = transform.position.z;
        viewCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 position = new Vector3(target.position.x, target.position.y, cameraZ);
        if (boundsTilemap != null && viewCamera != null && viewCamera.orthographic)
        {
            BoundsInt cells = boundsTilemap.cellBounds;
            Vector3 min = boundsTilemap.CellToWorld(cells.min);
            Vector3 max = boundsTilemap.CellToWorld(cells.max);
            float halfHeight = viewCamera.orthographicSize;
            float halfWidth = halfHeight * viewCamera.aspect;
            position.x = ClampOrCenter(position.x, min.x, max.x, halfWidth);
            position.y = ClampOrCenter(position.y, min.y, max.y, halfHeight);
        }
        if (shakeTime > 0f)
        {
            shakeTime = Mathf.Max(0f, shakeTime - Time.unscaledDeltaTime);
            Vector2 offset = Random.insideUnitCircle * shakeAmount * (shakeTime / shakeDuration);
            position.x += offset.x;
            position.y += offset.y;
        }
        transform.position = position;
    }

    private void OnDisable()
    {
        shakeTime = 0f;
    }

    private static float ClampOrCenter(float value, float min, float max, float halfSize)
    {
        return max - min <= halfSize * 2f
            ? (min + max) * 0.5f
            : Mathf.Clamp(value, min + halfSize, max - halfSize);
    }
}
