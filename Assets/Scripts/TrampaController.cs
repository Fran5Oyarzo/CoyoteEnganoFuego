using UnityEngine;

public class TrampaController : MonoBehaviour
{
    [Header("Muerte")]
    [Tooltip("Tipo de muerte que reporta esta trampa al JuegoController")]
    [SerializeField] private CausaMuerte tipoMuerte = CausaMuerte.Trampa;

    private void OnTriggerEnter2D(Collider2D other)
    {
        CoyoteController player = other.GetComponentInParent<CoyoteController>();
        if (player == null)
        {
            return;
        }

        // El JuegoController centraliza el mensaje y el respawn.
        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.NotifyDeath(tipoMuerte, player);
            return;
        }

        player.Respawn();
    }
}