using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LuzParpadeante : MonoBehaviour
{
    [Header("Light 2D")]
    [SerializeField] private Light2D light2D;

    [Header("Parpadeo")]
    [SerializeField] private float intensidadMinima = 0.3f;
    [SerializeField] private float intensidadMaxima = 1.2f;
    [SerializeField] private float velocidadParpadeo = 1f;

    private void Awake()
    {
        if (light2D == null)
        {
            light2D = GetComponent<Light2D>();
        }
    }

    private void Update()
    {
        float intensidad = Mathf.Lerp(
            intensidadMinima,
            intensidadMaxima,
            Mathf.PingPong(Time.time * velocidadParpadeo, 1f)
        );

        light2D.intensity = intensidad;
    }
}