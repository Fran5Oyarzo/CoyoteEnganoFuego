using UnityEngine;

public class EstrellaCaida : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadCaida = -5f;

    [Header("Rotación")]
    public float velocidadGiro = 180f;

    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.down * velocidadCaida;
        }
    }

    void Update()
    {
        transform.Rotate(0, 0, velocidadGiro * Time.deltaTime);
    }
}