using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PuertaNivel : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float fadeOutMusicaDuracion = 0.35f;
    [Header("Transition Fade")]
    [Tooltip("Duración del fade a negro al entrar en la puerta (segundos).")]
    [SerializeField] private float transicionFadeDuracion = 0.35f;
    [Tooltip("Pequeña pausa con pantalla negra antes de cargar la escena (segundos).")]
    [SerializeField] private float transicionNegroDuracion = 0.08f;
    [SerializeField] private Canvas transicionCanvas;
    [SerializeField] private CanvasGroup transicionCanvasGroup;
    [SerializeField] private RawImage transicionOverlay;

    private bool cargandoNivel;
    // Cuando se solicita una transición entre escenas, marcamos esta bandera
    // para que la escena siguiente pueda ejecutar el fade-in desde negro
    private static bool fadeInOnNextScene;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (cargandoNivel || !other.CompareTag(playerTag))
        {
            return;
        }

        StartCoroutine(CargarSiguienteNivel());
    }

    private IEnumerator CargarSiguienteNivel()
    {
        cargandoNivel = true;

        if (MusicaController.Instance != null)
        {
            yield return MusicaController.Instance.FadeOutMusica(fadeOutMusicaDuracion);
        }

        // Si está configurado el fade de transición para esta puerta, ejecutarlo
        if (TieneFadeTransicionConfigurado())
        {
            transicionCanvas.gameObject.SetActive(true);
            yield return FadeTransitionOverlay(1f, transicionFadeDuracion);
            yield return new WaitForSecondsRealtime(transicionNegroDuracion);

            // Indicamos a la siguiente escena que debe hacer fade-in desde negro
            fadeInOnNextScene = true;
        }

        string escenaActual = SceneManager.GetActiveScene().name;

        switch (escenaActual)
        {
            case "Niv1":
                SceneManager.LoadScene("Niv2");
                break;

            case "Niv2":
                SceneManager.LoadScene("Niv3");
                break;

            case "Niv3":
                SceneManager.LoadScene("Niv4");
                break;
                
            case "Niv4":
                SceneManager.LoadScene("Creditos");
                break;
        }

        // Si no hay fade en la escena objetivo, limpiamos el flag por si acaso
        fadeInOnNextScene = false;

        cargandoNivel = false;
    }

    private void Start()
    {
        // Si la escena fue cargada por una transición, buscar un PuertaNivel en la nueva escena
        // que tenga configurado el overlay y ejecutar el fade-in.
        if (fadeInOnNextScene && TieneFadeTransicionConfigurado())
        {
            // Asegurarnos de que el overlay esté activo y opaco al inicio
            transicionCanvas.gameObject.SetActive(true);
            SetTransitionOverlayAlpha(1f);
            StartCoroutine(FadeTransitionOverlay(0f, transicionFadeDuracion));
            fadeInOnNextScene = false;
            return;
        }

        // Normal: asegurar que el canvas de transición esté inactivo y transparente
        ValidarFadeTransicion();
    }

    private void ValidarFadeTransicion()
    {
        if (transicionCanvas == null || transicionCanvasGroup == null || transicionOverlay == null)
        {
            if (transicionCanvas != null)
            {
                transicionCanvas.gameObject.SetActive(false);
            }
            return;
        }

        transicionCanvas.gameObject.SetActive(false);
        SetTransitionOverlayAlpha(0f);
    }

    private bool TieneFadeTransicionConfigurado()
    {
        return transicionCanvas != null && transicionCanvasGroup != null && transicionOverlay != null;
    }

    private IEnumerator FadeTransitionOverlay(float targetAlpha, float duration)
    {
        if (transicionCanvasGroup == null)
        {
            yield break;
        }

        float initialAlpha = transicionCanvasGroup.alpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            SetTransitionOverlayAlpha(targetAlpha);
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetTransitionOverlayAlpha(Mathf.Lerp(initialAlpha, targetAlpha, t));
            yield return null;
        }

        SetTransitionOverlayAlpha(targetAlpha);
    }

    private void SetTransitionOverlayAlpha(float alpha)
    {
        if (transicionCanvasGroup == null)
        {
            return;
        }

        transicionCanvasGroup.alpha = alpha;
        transicionCanvasGroup.blocksRaycasts = alpha > 0f;
        transicionCanvasGroup.interactable = alpha > 0f;

        if (transicionOverlay != null)
        {
            Color color = transicionOverlay.color;
            color.a = alpha;
            transicionOverlay.color = color;
        }
    }
}