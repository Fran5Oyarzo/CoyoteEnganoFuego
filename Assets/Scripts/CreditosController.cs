using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CreditosController : MonoBehaviour
{
    [Serializable]
    public class PasoCredito
    {
        [Tooltip("Objetos que se activan cuando este paso queda visible.")]
        [SerializeField] private GameObject[] activar;

        [Tooltip("Objetos que se desactivan cuando este paso queda visible.")]
        [SerializeField] private GameObject[] desactivar;

        [Tooltip("Flag requerida para que este paso se muestre.")]
        public string requiereFlag;

        [Tooltip("Si existen todas estas flags, este paso podrá mostrarse (requisito conjunto).")]
        public string[] requiereFlags;

        [Tooltip("Si existe esta flag, este paso quedará bloqueado y no se mostrará.")]
        public string bloqueaSiFlag;

        [Tooltip("Si existe cualquiera de estas flags, este paso quedará bloqueado y no se mostrará.")]
        public string[] bloqueaSiFlags;

        [Header("Musica")]
        [Tooltip("Acciones sobre capas de música que se aplicarán al entrar en este paso (clip, volumen, índice).")]
        public AccionCapaMusica[] capasActivar;

        [Tooltip("Índices de capas que se desactivarán al entrar en este paso.")]
        public int[] capasDesactivar;

        [Tooltip("SFX opcional que se reproducirá al entrar en este paso.")]
        public AudioClip sfxAlEntrar;

        public void Activar()
        {
            SetActiveRange(activar, true);
            SetActiveRange(desactivar, false);
        }

        public void Desactivar()
        {
            SetActiveRange(activar, false);
        }

        // Restaura el estado por defecto: desactiva `activar` y reactiva `desactivar`.
        public void ResetToDefault()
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

        public bool PuedeMostrarse()
        {
            if (!string.IsNullOrWhiteSpace(requiereFlag) && !VariablesGlobalesController.TieneFlag(requiereFlag))
            {
                return false;
            }

            if (requiereFlags != null)
            {
                for (int i = 0; i < requiereFlags.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(requiereFlags[i]) && !VariablesGlobalesController.TieneFlag(requiereFlags[i]))
                    {
                        return false;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(bloqueaSiFlag) && VariablesGlobalesController.TieneFlag(bloqueaSiFlag))
            {
                return false;
            }

            if (bloqueaSiFlags != null)
            {
                for (int i = 0; i < bloqueaSiFlags.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(bloqueaSiFlags[i]) && VariablesGlobalesController.TieneFlag(bloqueaSiFlags[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }

    [Header("Canvas")]
    [SerializeField] private Canvas creditosCanvas;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private CanvasGroup blackFadeGroup;

    [Header("Secuencia")]
    [SerializeField] private PasoCredito[] pasos;

    [Header("Tiempo")]
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float blackHoldDuration = 0.15f;

    [Header("Transición")]
    [Tooltip("Nombre de la escena que se cargará cuando terminen los créditos. Dejar vacío para no cargar ninguna escena.")]
    [SerializeField] private string nextSceneName = "";

    private InputAction spaceAction;
    private Coroutine creditosRoutine;
    private int pasoActual;
    private bool esperandoEspacio;
    private bool sequenceFinished;

    private void Awake()
    {
        if (creditosCanvas == null || contentGroup == null || blackFadeGroup == null)
        {
            Debug.LogWarning("CreditosController: asigna Canvas, Content Group y Black Fade Group en el inspector.", this);
            enabled = false;
            return;
        }

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(true);
        }

        creditosCanvas.gameObject.SetActive(true);
        SetAlpha(contentGroup, 1f);
        SetAlpha(blackFadeGroup, 1f);

        spaceAction = new InputAction("CreditosAdvance", InputActionType.Button);
        spaceAction.AddBinding("<Keyboard>/space");
        spaceAction.AddBinding("<Gamepad>/buttonSouth");
        spaceAction.performed += OnAdvancePerformed;
    }

    private void OnEnable()
    {
        spaceAction?.Enable();
    }

    // Pasos filtrados según flags presentes en VariablesGlobalesController
    private PasoCredito[] pasosVisibles;

    private void Start()
    {
        // Filtrar los pasos según flags
        if (pasos != null && pasos.Length > 0)
        {
            var list = new System.Collections.Generic.List<PasoCredito>();
            for (int i = 0; i < pasos.Length; i++)
            {
                PasoCredito p = pasos[i];
                if (p == null) continue;
                if (p.PuedeMostrarse()) list.Add(p);
            }

            pasosVisibles = list.ToArray();
        }

            // Asegurarnos de que la escena comience en un estado consistente:
            // todos los `activar` desactivados y todos los `desactivar` re-habilitados.
            if (pasos != null)
            {
                for (int i = 0; i < pasos.Length; i++)
                {
                    if (pasos[i] == null) continue;
                    pasos[i].ResetToDefault();
                }
            }

        ApplyStep(0);
        creditosRoutine = StartCoroutine(RunCreditosSequence());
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

    private IEnumerator RunCreditosSequence()
    {
        yield return FadeBlackToTransparent();
        yield return WaitForAdvance();

        PasoCredito[] seq = pasosVisibles != null && pasosVisibles.Length > 0 ? pasosVisibles : pasos;
        int len = seq != null ? seq.Length : 0;

        for (int index = 1; index < len; index++)
        {
            yield return FadeTransparentToBlack();
            ApplyStep(index);

            if (index < len - 1)
            {
                yield return new WaitForSecondsRealtime(blackHoldDuration);
                yield return FadeBlackToTransparent();
                yield return WaitForAdvance();
            }
        }

        yield return FadeTransparentToBlack();

        // Antes de cargar la escena siguiente (si la hay) o de terminar, limpiamos las flags de gameplay.
        ClearGameplayFlags();

        // Si se especificó una escena siguiente, la cargamos (manteniendo la pantalla en negro).
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            yield return LoadNextSceneAsync(nextSceneName);
            // No desbloqueamos el gameplay aquí: la nueva escena debe encargarse.
            yield break;
        }

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(false);
        }

        yield return FadeBlackToTransparent();

        sequenceFinished = true;
        if (creditosCanvas != null)
        {
            creditosCanvas.gameObject.SetActive(false);
        }
    }

    private IEnumerator LoadNextSceneAsync(string sceneName)
    {
        // Preservamos el canvas y este controlador durante la carga para poder
        // mostrar y animar el fade-in una vez la nueva escena esté lista.
        if (creditosCanvas != null)
        {
            DontDestroyOnLoad(creditosCanvas.gameObject);
        }

        DontDestroyOnLoad(this.gameObject);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"CreditosController: no se pudo cargar la escena '{sceneName}'.", this);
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

        // Limpiamos el canvas de créditos y este objeto persistente.
        if (creditosCanvas != null)
        {
            Destroy(creditosCanvas.gameObject);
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
        PasoCredito[] seq = pasosVisibles != null && pasosVisibles.Length > 0 ? pasosVisibles : pasos;
        if (seq == null || seq.Length == 0)
        {
            return;
        }

        stepIndex = Mathf.Clamp(stepIndex, 0, seq.Length - 1);

        for (int index = 0; index < seq.Length; index++)
        {
            if (seq[index] == null)
            {
                continue;
            }

            bool active = index == stepIndex;
            SetStepActive(seq[index], active);

            if (active)
            {
                ApplyMusicForPaso(seq[index]);
            }
        }

        pasoActual = stepIndex;
    }

    private void ApplyMusicForPaso(PasoCredito paso)
    {
        if (paso == null || MusicaController.Instance == null)
        {
            // Still allow SFX even if no MusicaController
            if (paso != null && paso.sfxAlEntrar != null && MusicaController.Instance != null)
            {
                MusicaController.Instance.ReproducirEfecto(paso.sfxAlEntrar);
            }
            return;
        }

        if (paso.sfxAlEntrar != null)
        {
            MusicaController.Instance.ReproducirEfecto(paso.sfxAlEntrar);
        }

        if (paso.capasDesactivar != null)
        {
            for (int i = 0; i < paso.capasDesactivar.Length; i++)
            {
                MusicaController.Instance.DesactivarCapa(paso.capasDesactivar[i]);
            }
        }

        if (paso.capasActivar != null)
        {
            for (int i = 0; i < paso.capasActivar.Length; i++)
            {
                AccionCapaMusica accion = paso.capasActivar[i];
                if (accion == null) continue;
                MusicaController.Instance.ActivarCapa(accion.indiceCapa, accion.clip, accion.volumen, accion.reiniciarAlActivar);
            }
        }
    }

    private static void SetStepActive(PasoCredito paso, bool active)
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

    private void ClearGameplayFlags()
    {
        // Limpiar flags globales
        VariablesGlobalesController.ClearAllFlags();

        // Limpiar flags temporales de música
        if (MusicaController.Instance != null)
        {
            int capas = MusicaController.Instance.CapasCount;
            for (int i = 0; i < capas; i++)
            {
                MusicaController.Instance.SetLayerTemporaryFlag(i, false);
            }

            MusicaController.Instance.CaptureAndClearTempFlags();
        }
    }
}
