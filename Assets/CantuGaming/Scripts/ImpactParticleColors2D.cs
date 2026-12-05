using UnityEngine;

[DisallowMultipleComponent]
public class ImpactParticleColors2D : MonoBehaviour
{
    [SerializeField] private Color[] colors = { Color.white };

    public Color[] Colors => colors;
}
