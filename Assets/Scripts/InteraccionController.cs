using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class InteraccionController : MonoBehaviour
{
    [SerializeField] private string interactionBinding = "<Keyboard>/e";

    private IInteractuable interactuableActual;
    private InputAction interactAction;

    private void Awake()
    {
        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding(interactionBinding);
        interactAction.AddBinding("<Gamepad>/buttonSouth");
        interactAction.performed += OnInteractPerformed;
    }

    private void OnEnable()
    {
        interactAction?.Enable();
    }

    private void OnDisable()
    {
        interactAction?.Disable();
    }

    private void OnDestroy()
    {
        if (interactAction != null)
        {
            interactAction.performed -= OnInteractPerformed;
            interactAction.Dispose();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        interactuableActual = ObtenerInteractuable(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (interactuableActual == null)
        {
            interactuableActual = ObtenerInteractuable(other);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        IInteractuable interactuable = ObtenerInteractuable(other);
        if (interactuableActual != null && interactuableActual == interactuable)
        {
            interactuableActual = null;
        }
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        if (DialogoController.Instance != null && DialogoController.Instance.IsOpen)
        {
            return;
        }

        if (interactuableActual == null || !interactuableActual.PuedeInteractuar)
        {
            return;
        }

        if (JuegoController.Instance != null && JuegoController.Instance.IsPaused) 
        {
            return;
        }

        if (JuegoController.Instance != null && JuegoController.Instance.Player != null && !JuegoController.Instance.Player.IsOnGround)
        {
            return;
        }

        interactuableActual.Interactuar();
    }

    private static IInteractuable ObtenerInteractuable(Collider2D other)
    {
        if (other == null)
        {
            return null;
        }

        MonoBehaviour[] behaviours = other.GetComponentsInParent<MonoBehaviour>(true);
        for (int index = 0; index < behaviours.Length; index++)
        {
            if (behaviours[index] is IInteractuable interactuable && interactuable.PuedeInteractuar)
            {
                return interactuable;
            }
        }

        return null;
    }
}