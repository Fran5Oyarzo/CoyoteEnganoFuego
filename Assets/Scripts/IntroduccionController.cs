using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class IntroduccionController : MonoBehaviour
{
    [Serializable]
    public class PasoIntroduccion
    {
        [Tooltip("Objetos que se activan cuando este paso queda visible.")]
        [SerializeField] private GameObject[] activar;

        [Tooltip("Objetos que se desactivan cuando este paso queda visible.")]
        [SerializeField] private GameObject[] desactivar;

        public void Activar()
        {
            SetActiveRange(activar, true);
            SetActiveRange(desactivar, false);
        }

        public void Desactivar()
        {
            SetActiveRange(activar, false);
            SetActiveRange(desactivar, true);
        }

        private static void SetActiveRange(GameObject[] objetos, bool active)
        {
            if (objetos == null)
            {
                return;
            }

            for (int index = 0; index < objetos.Length; index++)
            {
                if (objetos[index] != null)
                {
                    objetos[index].SetActive(active);
                }
            }
        }
    }

    [Header("Canvas")]
    [SerializeField] private Canvas introCanvas;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private CanvasGroup blackFadeGroup;

    [Header("Secuencia")]
    [SerializeField] private PasoIntroduccion[] pasos;

    [Header("Tiempo")]
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float blackHoldDuration = 0.15f;

    [Header("Transición")]
    [Tooltip("Nombre de la escena que se cargará cuando termine la introducción. Dejar vacío para no cargar ninguna escena.")]
    [SerializeField] private string nextSceneName = "";

    private InputAction spaceAction;
    private Coroutine introRoutine;
    private int pasoActual;
    private bool esperandoEspacio;
    private bool sequenceFinished;

    private void Awake()
    {
        if (introCanvas == null || contentGroup == null || blackFadeGroup == null)
        {
            Debug.LogWarning("IntroduccionController: asigna Canvas, Content Group y Black Fade Group en el inspector.", this);
            enabled = false;
            return;
        }

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(true);
        }

        introCanvas.gameObject.SetActive(true);
        SetAlpha(contentGroup, 1f);
        SetAlpha(blackFadeGroup, 1f);

        spaceAction = new InputAction("IntroAdvance", InputActionType.Button);
        spaceAction.AddBinding("<Keyboard>/space");
        spaceAction.AddBinding("<Gamepad>/buttonSouth");
        spaceAction.performed += OnAdvancePerformed;
    }

    private void OnEnable()
    {
        spaceAction?.Enable();
    }

    private void Start()
    {
        ApplyStep(0);
        introRoutine = StartCoroutine(RunIntroSequence());
    }

    private void OnDisable()
    {
        spaceAction?.Disable();
    }

    private void OnDestroy()
    {
        if (spaceAction != null)
        {
            spaceAction.performed -= OnAdvancePerformed;
            spaceAction.Dispose();
        }

        if (JuegoController.Instance != null && !sequenceFinished)
        {
            JuegoController.Instance.SetGameplayLocked(false);
        }
    }

    private void OnAdvancePerformed(InputAction.CallbackContext context)
    {
        if (!esperandoEspacio)
        {
            return;
        }

        esperandoEspacio = false;
    }

    private IEnumerator RunIntroSequence()
    {
        yield return FadeBlackToTransparent();
        yield return WaitForAdvance();

        for (int index = 1; index < pasos.Length; index++)
        {
            yield return FadeTransparentToBlack();
            ApplyStep(index);

            if (index < pasos.Length - 1)
            {
                yield return new WaitForSecondsRealtime(blackHoldDuration);
                yield return FadeBlackToTransparent();
                yield return WaitForAdvance();
            }
        }

        yield return FadeTransparentToBlack();

        // Si se especificó una escena siguiente, la cargamos (manteniendo la pantalla en negro).
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            yield return LoadNextSceneAsync(nextSceneName);
            // No intentamos desbloquear el gameplay aquí: la nueva escena debe encargarse.
            yield break;
        }

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(false);
        }

        yield return FadeBlackToTransparent();

        sequenceFinished = true;
        if (introCanvas != null)
        {
            introCanvas.gameObject.SetActive(false);
        }
    }

    private IEnumerator LoadNextSceneAsync(string sceneName)
    {
        // Preservamos el canvas y este controlador durante la carga para poder
        // mostrar y animar el fade-in una vez la nueva escena esté lista.
        if (introCanvas != null)
        {
            DontDestroyOnLoad(introCanvas.gameObject);
        }

        DontDestroyOnLoad(this.gameObject);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"IntroduccionController: no se pudo cargar la escena '{sceneName}'.", this);
            yield break;
        }

        // Esperamos a que la carga termine. La pantalla ya está a negro.
        while (!op.isDone)
        {
            yield return null;
        }

        // Al terminar la carga, hacemos fade-in (negro -> transparente) sobre la nueva escena.
        yield return FadeBlackToTransparent();

        sequenceFinished = true;

        // Limpiamos el canvas de introducción y este objeto persistente.
        if (introCanvas != null)
        {
            Destroy(introCanvas.gameObject);
        }

        Destroy(this.gameObject);
    }

    private IEnumerator WaitForAdvance()
    {
        esperandoEspacio = true;
        while (esperandoEspacio)
        {
            yield return null;
        }
    }

    private IEnumerator FadeTransparentToBlack()
    {
        yield return FadeGroup(blackFadeGroup, 1f, fadeDuration);
    }

    private IEnumerator FadeBlackToTransparent()
    {
        yield return FadeGroup(blackFadeGroup, 0f, fadeDuration);
    }

    private IEnumerator FadeGroup(CanvasGroup group, float targetAlpha, float duration)
    {
        float initialAlpha = group.alpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            SetAlpha(group, targetAlpha);
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetAlpha(group, Mathf.Lerp(initialAlpha, targetAlpha, t));
            yield return null;
        }

        SetAlpha(group, targetAlpha);
    }

    private void ApplyStep(int stepIndex)
    {
        if (pasos == null || pasos.Length == 0)
        {
            return;
        }

        stepIndex = Mathf.Clamp(stepIndex, 0, pasos.Length - 1);

        for (int index = 0; index < pasos.Length; index++)
        {
            if (pasos[index] == null)
            {
                continue;
            }

            bool active = index == stepIndex;
            SetStepActive(pasos[index], active);
        }

        pasoActual = stepIndex;
    }

    private static void SetStepActive(PasoIntroduccion paso, bool active)
    {
        if (paso == null)
        {
            return;
        }

        if (active)
        {
            paso.Activar();
            return;
        }

        paso.Desactivar();
    }

    private static void SetAlpha(CanvasGroup group, float alpha)
    {
        group.alpha = alpha;
        group.blocksRaycasts = alpha > 0f;
        group.interactable = alpha > 0f;
    }
}