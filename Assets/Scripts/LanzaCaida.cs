using UnityEngine;

public class LanzaCaida : MonoBehaviour
{
    [Header("Velocidad y Desaceleración")]
    public float velocidadInicial = 15f;     
    public float velocidadFinal = 2f;        
    public float tiempoDesaceleracion = 2f;  

    private float velocidadActual;
    private float tiempoTranscurrido = 0f;
    private bool estaActivada = false;

    void Start()
    {
        velocidadActual = velocidadInicial;
    }

}