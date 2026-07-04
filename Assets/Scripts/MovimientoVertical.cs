using UnityEngine;

public class MovimientoVerticalSuave : MonoBehaviour
{
    [SerializeField] private float amplitud = 3f;
    [SerializeField] private float velocidad = 1f;

    private Vector3 posicionInicial;

    private void Start()
    {
        posicionInicial = transform.position;
    }

    private void Update()
    {
        transform.position = posicionInicial +
            Vector3.up * Mathf.Sin(Time.time * velocidad) * amplitud;
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<CoyoteController>() != null)
        {
            collision.transform.SetParent(transform);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.GetComponent<CoyoteController>() != null)
        {
            collision.transform.SetParent(null);
        }
    }
}