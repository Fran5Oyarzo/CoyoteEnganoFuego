using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class NPCDialogoController : MonoBehaviour, IInteractuable
{
    [Header("Diálogo")]
    [SerializeField] private DialogoAsset dialogo;
    [SerializeField] private DialogoParticipanteInfo participanteNpc;

    [Header("Interacción")]
    [SerializeField] private string textoInteraccion = "Hablar";
    [SerializeField] private string playerTag = "Player";

    [Header("Indicador")]
    [SerializeField] private GameObject indicadorDialogo;
    [SerializeField] private bool ocultarIndicadorAlInteractuar = true;

    private bool jugadorEnRango;
    private bool dialogoAbiertoAnterior;

    public string TextoInteraccion => textoInteraccion;

    public bool PuedeInteractuar => dialogo != null;

    private void Awake()
    {
        SetIndicadorVisible(false);
        dialogoAbiertoAnterior = DialogoController.Instance != null && DialogoController.Instance.IsOpen;
    }

    private void Update()
    {
        bool dialogoAbierto = DialogoController.Instance != null && DialogoController.Instance.IsOpen;

        if (dialogoAbierto)
        {
            SetIndicadorVisible(false);
        }
        else if (dialogoAbiertoAnterior && jugadorEnRango && PuedeInteractuar)
        {
            // Si el diálogo acaba de cerrarse y el jugador sigue en rango, restauramos el icono.
            SetIndicadorVisible(true);
        }

        dialogoAbiertoAnterior = dialogoAbierto;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag) || !PuedeInteractuar)
        {
            return;
        }

        jugadorEnRango = true;

        bool dialogoAbierto = DialogoController.Instance != null && DialogoController.Instance.IsOpen;
        SetIndicadorVisible(!dialogoAbierto);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag))
        {
            return;
        }

        jugadorEnRango = false;
        SetIndicadorVisible(false);
    }

    public void Interactuar()
    {
        if (!PuedeInteractuar)
        {
            return;
        }

        if (ocultarIndicadorAlInteractuar)
        {
            SetIndicadorVisible(false);
        }

        if (DialogoController.Instance != null)
        {
            DialogoController.Instance.IniciarDialogoSiJugadorPuede(dialogo, participanteNpc);
        }
    }

    private void SetIndicadorVisible(bool visible)
    {
        if (indicadorDialogo != null)
        {
            indicadorDialogo.SetActive(visible);
        }
    }
}