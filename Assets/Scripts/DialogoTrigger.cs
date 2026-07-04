using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class DialogoTrigger : MonoBehaviour
{
    [Header("Diálogo")]
    [SerializeField] private DialogoAsset dialogo;
    [SerializeField] private DialogoParticipanteInfo participanteNpc;

    [Header("Jugador")]
    [SerializeField] private string playerTag = "Player";

    private bool jugadorEnRango;
    private bool usado;
    private Coroutine esperaCoroutine;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag) || dialogo == null || usado)
        {
            return;
        }

        jugadorEnRango = true;

        // Si el jugador ya está en el suelo, iniciar inmediatamente.
        if (JuegoController.Instance != null && JuegoController.Instance.Player != null && JuegoController.Instance.Player.IsOnGround)
        {
            TryStartDialog();
            return;
        }

        // Si no está en el suelo, estar pendiente hasta que lo esté.
        if (esperaCoroutine == null)
        {
            esperaCoroutine = StartCoroutine(TryStartWhenGrounded());
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other == null || !other.CompareTag(playerTag) || usado)
        {
            return;
        }

        jugadorEnRango = false;

        if (esperaCoroutine != null)
        {
            StopCoroutine(esperaCoroutine);
            esperaCoroutine = null;
        }
    }

    private IEnumerator TryStartWhenGrounded()
    {
        while (jugadorEnRango && !usado)
        {
            if (JuegoController.Instance != null && JuegoController.Instance.Player != null && JuegoController.Instance.Player.IsOnGround)
            {
                TryStartDialog();
                yield break;
            }

            yield return null;
        }

        esperaCoroutine = null;
    }

    private void TryStartDialog()
    {
        if (usado || dialogo == null || DialogoController.Instance == null)
        {
            return;
        }

        bool iniciado = DialogoController.Instance.IniciarDialogoSiJugadorPuede(dialogo, participanteNpc);
        if (iniciado)
        {
            ConsumirTrigger();
        }
    }

    private void ConsumirTrigger()
    {
        usado = true;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.enabled = false;
        }

        if (esperaCoroutine != null)
        {
            StopCoroutine(esperaCoroutine);
            esperaCoroutine = null;
        }
    }
}
