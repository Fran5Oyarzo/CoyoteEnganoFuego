using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ObjetoInteractuableController : MonoBehaviour, IInteractuable
{
    [Header("Diálogo")]
    [SerializeField] private DialogoAsset dialogo;

    [TextArea(2, 4)]
    [SerializeField] private string mensajePopup;

    [SerializeField] private DialogoParticipanteInfo participantePopup;

    [Header("Interacción")]
    [SerializeField] private string textoInteraccion = "Interactuar";

    [SerializeField] private bool activarAlEntrar;

    [Header("Audio")]
    [SerializeField] private AudioClip sfxInteraccion;

    public string TextoInteraccion => textoInteraccion;

    public bool PuedeInteractuar => dialogo != null || !string.IsNullOrWhiteSpace(mensajePopup);

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!activarAlEntrar || !collision.CompareTag("Player"))
        {
            return;
        }

        Interactuar();
    }

    public void Interactuar()
    {
        if (DialogoController.Instance == null || !PuedeInteractuar)
        {
            return;
        }

        if (MusicaController.Instance != null && sfxInteraccion != null)
        {
            MusicaController.Instance.ReproducirEfecto(sfxInteraccion);
        }

        if (dialogo != null)
        {
            DialogoController.Instance.IniciarDialogoSiJugadorPuede(dialogo, participantePopup);
            return;
        }

        DialogoController.Instance.IniciarPopup(mensajePopup, participantePopup);
    }
}