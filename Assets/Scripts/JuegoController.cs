using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class JuegoController : MonoBehaviour
{
    public static JuegoController Instance { get; private set; }

    [Header("Estado")]
    [SerializeField] private bool startPaused;

    [Header("Muerte")]
    [SerializeField] private float muerteFadeDuracion = 0.35f;
    [SerializeField] private float muerteNegroDuracion = 0.08f;
    [SerializeField] private Canvas muerteCanvas;
    [SerializeField] private CanvasGroup muerteCanvasGroup;
    [SerializeField] private RawImage muerteOverlay;

    [Header("Dialogos por tipo de muerte")]
    [SerializeField] private DialogoAsset dialogoMuerteTrampa;
    [SerializeField] private DialogoAsset dialogoMuerteBuho;
    [SerializeField] private DialogoAsset dialogoMuerteCaida;
    [SerializeField] private DialogoAsset dialogoMuerteDesconocida;
    [Header("Audio")]
    [SerializeField] private AudioClip sfxMuerte;
    [SerializeField] private float sfxMuerteVolume = 1f;
    [SerializeField] private float musicaRestoreDelay = 0.5f;
    [SerializeField] private float musicaRestoreFadeDuration = 0.35f;

    private CoyoteController jugador;
    private PausaUIController pausaUI;
    private InputAction pauseAction;
    private float previousTimeScale = 1f;
    private float gameplayLockTimeScale = 1f;
    private bool gameplayLocked;
    private bool muerteEnCurso;
    private Coroutine muerteRoutine;

    public bool IsPaused { get; private set; }

    public bool IsGameplayLocked => gameplayLocked;

    public bool IsGameplayBlocked => IsPaused || gameplayLocked;

    public CoyoteController Player => jugador;

    public Transform PlayerTransform => jugador != null ? jugador.transform : null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(Instance.gameObject);
        }

        Instance = this;

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/p");
        pauseAction.performed += OnPausePerformed;

        IsPaused = startPaused;
        ValidarFadeMuerte();
        ApplyPauseState(IsPaused);
    }

    private void OnEnable()
    {
        pauseAction?.Enable();
        SceneManager.sceneLoaded += OnSceneLoaded;
        AutoRegisterSceneObjects();
    }

    private void Start()
    {
        AutoRegisterSceneObjects();
    }

    private void OnDisable()
    {
        pauseAction?.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoRegisterSceneObjects();
    }

    private void OnDestroy()
    {
        if (pauseAction != null)
        {
            pauseAction.performed -= OnPausePerformed;
            pauseAction.Dispose();
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void RegisterPlayer(CoyoteController newPlayer)
    {
        if (newPlayer == null)
        {
            return;
        }

        jugador = newPlayer;
    }

    public void RegisterPausaUI(PausaUIController newOverlay)
    {
        pausaUI = newOverlay;
        SyncPauseOverlay();
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        if (gameplayLocked && !paused)
        {
            return;
        }

        if (IsPaused == paused)
        {
            SyncPauseOverlay();
            return;
        }

        IsPaused = paused;
        ApplyPauseState(paused);
    }

    public void NotifyDeath(CausaMuerte cause, CoyoteController overridePlayer = null)
    {
        CoyoteController target = overridePlayer != null ? overridePlayer : jugador;
        if (target == null)
        {
            return;
        }

        if (muerteEnCurso)
        {
            return;
        }

        if (muerteRoutine != null)
        {
            StopCoroutine(muerteRoutine);
        }

        muerteRoutine = StartCoroutine(RunDeathSequence(target, cause));
    }

    private DialogoAsset ObtenerDialogoMuerte(CausaMuerte causa)
    {
        switch (causa)
        {
            case CausaMuerte.Trampa:
                return dialogoMuerteTrampa;
            case CausaMuerte.Buho:
                return dialogoMuerteBuho;
            case CausaMuerte.Caida:
                return dialogoMuerteCaida;
            case CausaMuerte.Desconocida:
            default:
                return dialogoMuerteDesconocida;
        }
    }


    public bool TryGetPlayerFacingRight(out bool facingRight)
    {
        if (jugador == null)
        {
            facingRight = true;
            return false;
        }

        facingRight = jugador.FacingRight;
        return true;
    }

    public void SetGameplayLocked(bool locked)
    {
        if (gameplayLocked == locked)
        {
            return;
        }

        gameplayLocked = locked;

        if (locked)
        {
            gameplayLockTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            return;
        }

        Time.timeScale = IsPaused ? 0f : gameplayLockTimeScale;
    }

    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        if (gameplayLocked)
        {
            return;
        }

        TogglePause();
    }

    private void ApplyPauseState(bool paused)
    {
        if (paused)
        {
            // Guardamos el timeScale actual para restaurarlo aunque otra escena lo cambie.
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        else
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = false;
        }

        SyncPauseOverlay();
    }

    private IEnumerator RunDeathSequence(CoyoteController target, CausaMuerte cause)
    {
        DialogoAsset dialogoMuerte = ObtenerDialogoMuerte(cause);

        muerteEnCurso = true;
        SetGameplayLocked(true);

        // Guardar snapshot de volúmenes previos para restaurarlos al respawnear.
        float[] volumesPrevios = null;
        if (MusicaController.Instance != null)
        {
            volumesPrevios = MusicaController.Instance.ObtenerVolumenesCapas();

            // Capturar y limpiar flags temporales al morir para que la restauración
            // posterior pueda comparar y decidir qué capas restaurar.
            MusicaController.Instance.SnapshotAndClearTemporaryFlagsOnDeath();

            // Silenciar todas las capas de música inmediatamente y reproducir SFX de muerte.
            MusicaController.Instance.SilenciarTodasLasCapas();
            if (sfxMuerte != null)
            {
                MusicaController.Instance.ReproducirEfecto(sfxMuerte, Mathf.Clamp01(sfxMuerteVolume));
            }
        }

        if (target != null)
        {
            target.AplicarSpriteHerido();
        }

        if (!TieneFadeMuerteConfigurado())
        {
            if (target != null)
            {
                target.Respawn();
                target.RestaurarSpriteEstandar();
            }
            // Asegurar que las capas de música reflejen la nueva posición del jugador tras reaparecer.
            if (target != null)
            {
                CapaMusicaTrigger.RecalculateForPosition(target.transform.position);
            }
            // Restaurar volúmenes previos al respawn
            if (MusicaController.Instance != null && volumesPrevios != null)
            {
                StartCoroutine(RestoreMusicAsync(volumesPrevios));
            }

            SetGameplayLocked(false);
            LanzarDialogoMuerte(dialogoMuerte);
            muerteEnCurso = false;
            muerteRoutine = null;
            yield break;
        }

        muerteCanvas.gameObject.SetActive(true);

        yield return FadeDeathOverlay(1f, muerteFadeDuracion);
        yield return new WaitForSecondsRealtime(muerteNegroDuracion);

        if (target != null)
        {
            target.Respawn();
            target.RestaurarSpriteEstandar();
        }
        SetGameplayLocked(false);

        while (IsGameplayBlocked)
        {
            yield return null;
        }

        yield return FadeDeathOverlay(0f, muerteFadeDuracion);

        // Tras finalizar el fade, recalculamos contribuciones en base a la posición actual del jugador
        if (target != null)
        {
            CapaMusicaTrigger.RecalculateForPosition(target.transform.position);
        }

        muerteCanvas.gameObject.SetActive(false);

        // Restaurar volúmenes previos tras el fade de muerte
        if (MusicaController.Instance != null && volumesPrevios != null)
        {
            StartCoroutine(RestoreMusicAsync(volumesPrevios));
        }

        LanzarDialogoMuerte(dialogoMuerte);

        muerteEnCurso = false;
        muerteRoutine = null;
    }

    private void LanzarDialogoMuerte(DialogoAsset dialogoMuerte)
    {
        if (dialogoMuerte == null || DialogoController.Instance == null)
        {
            return;
        }

        DialogoController.Instance.IniciarDialogo(dialogoMuerte);
    }

    private IEnumerator FadeDeathOverlay(float targetAlpha, float duration)
    {
        if (muerteCanvasGroup == null)
        {
            yield break;
        }

        float initialAlpha = muerteCanvasGroup.alpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            SetDeathOverlayAlpha(targetAlpha);
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetDeathOverlayAlpha(Mathf.Lerp(initialAlpha, targetAlpha, t));
            yield return null;
        }

        SetDeathOverlayAlpha(targetAlpha);
    }

    private IEnumerator RestoreMusicAsync(float[] volumesPrevios)
    {
        if (musicaRestoreDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(musicaRestoreDelay);
        }

        if (MusicaController.Instance != null && volumesPrevios != null)
        {
            MusicaController.Instance.RestaurarVolumenesCapas(volumesPrevios, musicaRestoreFadeDuration);
        }
    }

    private void PrepararFadeMuerte()
    {
        ValidarFadeMuerte();
    }

    private void ValidarFadeMuerte()
    {
        if (muerteCanvas == null || muerteCanvasGroup == null || muerteOverlay == null)
        {
            Debug.LogWarning("JuegoController: asigna Canvas, CanvasGroup y RawImage para el fade de muerte en el inspector.", this);
            return;
        }

        muerteCanvas.gameObject.SetActive(false);
        SetDeathOverlayAlpha(0f);
    }

    private bool TieneFadeMuerteConfigurado()
    {
        return muerteCanvas != null && muerteCanvasGroup != null && muerteOverlay != null;
    }

    private void SetDeathOverlayAlpha(float alpha)
    {
        if (muerteCanvasGroup == null)
        {
            return;
        }

        muerteCanvasGroup.alpha = alpha;
        muerteCanvasGroup.blocksRaycasts = alpha > 0f;
        muerteCanvasGroup.interactable = alpha > 0f;

        if (muerteOverlay != null)
        {
            Color color = muerteOverlay.color;
            color.a = alpha;
            muerteOverlay.color = color;
        }
    }

    private void SyncPauseOverlay()
    {
        if (pausaUI != null)
        {
            pausaUI.SetVisible(IsPaused);
        }
    }

    private void AutoRegisterSceneObjects()
    {
        if (jugador == null)
        {
            jugador = FindFirstObjectByType<CoyoteController>();
        }
        if (pausaUI == null)
        {
            pausaUI = FindFirstObjectByType<PausaUIController>();
        }

        SyncPauseOverlay();
    }
}