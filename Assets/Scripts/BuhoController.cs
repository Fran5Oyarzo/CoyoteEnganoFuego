using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class BuhoController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float patrolDistance = 2f;

    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("Tags")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool usarColliderTrigger = true;

    private static readonly int FacingRightId = Animator.StringToHash("FacingRight");
    private static readonly int MovingId = Animator.StringToHash("Moving");
    private static readonly int AttackingId = Animator.StringToHash("Attacking");

    private Vector3 startPosition;
    private int direction = 1;
    private bool stoppedByPlayer;
    private bool attacking;
    private Collider2D contactoCollider;

    private void Awake()
    {
        startPosition = transform.position;
        animator = animator != null ? animator : GetComponent<Animator>();
        contactoCollider = GetComponent<Collider2D>();

        if (contactoCollider != null && usarColliderTrigger)
        {
            contactoCollider.isTrigger = true;
        }
    }

    private void Update()
    {
        UpdateAnimatorState();

        if (stoppedByPlayer || IsGamePaused())
        {
            return;
        }

        float minX = startPosition.x - patrolDistance;
        float maxX = startPosition.x + patrolDistance;

        Vector3 currentPosition = transform.position;
        currentPosition.x += direction * moveSpeed * Time.deltaTime;

        if (currentPosition.x >= maxX)
        {
            currentPosition.x = maxX;
            direction = -1;
        }
        else if (currentPosition.x <= minX)
        {
            currentPosition.x = minX;
            direction = 1;
        }

        transform.position = currentPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleContacto(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleContacto(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
        {
            return;
        }

        stoppedByPlayer = false;
        attacking = false;
    }

    private void HandleContacto(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
        {
            return;
        }

        // El búho se detiene mientras el jugador esté en contacto.
        stoppedByPlayer = true;
        attacking = true;

        CoyoteController player = other.GetComponentInParent<CoyoteController>();
        if (player == null && JuegoController.Instance != null)
        {
            player = JuegoController.Instance.Player;
        }

        if (player == null)
        {
            return;
        }

        // La lógica original usa la orientación del jugador para decidir qué panel mostrar.
        bool showDialog = player.FacingRight;
    }
    private void UpdateAnimatorState()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(FacingRightId, direction > 0);
        animator.SetBool(MovingId, !stoppedByPlayer);
        animator.SetBool(AttackingId, attacking);
    }

    private bool IsGamePaused()
    {
        return JuegoController.Instance != null && JuegoController.Instance.IsGameplayBlocked;
    }
}