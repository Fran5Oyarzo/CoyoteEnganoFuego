using UnityEngine;

public class PausaUIController : MonoBehaviour
{
    [Header("Pausa")]
    [SerializeField] private Canvas pauseCanvas;

    private void Awake()
    {
        if (pauseCanvas == null)
        {
            enabled = false;
            return;
        }

        SetVisible(false);

        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.RegisterPausaUI(this);
        }
    }

    private void OnEnable()
    {
        if (JuegoController.Instance != null)
        {
            JuegoController.Instance.RegisterPausaUI(this);
        }
    }

    public void SetVisible(bool visible)
    {
        if (pauseCanvas != null)
        {
            pauseCanvas.gameObject.SetActive(visible);
        }
    }
}