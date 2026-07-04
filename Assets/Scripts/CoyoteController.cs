using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Animator))]
public class CoyoteController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 7f;

    [Header("Suelo")]
    [SerializeField] private string groundTag = "Suelo";
    [SerializeField] private float groundedBufferTime = 0.06f;
    [SerializeField] private float minGroundNormalY = 0.55f;

    [Header("Peligro")]
    [SerializeField] private string hazardTag = "Hazard";

    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite spriteCoyoteHerido;
    [SerializeField] private Sprite spriteCoyoteEstandar;

    private Rigidbody2D rb;
    private CircleCollider2D bodyCollider;
    private InputAction moveAction;
    private InputAction jumpAction;
    private Vector2 moveInput;
    private Vector3 spawnPoint;
    private bool jumpRequested;
    private float groundedTimer;
    private bool facingRight = true;
    private Sprite spriteEstandarInicial;
    private bool spriteHeridoActivo;

    private static readonly int GroundedId = Animator.StringToHash("Grounded");
    private static readonly int MoveSpeedId = Animator.StringToHash("MoveSpeed");
    private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
    private static readonly int JumpingId = Animator.StringToHash("Jumping");
    private static readonly int FallingId = Animator.StringToHash("Falling");
    private static readonly int FacingRightId = Animator.StringToHash("FacingRight");

    public bool FacingRight => facingRight;

    // Exponer si el jugador está en el suelo (true cuando groundedTimer > 0).
    public bool IsOnGround => groundedTimer > 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = animator != null ? animator : GetComponent<Animator>();
        bodyCollider = GetComponent<CircleCollider2D>();
        spriteRenderer = spriteRenderer != null ? spriteRenderer : GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteEstandarInicial = spriteRenderer.sprite;
        }

        rb.freezeRotation = true;

        if (bodyCollider != null)
        {
            bodyCollider.isTrigger = false;
        }

        groundedTimer = 0f;
        spawnPoint = transform.position;

        moveAction = new InputAction("Move", InputActionType.Value);
        var keyboardMove = moveAction.AddCompositeBinding("2DVector");
        keyboardMove.With("Up", "<Keyboard>/w");
        keyboardMove.With("Down", "<Keyboard>/s");
        keyboardMove.With("Left", "<Keyboard>/a");
        keyboardMove.With("Right", "<Keyboard>/d");

        var arrowsMove = moveAction.AddCompositeBinding("2DVector");
        arrowsMove.With("Up", "<Keyboard>/upArrow");
        arrowsMove.With("Down", "<Keyboard>/downArrow");
        arrowsMove.With("Left", "<Keyboard>/leftArrow");
        arrowsMove.With("Right", "<Keyboard>/rightArrow");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
        jumpAction.performed += OnJumpPerformed;

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.RegisterPlayer(this);
        }
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        jumpAction?.Enable();

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.RegisterPlayer(this);
        }
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        jumpAction?.Disable();
        jumpRequested = false;
        moveInput = Vector2.zero;
    }

    private void Update()
    {
        if (IsGamePaused())
        {
            moveInput = Vector2.zero;
            UpdateAnimatorState();
            return;
        }

        moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        if (moveInput.x > 0.01f)
        {
            facingRight = true;
        }
        else if (moveInput.x < -0.01f)
        {
            facingRight = false;
        }

        UpdateAnimatorState();
    }

    private void FixedUpdate()
    {
        if (IsGamePaused())
        {
            return;
        }

        rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);

        groundedTimer = Mathf.Max(0f, groundedTimer - Time.fixedDeltaTime);

        if (jumpRequested && IsGrounded())
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            groundedTimer = 0f;
        }

        if (jumpRequested)
        {
            jumpRequested = false;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (TryHandleHazard(collision.collider))
        {
            return;
        }

        RefreshGroundedFromCollision(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (TryHandleHazard(collision.collider))
        {
            return;
        }

        RefreshGroundedFromCollision(collision);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHandleHazard(other);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag(groundTag))
        {
            return;
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (IsGamePaused())
        {
            return;
        }

        jumpRequested = true;
    }

    private void OnDestroy()
    {
        if (jumpAction != null)
        {
            jumpAction.performed -= OnJumpPerformed;
            jumpAction.Dispose();
        }

        moveAction?.Dispose();
    }

    private bool IsGrounded()
    {
        return groundedTimer > 0f;
    }

    private void RefreshGroundedFromCollision(Collision2D collision)
    {
        if (!collision.collider.CompareTag(groundTag))
        {
            return;
        }

        ContactPoint2D[] contacts = collision.contacts;
        for (int index = 0; index < contacts.Length; index++)
        {
            // Solo consideramos suelo los contactos cuya normal apunta claramente hacia arriba.
            if (contacts[index].normal.y >= minGroundNormalY)
            {
                groundedTimer = groundedBufferTime;
                return;
            }
        }
    }

    private bool TryHandleHazard(Collider2D other)
    {
        if (other == null || !other.CompareTag(hazardTag))
        {
            return false;
        }

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.NotifyDeath(CausaMuerte.Trampa, this);
        }
        else
        {
            Respawn();
        }

        return true;
    }

    private bool IsGamePaused()
    {
        return JuegoController.Instance != null && JuegoController.Instance.IsGameplayBlocked;
    }

    private void UpdateAnimatorState()
    {
        if (animator == null || rb == null || spriteHeridoActivo)
        {
            return;
        }

        Vector2 velocity = rb.linearVelocity;
        bool grounded = IsGrounded();

        animator.SetBool(GroundedId, grounded);
        animator.SetFloat(MoveSpeedId, velocity.x);
        animator.SetFloat(VerticalSpeedId, velocity.y);
        animator.SetBool(JumpingId, !grounded && velocity.y > 0.1f);
        animator.SetBool(FallingId, !grounded && velocity.y < -0.1f);
        animator.SetBool(FacingRightId, facingRight);
    }

    public void AplicarSpriteHerido()
    {
        if (spriteCoyoteHerido == null)
        {
            return;
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            return;
        }

        if (animator != null)
        {
            animator.enabled = false;
        }

        spriteRenderer.sprite = spriteCoyoteHerido;
        spriteHeridoActivo = true;
    }

    public void RestaurarSpriteEstandar()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            Sprite spriteObjetivo = spriteCoyoteEstandar != null ? spriteCoyoteEstandar : spriteEstandarInicial;
            if (spriteObjetivo != null)
            {
                spriteRenderer.sprite = spriteObjetivo;
            }
        }

        spriteHeridoActivo = false;

        if (animator != null)
        {
            animator.enabled = true;
            animator.Update(0f);
        }

        UpdateAnimatorState();
    }

    // La escena guarda la posición de salida para reutilizarla en cada respawn.
    public void Respawn()
    {
        rb.linearVelocity = Vector2.zero;
        transform.position = spawnPoint;
        groundedTimer = groundedBufferTime;
    }
}