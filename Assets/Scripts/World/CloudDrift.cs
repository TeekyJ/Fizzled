using UnityEngine;

/// <summary>Drifts a cloud slowly across the sky and wraps it around.</summary>
public class CloudDrift : MonoBehaviour
{
    public float speed = 0.7f;
    public float wrapX = 75f;

    private void Update()
    {
        Vector3 p = transform.position;
        p.x += speed * Time.deltaTime;
        if (p.x > wrapX) p.x = -wrapX;
        transform.position = p;
    }
}
