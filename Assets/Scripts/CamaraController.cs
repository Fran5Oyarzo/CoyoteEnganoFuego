using UnityEngine;

public class CamaraController : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;

    [Header("Seguimiento")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
    [SerializeField] private float smoothTime = 0.15f;

    private Vector3 velocity;

    private void Awake()
    {
        ResolveTarget();
    }

    private void LateUpdate()
    {
        ResolveTarget();

        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        desiredPosition.z = transform.position.z;

        if (smoothTime <= 0f)
        {
            velocity = Vector3.zero;
            transform.position = desiredPosition;
            return;
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            smoothTime,
            Mathf.Infinity,
            Time.unscaledDeltaTime);
    }

    private void ResolveTarget()
    {
        if (target != null)
        {
            return;
        }

        if (JuegoController.Instance != null && JuegoController.Instance.PlayerTransform != null)
        {
            target = JuegoController.Instance.PlayerTransform;
            return;
        }

        CoyoteController player = FindFirstObjectByType<CoyoteController>();
        if (player != null)
        {
            target = player.transform;
        }
    }
}