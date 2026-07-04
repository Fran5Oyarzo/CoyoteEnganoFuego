using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogoController : MonoBehaviour
{
    private enum EstadoPanel
    {
        Oculto,
        Activo,
        Atenuado
    }

    public static DialogoController Instance { get; private set; }

    [Header("Canvas")]
    [SerializeField] private Canvas dialogoCanvas;
    [SerializeField] private CanvasGroup dialogoGroup;

    [Header("Coyote")]
    [SerializeField] private GameObject panelCoyote;
    [SerializeField] private RawImage retratoCoyoteImage;
    [SerializeField] private TMP_Text nombreCoyoteText;
    [SerializeField] private string nombreCoyoteDefecto = "Coyote";
    [SerializeField] private Sprite retratoCoyoteDefecto;

    [Header("NPC")]
    [SerializeField] private GameObject panelNpc;
    [SerializeField] private RawImage retratoNpcImage;
    [SerializeField] private TMP_Text nombreNpcText;

    [Header("Mensaje")]
    [SerializeField] private TMP_Text mensajeText;
    [SerializeField] private GameObject cajaOpcionesSecundaria;
    [SerializeField] private TMP_Text opcionCiclicaText;
    [SerializeField] private TMP_Text opcionCiclicaIndiceText;
    [SerializeField] private TMP_Text tooltipInputText;
    [SerializeField] private string tooltipContinuar = "E para continuar";
    [SerializeField] private string tooltipElegir = "← → Cambiar opción\n\nE Confirmar";

    [Header("Input")]
    [SerializeField] private string opcionIzquierdaBinding = "<Keyboard>/a";
    [SerializeField] private string opcionDerechaBinding = "<Keyboard>/d";
    [SerializeField] private string confirmarBinding = "<Keyboard>/e";

    [Header("Audio")]
    [SerializeField] private AudioClip sfxConfirm;
    [SerializeField] private float sfxConfirmVolume = 1f;
    [SerializeField] private AudioClip sfxNavigate;
    [SerializeField] private float sfxNavigateVolume = 1f;

    [Header("Texto")]
    [SerializeField] private float velocidadCaracter = 0.025f;
    [SerializeField] private int tamanoMaximoFuente = 32;
    [SerializeField] private int tamanoMinimoFuente = 14;

    [Header("Visual")]
    [SerializeField] private float alphaPanelActivo = 1f;
    [SerializeField] private float alphaPanelAtenuado = 0.35f;
    [Header("Opciones Animación")]
    [SerializeField] private float opcionesZoomDuration = 0.18f;
    [SerializeField] private float opcionesZoomStartScale = 0.75f;

    private DialogoAsset dialogoActual;
    private DialogoNodo nodoActual;
    private string lineaActual;
    private Coroutine typewriterRoutine;
    private bool escribiendo;
    private bool esperandoEleccion;
    private DialogoParticipanteInfo participanteNpcActual;
    private DialogoParticipanteInfo participantePopupActual;
    private LadoDialogo? ladoHablanteActivo;
    private Sprite spriteCoyoteActual;
    private Sprite spriteNpcActual;
    private DialogoOpcion[] opcionesVisiblesActuales = new DialogoOpcion[0];
    private int indiceOpcionActual;
    private bool usandoOpcionesCiclicas;
    private bool opcionesInteractables;
    private Coroutine opcionesAnimacionRoutine;
    private InputAction opcionIzquierdaAction;
    private InputAction opcionDerechaAction;
    private InputAction confirmarAction;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dialogoCanvas == null || dialogoGroup == null || mensajeText == null)
        {
            Debug.LogWarning("DialogoController: asigna Canvas, CanvasGroup y TMP_Text principal en el inspector.", this);
            enabled = false;
            return;
        }

        PrepararInput();
        PrepararTextos();
        OcultarTodo();
    }

    private void OnEnable()
    {
        opcionIzquierdaAction?.Enable();
        opcionDerechaAction?.Enable();
        confirmarAction?.Enable();
    }

    private void OnDisable()
    {
        opcionIzquierdaAction?.Disable();
        opcionDerechaAction?.Disable();
        confirmarAction?.Disable();
    }

    private void OnDestroy()
    {
        if (opcionIzquierdaAction != null)
        {
            opcionIzquierdaAction.performed -= OnOpcionIzquierdaPerformed;
            opcionIzquierdaAction.Dispose();
        }

        if (opcionDerechaAction != null)
        {
            opcionDerechaAction.performed -= OnOpcionDerechaPerformed;
            opcionDerechaAction.Dispose();
        }

        if (confirmarAction != null)
        {
            confirmarAction.performed -= OnConfirmarPerformed;
            confirmarAction.Dispose();
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool IsOpen => dialogoCanvas != null && dialogoCanvas.gameObject.activeSelf;

    public void IniciarDialogo(DialogoAsset dialogo, DialogoParticipanteInfo participanteNpc = null)
    {
        if (dialogo == null)
        {
            return;
        }

        dialogoActual = dialogo;
        participanteNpcActual = participanteNpc;
        participantePopupActual = null;

        AbrirUI();
        AplicarMusicaDialogo(dialogo.SfxAlIniciar, dialogo.CapasActivarAlIniciar, dialogo.CapasDesactivarAlIniciar);

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(true);
        }

        string nodoInicialId = string.IsNullOrWhiteSpace(dialogo.NodoInicialId) ? ObtenerPrimerNodoValido(dialogo) : dialogo.NodoInicialId;
        MostrarNodo(nodoInicialId);
    }

    public bool IniciarDialogoSiJugadorPuede(DialogoAsset dialogo, DialogoParticipanteInfo participanteNpc = null)
    {
        if (JuegoController.Instance != null && JuegoController.Instance.Player != null)
        {
            CoyoteController player = JuegoController.Instance.Player;
            if (!player.IsOnGround)
            {
                return false;
            }
        }

        IniciarDialogo(dialogo, participanteNpc);
        return true;
    }

    public void IniciarPopup(string mensaje, DialogoParticipanteInfo participante = null)
    {
        dialogoActual = null;
        nodoActual = null;
        participanteNpcActual = null;
        participantePopupActual = participante;

        AbrirUI();

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(true);
        }

        AplicarParticipantePopup(participantePopupActual);
        MostrarLinea(mensaje ?? string.Empty, false);
    }

    public void Avanzar()
    {
        if (!dialogoCanvas.gameObject.activeSelf)
        {
            return;
        }

        if (escribiendo)
        {
            MostrarLineaCompleta();
            return;
        }

        if (esperandoEleccion)
        {
            if (usandoOpcionesCiclicas)
            {
                // Reproducir SFX solo si la opción seleccionada no define su propio sfxAlElegir.
                if (opcionesInteractables)
                {
                    DialogoOpcion opcionActual = null;
                    if (opcionesVisiblesActuales != null && opcionesVisiblesActuales.Length > 0 && indiceOpcionActual >= 0 && indiceOpcionActual < opcionesVisiblesActuales.Length)
                    {
                        opcionActual = opcionesVisiblesActuales[indiceOpcionActual];
                    }

                    if (opcionActual != null && opcionActual.sfxAlElegir != null)
                    {
                        // No reproducir sfxConfirm; `ElegirOpcion` reproducirá `sfxAlElegir`.
                    }
                    else
                    {
                        if (MusicaController.Instance != null && sfxConfirm != null)
                        {
                            MusicaController.Instance.ReproducirEfecto(sfxConfirm, sfxConfirmVolume);
                        }
                    }
                }

                ConfirmarOpcionCiclicaActual();
            }

            return;
        }

        if (nodoActual != null)
        {
            string siguienteNodoId = nodoActual.ObtenerSiguienteNodoId();
            if (!string.IsNullOrWhiteSpace(siguienteNodoId))
            {
                MostrarNodo(siguienteNodoId);

                if (MusicaController.Instance != null && sfxConfirm != null)
                {
                    MusicaController.Instance.ReproducirEfecto(sfxConfirm, sfxConfirmVolume);
                }

                return;
            }

            CerrarDialogo();
            return;
        }

        CerrarDialogo();
    }

    public void ElegirOpcion(int indice)
    {
        if (nodoActual == null || nodoActual.opciones == null)
        {
            return;
        }

        DialogoOpcion[] opcionesVisibles = ObtenerOpcionesVisibles(nodoActual);
        if (indice < 0 || indice >= opcionesVisibles.Length)
        {
            return;
        }

        DialogoOpcion opcion = opcionesVisibles[indice];
        if (opcion == null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(opcion.id))
        {
            VariablesGlobalesController.RegistrarEleccion(opcion.id);
        }

        if (!string.IsNullOrWhiteSpace(opcion.marcaFlagAlElegir))
        {
            VariablesGlobalesController.ActivarFlag(opcion.marcaFlagAlElegir);
        }

        if (!string.IsNullOrWhiteSpace(opcion.desactivaFlagAlElegir))
        {
            VariablesGlobalesController.DesactivarFlag(opcion.desactivaFlagAlElegir);
        }

        AplicarMusicaDialogo(opcion.sfxAlElegir, opcion.capasActivarAlElegir, opcion.capasDesactivarAlElegir);

        if (!string.IsNullOrWhiteSpace(opcion.rutinaAlElegir))
        {
            Debug.Log($"DialogoController: opción elegida '{opcion.texto}' solicita rutina '{opcion.rutinaAlElegir}'.", this);
            if (RutinasDialogoController.Instance != null)
            {
                RutinasDialogoController.Instance.EjecutarRutina(opcion.rutinaAlElegir);
            }
            else
            {
                Debug.LogWarning($"DialogoController: se pidió ejecutar la rutina '{opcion.rutinaAlElegir}' pero no hay RutinasDialogoController en la escena.", this);
            }
        }

        if (string.IsNullOrWhiteSpace(opcion.siguienteNodoId))
        {
            CerrarDialogo();
            return;
        }

        MostrarNodo(opcion.siguienteNodoId);
    }

    public void CerrarDialogo()
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }

        escribiendo = false;
        esperandoEleccion = false;

        // no borres esto dani que es para lo del tiempo :)
        //if (nodoActual != null && nodoActual.id == "Time")
        //{
           // TimerController.Instance?.IniciarTemporizador(120f);    ///  Esto es el con trola el tiempo 
            // 120f = 2 minutos.
            //60f = 1 minuto.
            //30f = 30 segundos.
            // 10f = 10 segundos.
            // 5f = 5 segundos.
        //}

        dialogoActual = null;
        nodoActual = null;
        lineaActual = string.Empty;
        participanteNpcActual = null;
        participantePopupActual = null;
        ladoHablanteActivo = null;

        OcultarTodo();

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.SetGameplayLocked(false);
        }
    }

    private void MostrarNodo(string nodoId)
    {
        if (dialogoActual == null)
        {
            return;
        }

        if (!TryObtenerNodoVisible(nodoId, out DialogoNodo nodo))
        {
            CerrarDialogo();
            return;
        }

        nodoActual = nodo;

        if (!string.IsNullOrWhiteSpace(nodo.marcaFlagAlEntrar))
        {
            VariablesGlobalesController.ActivarFlag(nodo.marcaFlagAlEntrar);
        }

        AplicarMusicaDialogo(nodo.sfxAlEntrar, nodo.capasActivarAlEntrar, nodo.capasDesactivarAlEntrar);

        AplicarParticipanteNodo(nodo);

        // Intentamos mostrar un popup tutorial asociado a este nodo (si existe).
        TutorialPopupManager.Instance?.TryShowPopupForNode(nodo.id);

        // Ejecutar rutina asociada al entrar en el nodo (si existe)
        if (!string.IsNullOrWhiteSpace(nodo.rutinaAlEntrar))
        {
            Debug.Log($"DialogoController: nodo '{nodo.id}' solicita rutina '{nodo.rutinaAlEntrar}' al entrar.", this);
            if (RutinasDialogoController.Instance != null)
            {
                RutinasDialogoController.Instance.EjecutarRutina(nodo.rutinaAlEntrar);
            }
            else
            {
                Debug.LogWarning($"DialogoController: se pidió ejecutar la rutina '{nodo.rutinaAlEntrar}' pero no hay RutinasDialogoController en la escena.", this);
            }
        }

        MostrarLinea(nodo.mensaje, true);
    }

    private void AplicarMusicaDialogo(AudioClip sfx, AccionCapaMusica[] capasActivar, int[] capasDesactivar)
    {
        if (MusicaController.Instance == null)
        {
            return;
        }

        if (sfx != null)
        {
            MusicaController.Instance.ReproducirEfecto(sfx);
        }

        if (capasDesactivar != null)
        {
            for (int index = 0; index < capasDesactivar.Length; index++)
            {
                MusicaController.Instance.DesactivarCapa(capasDesactivar[index]);
            }
        }

        if (capasActivar == null)
        {
            return;
        }

        for (int index = 0; index < capasActivar.Length; index++)
        {
            AccionCapaMusica accion = capasActivar[index];
            if (accion == null)
            {
                continue;
            }

            MusicaController.Instance.ActivarCapa(accion.indiceCapa, accion.clip, accion.volumen, accion.reiniciarAlActivar);
        }
    }

    private void MostrarLinea(string texto, bool cargarOpcionesAlFinal)
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
        }

        lineaActual = texto ?? string.Empty;
        if (mensajeText != null)
        {
            mensajeText.text = lineaActual;
            mensajeText.maxVisibleCharacters = 0;
        }
        escribiendo = true;
        esperandoEleccion = false;
        OcultarTooltip();
        LimpiarOpciones();

        if (velocidadCaracter <= 0f)
        {
            MostrarLineaCompleta(cargarOpcionesAlFinal);
            return;
        }

        typewriterRoutine = StartCoroutine(TypewriterCoroutine(cargarOpcionesAlFinal));
    }

    private IEnumerator TypewriterCoroutine(bool cargarOpcionesAlFinal)
    {
        if (mensajeText == null)
        {
            escribiendo = false;
            typewriterRoutine = null;
            yield break;
        }

        int total = string.IsNullOrEmpty(lineaActual) ? 0 : lineaActual.Length;

        mensajeText.ForceMeshUpdate();

        for (int i = 1; i <= total; i++)
        {
            mensajeText.maxVisibleCharacters = i;
            yield return new WaitForSecondsRealtime(velocidadCaracter);
        }

        escribiendo = false;
        typewriterRoutine = null;
        mensajeText.maxVisibleCharacters = total;
        FinalizarLinea(cargarOpcionesAlFinal);
    }

    private void MostrarLineaCompleta()
    {
        MostrarLineaCompleta(true);
    }

    private void MostrarLineaCompleta(bool cargarOpcionesAlFinal)
    {
        if (typewriterRoutine != null)
        {
            StopCoroutine(typewriterRoutine);
            typewriterRoutine = null;
        }
        if (mensajeText != null)
        {
            mensajeText.text = lineaActual;
            mensajeText.maxVisibleCharacters = string.IsNullOrEmpty(lineaActual) ? 0 : lineaActual.Length;
        }
        escribiendo = false;
        FinalizarLinea(cargarOpcionesAlFinal);
    }

    private void FinalizarLinea(bool cargarOpcionesAlFinal)
    {
        if (cargarOpcionesAlFinal && nodoActual != null)
        {
            DialogoOpcion[] opcionesVisibles = ObtenerOpcionesVisibles(nodoActual);
            if (opcionesVisibles.Length > 0)
            {
                MostrarOpciones(opcionesVisibles);
                esperandoEleccion = true;
                opcionesInteractables = false; // bloqueamos selección hasta que termine la animación
                // Mostrar un popup tutorial asociado a este nodo cuando se despliegan opciones.
                if (!string.IsNullOrWhiteSpace(nodoActual.tutorialId))
                {
                    TutorialPopupManager.Instance?.ShowPopupById(nodoActual.tutorialId);
                }
                return;
            }
        }

        esperandoEleccion = false;
        MostrarTooltip(tooltipContinuar);
    }

    private void MostrarOpciones(DialogoOpcion[] opciones)
    {
        if (UsaSelectorCiclico())
        {
            CrearSelectorCiclico(opciones);
            return;
        }

        usandoOpcionesCiclicas = false;
        Debug.LogWarning("DialogoController: faltan campos del selector cíclico (TMP).", this);
    }

    private bool UsaSelectorCiclico()
    {
        return opcionCiclicaText != null;
    }

    private void CrearSelectorCiclico(DialogoOpcion[] opciones)
    {
        LimpiarOpciones();

        opcionesVisiblesActuales = opciones ?? new DialogoOpcion[0];
        indiceOpcionActual = 0;
        usandoOpcionesCiclicas = opcionesVisiblesActuales.Length > 0;

        if (cajaOpcionesSecundaria != null)
        {
            // Activamos la caja y la preescalamos para la animación.
            cajaOpcionesSecundaria.SetActive(usandoOpcionesCiclicas);
            cajaOpcionesSecundaria.transform.localScale = Vector3.one * opcionesZoomStartScale;
        }

        ActualizarSelectorCiclicoVisual();

        // Iniciar animación de zoom-in y habilitar selección al completarse.
        if (usandoOpcionesCiclicas && cajaOpcionesSecundaria != null)
        {
            if (opcionesAnimacionRoutine != null)
            {
                StopCoroutine(opcionesAnimacionRoutine);
                opcionesAnimacionRoutine = null;
            }

            opcionesAnimacionRoutine = StartCoroutine(AnimarOpcionesIn());
        }
    }

    private void CambiarOpcionCiclica(int delta)
    {
        if (!usandoOpcionesCiclicas || opcionesVisiblesActuales.Length == 0 || !opcionesInteractables)
        {
            return;
        }

        indiceOpcionActual = (indiceOpcionActual + delta + opcionesVisiblesActuales.Length) % opcionesVisiblesActuales.Length;
        ActualizarSelectorCiclicoVisual();
    }

    private void ConfirmarOpcionCiclicaActual()
    {
        if (!usandoOpcionesCiclicas || opcionesVisiblesActuales.Length == 0 || !opcionesInteractables)
        {
            return;
        }

        ElegirOpcion(indiceOpcionActual);
    }

    private void ActualizarSelectorCiclicoVisual()
    {
        if (opcionCiclicaText != null)
        {
            if (!usandoOpcionesCiclicas || opcionesVisiblesActuales.Length == 0)
            {
                opcionCiclicaText.text = string.Empty;
            }
            else
            {
                DialogoOpcion opcion = opcionesVisiblesActuales[indiceOpcionActual];
                opcionCiclicaText.text = opcion != null ? "< " + opcion.texto + " >" : string.Empty;
            }
        }

        if (opcionCiclicaIndiceText != null)
        {
            if (!usandoOpcionesCiclicas || opcionesVisiblesActuales.Length == 0)
            {
                opcionCiclicaIndiceText.text = string.Empty;
            }
            else
            {
                opcionCiclicaIndiceText.text =
                    "Opción " +
                    (indiceOpcionActual + 1) +
                    " de " +
                    opcionesVisiblesActuales.Length;
            }
        }
    }

    private void LimpiarOpciones()
    {
        opcionesVisiblesActuales = new DialogoOpcion[0];
        indiceOpcionActual = 0;
        usandoOpcionesCiclicas = false;
        opcionesInteractables = false;

        if (opcionesAnimacionRoutine != null)
        {
            StopCoroutine(opcionesAnimacionRoutine);
            opcionesAnimacionRoutine = null;
        }

        if (opcionCiclicaText != null)
        {
            opcionCiclicaText.text = string.Empty;
        }

        if (opcionCiclicaIndiceText != null)
        {
            opcionCiclicaIndiceText.text = string.Empty;
        }

        if (cajaOpcionesSecundaria != null)
        {
            cajaOpcionesSecundaria.SetActive(false);
            cajaOpcionesSecundaria.transform.localScale = Vector3.zero;
        }
    }

    private void MostrarTooltip(string texto)
    {
        if (tooltipInputText == null)
        {
            return;
        }

        bool mostrar = !string.IsNullOrWhiteSpace(texto);
        tooltipInputText.text = mostrar ? texto : string.Empty;
        tooltipInputText.gameObject.SetActive(mostrar);
    }

    private void OcultarTooltip()
    {
        if (tooltipInputText == null)
        {
            return;
        }

        tooltipInputText.text = string.Empty;
        tooltipInputText.gameObject.SetActive(false);
    }

    private void AplicarParticipanteNodo(DialogoNodo nodo)
    {
        if (!nodo.mostrarHablante)
        {
            if (!string.IsNullOrWhiteSpace(nodo.nombreAlternativo))
            {
                if (nodo.ladoHablante == LadoDialogo.Coyote)
                {
                    AplicarHablanteCoyote(nodo.nombreAlternativo, null);
                    return;
                }

                AplicarHablanteNpc(nodo.nombreAlternativo, null);
                return;
            }

            OcultarHablantes();
            return;
        }

        if (nodo.ladoHablante == LadoDialogo.Coyote)
        {
            AplicarHablanteCoyote(ObtenerNombreCoyote(nodo), ObtenerRetratoCoyote(nodo));
            return;
        }

        string nombreNpc = ObtenerNombreNpc(nodo);
        Sprite retratoNpc = ObtenerRetratoNpc(nodo);
        if (string.IsNullOrWhiteSpace(nombreNpc) && retratoNpc == null)
        {
            OcultarHablantes();
            return;
        }

        AplicarHablanteNpc(nombreNpc, retratoNpc);
    }

    private void AplicarParticipantePopup(DialogoParticipanteInfo participante)
    {
        if (participante == null)
        {
            OcultarHablantes();
            return;
        }

        if (participante.Lado == LadoDialogo.Coyote)
        {
            string nombre = participante.TieneNombreVisible() ? participante.Nombre : nombreCoyoteDefecto;
            Sprite retrato = participante.TieneRetratoVisible() ? participante.Retrato : retratoCoyoteDefecto;
            AplicarHablanteCoyote(nombre, retrato);
            return;
        }

        string nombreNpc = participante.TieneNombreVisible() ? participante.Nombre : string.Empty;
        Sprite retratoNpc = participante.TieneRetratoVisible() ? participante.Retrato : null;
        if (string.IsNullOrWhiteSpace(nombreNpc) && retratoNpc == null)
        {
            OcultarHablantes();
            return;
        }

        AplicarHablanteNpc(nombreNpc, retratoNpc);
    }

    private void AplicarHablanteCoyote(string nombre, Sprite retrato)
    {
        if (ladoHablanteActivo.HasValue && ladoHablanteActivo.Value != LadoDialogo.Coyote)
        {
            AtenuarPanelNpc();
        }

        ladoHablanteActivo = LadoDialogo.Coyote;
        spriteCoyoteActual = retrato;
        MostrarPanelCoyote(nombre, retrato, EstadoPanel.Activo);
    }

    private void AplicarHablanteNpc(string nombre, Sprite retrato)
    {
        if (ladoHablanteActivo.HasValue && ladoHablanteActivo.Value != LadoDialogo.Npc)
        {
            AtenuarPanelCoyote();
        }

        ladoHablanteActivo = LadoDialogo.Npc;
        spriteNpcActual = retrato;
        MostrarPanelNpc(nombre, retrato, EstadoPanel.Activo);
    }

    private void MostrarPanelCoyote(string nombre, Sprite retrato, EstadoPanel estado)
    {
        if (panelCoyote != null)
        {
            panelCoyote.SetActive(true);
        }

        if (nombreCoyoteText != null)
        {
            bool mostrarNombre = estado == EstadoPanel.Activo && !string.IsNullOrWhiteSpace(nombre);
            nombreCoyoteText.gameObject.SetActive(mostrarNombre);
            nombreCoyoteText.text = mostrarNombre ? nombre : string.Empty;
        }

        AplicarRawImage(retratoCoyoteImage, retrato, estado);
    }

    private void MostrarPanelNpc(string nombre, Sprite retrato, EstadoPanel estado)
    {
        if (panelNpc != null)
        {
            panelNpc.SetActive(true);
        }

        if (nombreNpcText != null)
        {
            bool mostrarNombre = estado == EstadoPanel.Activo && !string.IsNullOrWhiteSpace(nombre);
            nombreNpcText.gameObject.SetActive(mostrarNombre);
            nombreNpcText.text = mostrarNombre ? nombre : string.Empty;
        }

        AplicarRawImage(retratoNpcImage, retrato, estado);
    }

    private void AtenuarPanelCoyote()
    {
        if (panelCoyote == null || !panelCoyote.activeSelf)
        {
            return;
        }

        if (nombreCoyoteText != null)
        {
            nombreCoyoteText.gameObject.SetActive(false);
            nombreCoyoteText.text = string.Empty;
        }

        AplicarRawImage(retratoCoyoteImage, spriteCoyoteActual, EstadoPanel.Atenuado);
    }

    private void AtenuarPanelNpc()
    {
        if (panelNpc == null || !panelNpc.activeSelf)
        {
            return;
        }

        if (nombreNpcText != null)
        {
            nombreNpcText.gameObject.SetActive(false);
            nombreNpcText.text = string.Empty;
        }

        AplicarRawImage(retratoNpcImage, spriteNpcActual, EstadoPanel.Atenuado);
    }

    private void OcultarHablantes()
    {
        ladoHablanteActivo = null;
        OcultarPanelCoyoteCompleto();
        OcultarPanelNpcCompleto();
    }

    private void OcultarPanelCoyoteCompleto()
    {
        if (panelCoyote != null)
        {
            panelCoyote.SetActive(false);
        }

        if (nombreCoyoteText != null)
        {
            nombreCoyoteText.text = string.Empty;
            nombreCoyoteText.gameObject.SetActive(false);
        }

        if (retratoCoyoteImage != null)
        {
            retratoCoyoteImage.texture = null;
            retratoCoyoteImage.color = Color.white;
            retratoCoyoteImage.gameObject.SetActive(false);
        }

        spriteCoyoteActual = null;
    }

    private void OcultarPanelNpcCompleto()
    {
        if (panelNpc != null)
        {
            panelNpc.SetActive(false);
        }

        if (nombreNpcText != null)
        {
            nombreNpcText.text = string.Empty;
            nombreNpcText.gameObject.SetActive(false);
        }

        if (retratoNpcImage != null)
        {
            retratoNpcImage.texture = null;
            retratoNpcImage.color = Color.white;
            retratoNpcImage.gameObject.SetActive(false);
        }

        spriteNpcActual = null;
    }

    private void AplicarRawImage(RawImage image, Sprite sprite, EstadoPanel estado)
    {
        if (image == null)
        {
            return;
        }

        bool mostrar = estado != EstadoPanel.Oculto && sprite != null;
        image.gameObject.SetActive(mostrar);
        image.texture = mostrar ? sprite.texture : null;

        if (!mostrar)
        {
            image.color = Color.white;
            return;
        }

        Color color = image.color;
        color.a = estado == EstadoPanel.Activo ? alphaPanelActivo : alphaPanelAtenuado;
        image.color = color;
    }

    private void AbrirUI()
    {
        dialogoCanvas.gameObject.SetActive(true);
        SetAlpha(dialogoGroup, 1f);
    }

    private void OcultarTodo()
    {
        LimpiarOpciones();
        OcultarHablantes();
        OcultarTooltip();

        if (mensajeText != null)
        {
            mensajeText.text = string.Empty;
            mensajeText.maxVisibleCharacters = 0;
        }

        if (cajaOpcionesSecundaria != null)
        {
            if (opcionesAnimacionRoutine != null)
            {
                StopCoroutine(opcionesAnimacionRoutine);
                opcionesAnimacionRoutine = null;
            }

            cajaOpcionesSecundaria.SetActive(false);
            cajaOpcionesSecundaria.transform.localScale = Vector3.zero;
            opcionesInteractables = false;
        }

        SetAlpha(dialogoGroup, 0f);
        dialogoCanvas.gameObject.SetActive(false);
    }

    private void PrepararTextos()
    {
        PrepararTMP(mensajeText);
        PrepararTMP(nombreCoyoteText);
        PrepararTMP(nombreNpcText);
        PrepararTMP(opcionCiclicaText);
        PrepararTMP(opcionCiclicaIndiceText);
        PrepararTMP(tooltipInputText);
        OcultarTooltip();
    }

    private void PrepararInput()
    {
        opcionIzquierdaAction = new InputAction("DialogoOpcionIzquierda", InputActionType.Button);
        opcionIzquierdaAction.AddBinding(opcionIzquierdaBinding);
        opcionIzquierdaAction.AddBinding("<Keyboard>/leftArrow");
        opcionIzquierdaAction.AddBinding("<Gamepad>/dpad/left");
        opcionIzquierdaAction.performed += OnOpcionIzquierdaPerformed;

        opcionDerechaAction = new InputAction("DialogoOpcionDerecha", InputActionType.Button);
        opcionDerechaAction.AddBinding(opcionDerechaBinding);
        opcionDerechaAction.AddBinding("<Keyboard>/rightArrow");
        opcionDerechaAction.AddBinding("<Gamepad>/dpad/right");
        opcionDerechaAction.performed += OnOpcionDerechaPerformed;

        confirmarAction = new InputAction("DialogoConfirmar", InputActionType.Button);
        confirmarAction.AddBinding(confirmarBinding);
        confirmarAction.AddBinding("<Keyboard>/enter");
        confirmarAction.AddBinding("<Gamepad>/buttonSouth");
        confirmarAction.performed += OnConfirmarPerformed;
    }

    private IEnumerator AnimarOpcionesIn()
    {
        if (cajaOpcionesSecundaria == null)
        {
            opcionesInteractables = true;
            MostrarTooltip(tooltipElegir);
            yield break;
        }

        float duracion = Mathf.Max(0.001f, opcionesZoomDuration);
        float t = 0f;
        Vector3 inicio = Vector3.one * opcionesZoomStartScale;
        Vector3 objetivo = Vector3.one;

        cajaOpcionesSecundaria.transform.localScale = inicio;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duracion);
            cajaOpcionesSecundaria.transform.localScale = Vector3.Lerp(inicio, objetivo, k);
            yield return null;
        }

        cajaOpcionesSecundaria.transform.localScale = objetivo;
        opcionesInteractables = true;
        opcionesAnimacionRoutine = null;
        MostrarTooltip(tooltipElegir);
    }

    private void OnOpcionIzquierdaPerformed(InputAction.CallbackContext context)
    {
        if (TutorialPopupManager.Instance != null && TutorialPopupManager.Instance.IsOpen)
        {
            return;
        }
        if (!IsOpen || !esperandoEleccion || !usandoOpcionesCiclicas || !opcionesInteractables)
        {
            return;
        }

        if (MusicaController.Instance != null && sfxNavigate != null)
        {
            MusicaController.Instance.ReproducirEfecto(sfxNavigate, sfxNavigateVolume);
        }

        CambiarOpcionCiclica(-1);
    }

    private void OnOpcionDerechaPerformed(InputAction.CallbackContext context)
    {
        if (TutorialPopupManager.Instance != null && TutorialPopupManager.Instance.IsOpen)
        {
            return;
        }
        if (!IsOpen || !esperandoEleccion || !usandoOpcionesCiclicas || !opcionesInteractables)
        {
            return;
        }

        if (MusicaController.Instance != null && sfxNavigate != null)
        {
            MusicaController.Instance.ReproducirEfecto(sfxNavigate, sfxNavigateVolume);
        }

        CambiarOpcionCiclica(1);
    }

    private void OnConfirmarPerformed(InputAction.CallbackContext context)
    {
        if (TutorialPopupManager.Instance != null && TutorialPopupManager.Instance.IsOpen)
        {
            return;
        }
        if (!IsOpen)
        {
            return;
        }

        Avanzar();
    }

    private void PrepararTMP(TMP_Text texto)
    {
        if (texto == null)
        {
            return;
        }

        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.overflowMode = TextOverflowModes.Truncate;
        texto.enableAutoSizing = true;
        texto.fontSizeMax = tamanoMaximoFuente;
        texto.fontSizeMin = tamanoMinimoFuente;
    }

    private string ObtenerPrimerNodoValido(DialogoAsset dialogo)
    {
        if (dialogo == null || dialogo.Nodos == null)
        {
            return string.Empty;
        }

        for (int index = 0; index < dialogo.Nodos.Length; index++)
        {
            if (dialogo.Nodos[index] != null && dialogo.Nodos[index].PuedeMostrarse())
            {
                return dialogo.Nodos[index].id;
            }
        }

        return string.Empty;
    }

    private bool TryObtenerNodoVisible(string id, out DialogoNodo nodo)
    {
        nodo = null;

        if (dialogoActual == null)
        {
            return false;
        }

        if (!dialogoActual.TryObtenerNodo(id, out nodo) || nodo == null)
        {
            nodo = null;
            return false;
        }

        if (!nodo.PuedeMostrarse())
        {
            return false;
        }

        return true;
    }

    private DialogoOpcion[] ObtenerOpcionesVisibles(DialogoNodo nodo)
    {
        if (nodo == null || nodo.opciones == null || nodo.opciones.Length == 0)
        {
            return new DialogoOpcion[0];
        }

        List<DialogoOpcion> visibles = new List<DialogoOpcion>();
        for (int index = 0; index < nodo.opciones.Length; index++)
        {
            if (nodo.opciones[index] != null && nodo.opciones[index].PuedeMostrarse())
            {
                visibles.Add(nodo.opciones[index]);
            }
        }

        return visibles.ToArray();
    }

    private string ObtenerNombreCoyote(DialogoNodo nodo)
    {
        if (!string.IsNullOrWhiteSpace(nodo.nombreAlternativo))
        {
            return nodo.nombreAlternativo;
        }

        if (!string.IsNullOrWhiteSpace(nodo.hablante))
        {
            return nodo.hablante;
        }

        return nombreCoyoteDefecto;
    }

    private Sprite ObtenerRetratoCoyote(DialogoNodo nodo)
    {
        if (nodo.retratoAlternativo != null)
        {
            return nodo.retratoAlternativo;
        }

        if (nodo.retrato != null)
        {
            return nodo.retrato;
        }

        return retratoCoyoteDefecto;
    }

    private string ObtenerNombreNpc(DialogoNodo nodo)
    {
        if (participanteNpcActual != null && participanteNpcActual.TieneNombreVisible())
        {
            return participanteNpcActual.Nombre;
        }

        if (!string.IsNullOrWhiteSpace(nodo.nombreAlternativo))
        {
            return nodo.nombreAlternativo;
        }

        if (!string.IsNullOrWhiteSpace(nodo.hablante))
        {
            return nodo.hablante;
        }

        return string.Empty;
    }

    private Sprite ObtenerRetratoNpc(DialogoNodo nodo)
    {
        if (participanteNpcActual != null && participanteNpcActual.TieneRetratoVisible())
        {
            return participanteNpcActual.Retrato;
        }

        if (nodo.retratoAlternativo != null)
        {
            return nodo.retratoAlternativo;
        }

        if (nodo.retrato != null)
        {
            return nodo.retrato;
        }

        return null;
    }

    private void SetAlpha(CanvasGroup group, float alpha)
    {
        if (group == null)
        {
            return;
        }

        group.alpha = alpha;
        group.blocksRaycasts = alpha > 0f;
        group.interactable = alpha > 0f;
    }
}