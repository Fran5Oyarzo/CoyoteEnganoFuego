using UnityEngine;

public class MovimientoHorizontal : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidad = 2f;
    [SerializeField] private float distancia = 3f;

    private Vector3 posicionInicial;
    private int direccion = 1;

    private void Start()
    {
        posicionInicial = transform.position;
    }

    private void Update()
    {
        float limiteIzquierdo = posicionInicial.x - distancia;
        float limiteDerecho = posicionInicial.x + distancia;

        Vector3 posicionActual = transform.position;
        posicionActual.x += direccion * velocidad * Time.deltaTime;

        if (posicionActual.x >= limiteDerecho)
        {
            posicionActual.x = limiteDerecho;
            direccion = -1;
        }
        else if (posicionActual.x <= limiteIzquierdo)
        {
            posicionActual.x = limiteIzquierdo;
            direccion = 1;
        }

        transform.position = posicionActual;
    }
}