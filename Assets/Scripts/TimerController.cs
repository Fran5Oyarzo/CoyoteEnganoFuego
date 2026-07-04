using UnityEngine;
using TMPro;

public class TimerController : MonoBehaviour
{
    public static TimerController Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text timerText;

    private float tiempoRestante;
    private bool timerActivo;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!timerActivo)
            return;

        tiempoRestante -= Time.deltaTime;

        if (tiempoRestante <= 0)
        {
            tiempoRestante = 0;
            timerActivo = false;

            Debug.Log("¡Tiempo agotado!");
        }

        ActualizarTexto();
    }

    public void IniciarTemporizador(float segundos)
    {
        tiempoRestante = segundos;
        timerActivo = true;

        if (timerText != null)
        {
            timerText.gameObject.SetActive(true);
        }

        ActualizarTexto();
    }

    public void DetenerTemporizador()
    {
        timerActivo = false;

        if (timerText != null)
        {
            timerText.gameObject.SetActive(false);
        }
    }

    private void ActualizarTexto()
    {
        if (timerText == null)
            return;

        int minutos = Mathf.FloorToInt(tiempoRestante / 60);
        int segundos = Mathf.FloorToInt(tiempoRestante % 60);

        timerText.text = minutos.ToString("00") + ":" + segundos.ToString("00");
    }
}