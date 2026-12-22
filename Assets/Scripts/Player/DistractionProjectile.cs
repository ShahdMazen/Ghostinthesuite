using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class DistractionProjectile : MonoBehaviour
{
    [SerializeField, Min(0f)] private float noiseRadius = 8f;

    private Rigidbody body;
    private bool hasLanded;

    public event Action<Vector3, float> Landed;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    public void Initialize(float radius)
    {
        noiseRadius = Mathf.Max(0f, radius);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasLanded)
        {
            return;
        }

        hasLanded = true;
        if (body != null)
        {
            body.isKinematic = true;
        }

        Landed?.Invoke(transform.position, noiseRadius);
        Destroy(gameObject, 20f);
    }
}

