using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RutinasDialogoController : MonoBehaviour
{
    private enum TipoRutina
    {
        MostrarObjetoTrasFundido,
        OcultarObjeto,
        ActivarUnoDesactivarOtro
    }

    [Serializable]
    private class RutinaConfig
    {
        [Tooltip("Id único para invocar esta rutina desde DialogoOpcion.rutinaAlElegir")]
        public string id;

        [Tooltip("Qué hace esta rutina")]
        public TipoRutina tipo = TipoRutina.MostrarObjetoTrasFundido;

        [Tooltip("Objeto afectado por la rutina (mostrar u ocultar)")]
        public GameObject objetivo;

        [Tooltip("Si está activo, esta rutina realizará un fundido a negro antes/después de aplicar los cambios (usar con MostrarObjetoTrasFundido u otros tipos)")]
        public bool usarFundido = false;

        [Tooltip("Objeto que se activará cuando la rutina sea ActivarUnoDesactivarOtro")]
        public GameObject objetoAActivar;

        [Tooltip("Objeto que se desactivará cuando la rutina sea ActivarUnoDesactivarOtro")]
        public GameObject objetoADesactivar;
    }

    public static RutinasDialogoController Instance { get; private set; }

    [Header("Fundido a negro")]
    [SerializeField] private CanvasGroup pantallaNegra;
    [SerializeField] private float duracionFade = 0.35f;
    [SerializeField] private float mantenerNegro = 0.08f;

    [Header("Rutinas")]
    [SerializeField] private RutinaConfig[] rutinas;

    private Coroutine rutinaFundidoActiva;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        SetAlphaNegro(0f);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void EjecutarRutina(string idRutina)
    {

        if (string.IsNullOrWhiteSpace(idRutina) || rutinas == null || rutinas.Length == 0)
        {
            Debug.LogWarning($"RutinasDialogoController: id vacío o no hay rutinas configuradas ('{idRutina}').", this);
            return;
        }

        RutinaConfig config = BuscarRutina(idRutina);
        if (config == null)
        {
            Debug.LogWarning($"RutinasDialogoController: no existe rutina con id '{idRutina}'.", this);
            return;
        }

        switch (config.tipo)
        {
            case TipoRutina.MostrarObjetoTrasFundido:
                if (rutinaFundidoActiva != null)
                {
                    StopCoroutine(rutinaFundidoActiva);
                }
                rutinaFundidoActiva = StartCoroutine(MostrarObjetoTrasFundido(config.objetivo));
                break;

            case TipoRutina.OcultarObjeto:
                if (config.objetivo != null)
                {
                    if (config.usarFundido)
                    {
                        if (rutinaFundidoActiva != null)
                        {
                            StopCoroutine(rutinaFundidoActiva);
                        }

                        rutinaFundidoActiva = StartCoroutine(OcultarConFundido(config.objetivo));
                    }
                    else
                    {
                        config.objetivo.SetActive(false);
                    }
                }
                else
                {
                    Debug.LogWarning($"RutinasDialogoController: la rutina '{idRutina}' no tiene objetivo para ocultar.", this);
                }
                break;

            case TipoRutina.ActivarUnoDesactivarOtro:
                if (config.usarFundido)
                {
                    if (rutinaFundidoActiva != null)
                    {
                        StopCoroutine(rutinaFundidoActiva);
                    }

                    rutinaFundidoActiva = StartCoroutine(ActivarDesactivarConFundido(config));
                }
                else
                {
                    EjecutarActivarDesactivar(config, idRutina);
                }
                break;
        }
    }

    private IEnumerator OcultarConFundido(GameObject objetivo)
    {
        if (objetivo == null)
        {
            yield break;
        }

        if (pantallaNegra == null)
        {
            Debug.LogWarning("RutinasDialogoController: pantallaNegra no asignada, ocultando sin fundido.", this);
            objetivo.SetActive(false);
            yield break;
        }

        pantallaNegra.gameObject.SetActive(true);
        yield return FadeNegro(1f, duracionFade);
        yield return new WaitForSecondsRealtime(mantenerNegro);
        objetivo.SetActive(false);
        yield return FadeNegro(0f, duracionFade);
        pantallaNegra.gameObject.SetActive(false);
        rutinaFundidoActiva = null;
    }

    private IEnumerator ActivarDesactivarConFundido(RutinaConfig config)
    {
        if (config == null)
        {
            yield break;
        }

        if (pantallaNegra == null)
        {
            Debug.LogWarning("RutinasDialogoController: pantallaNegra no asignada, activando/desactivando sin fundido.", this);
            EjecutarActivarDesactivar(config, config.id);
            yield break;
        }

        pantallaNegra.gameObject.SetActive(true);
        yield return FadeNegro(1f, duracionFade);
        yield return new WaitForSecondsRealtime(mantenerNegro);
        EjecutarActivarDesactivar(config, config.id);
        yield return FadeNegro(0f, duracionFade);
        pantallaNegra.gameObject.SetActive(false);
        rutinaFundidoActiva = null;
    }

    private void EjecutarActivarDesactivar(RutinaConfig config, string idRutina)
    {
        if (config.objetoAActivar == null && config.objetoADesactivar == null)
        {
            Debug.LogWarning($"RutinasDialogoController: la rutina '{idRutina}' no tiene objetos configurados para activar/desactivar.", this);
            return;
        }

        if (config.objetoADesactivar != null)
        {
            config.objetoADesactivar.SetActive(false);
        }

        if (config.objetoAActivar != null)
        {
            config.objetoAActivar.SetActive(true);
        }
    }

    private RutinaConfig BuscarRutina(string idRutina)
    {
        for (int index = 0; index < rutinas.Length; index++)
        {
            if (rutinas[index] != null && string.Equals(rutinas[index].id, idRutina, StringComparison.OrdinalIgnoreCase))
            {
                return rutinas[index];
            }
        }

        return null;
    }

    private IEnumerator MostrarObjetoTrasFundido(GameObject objetivo)
    {
        if (objetivo == null)
        {
            Debug.LogWarning("RutinasDialogoController: la rutina de mostrar objeto no tiene objetivo.", this);
            yield break;
        }

        if (pantallaNegra == null)
        {
            Debug.LogWarning("RutinasDialogoController: pantallaNegra no asignada. Activando objetivo sin fundido: " + objetivo.name, this);
            objetivo.SetActive(true);
            yield break;
        }

        pantallaNegra.gameObject.SetActive(true);

        yield return FadeNegro(1f, duracionFade);
        yield return new WaitForSecondsRealtime(mantenerNegro);

        objetivo.SetActive(true);

        yield return FadeNegro(0f, duracionFade);

        pantallaNegra.gameObject.SetActive(false);
        rutinaFundidoActiva = null;
    }

    private IEnumerator FadeNegro(float alphaObjetivo, float duracion)
    {
        float alphaInicial = pantallaNegra.alpha;
        float elapsed = 0f;

        if (duracion <= 0f)
        {
            SetAlphaNegro(alphaObjetivo);
            yield break;
        }

        while (elapsed < duracion)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duracion);
            SetAlphaNegro(Mathf.Lerp(alphaInicial, alphaObjetivo, t));
            yield return null;
        }

        SetAlphaNegro(alphaObjetivo);
    }

    private void SetAlphaNegro(float alpha)
    {
        if (pantallaNegra == null)
        {
            return;
        }

        pantallaNegra.alpha = alpha;
        pantallaNegra.blocksRaycasts = alpha > 0f;
        pantallaNegra.interactable = alpha > 0f;

        if (alpha <= 0f)
        {
            pantallaNegra.gameObject.SetActive(false);
        }
    }
}
