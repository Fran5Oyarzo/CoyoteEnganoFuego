using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-80)]
public class TutorialPopupManager : MonoBehaviour
{
    public static TutorialPopupManager Instance { get; private set; }

    [System.Serializable]
    public class PopupStep
    {
        public Sprite image;
        [TextArea(1,3)] public string text;
    }

    [System.Serializable]
    public class PopupDefinition
    {
        public string id;
        public PopupStep[] steps;
    }

    [Header("UI")]
    [SerializeField] private CanvasGroup popupGroup;
    [SerializeField] private UnityEngine.UI.RawImage popupImage;
    [SerializeField] private TMP_Text popupText;
    [SerializeField] private GameObject popupRoot;
    [Header("Image Layout")]
    [SerializeField] private float popupImageHeight = 400f;

    [Header("Popups")]
    [SerializeField] private PopupDefinition[] popups;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.25f;

    private InputAction confirmAction;
    private Coroutine popupRoutine;

    public bool IsOpen { get; private set; }

    // Popups mostrados en este runtime (persisten entre escenas)
    private static readonly HashSet<string> shownPopups = new HashSet<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }

        confirmAction = new InputAction("TutorialConfirm", InputActionType.Button);
        confirmAction.AddBinding("<Keyboard>/e");
        confirmAction.AddBinding("<Keyboard>/space");
        confirmAction.AddBinding("<Gamepad>/buttonSouth");
        confirmAction.Enable();
    }

    private void OnDestroy()
    {
        if (confirmAction != null)
        {
            confirmAction.Disable();
            confirmAction.Dispose();
        }

        if (Instance == this) Instance = null;
    }

    public bool ShowPopupById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        if (shownPopups.Contains(id)) return false;

        PopupDefinition def = FindPopup(id);
        if (def == null || def.steps == null || def.steps.Length == 0) return false;

        if (popupRoutine != null) StopCoroutine(popupRoutine);
        IsOpen = true;
        popupRoutine = StartCoroutine(ShowPopupCoroutine(def));
        shownPopups.Add(id);
        return true;
    }

    public bool TryShowPopupForNode(string nodeId)
    {
        return ShowPopupById(nodeId);
    }

    private PopupDefinition FindPopup(string id)
    {
        if (popups == null) return null;
        for (int i = 0; i < popups.Length; i++)
        {
            if (popups[i] != null && string.Equals(popups[i].id, id, System.StringComparison.OrdinalIgnoreCase))
                return popups[i];
        }
        return null;
    }

    private IEnumerator ShowPopupCoroutine(PopupDefinition def)
    {
        if (popupRoot == null || popupGroup == null)
        {
            yield break;
        }

        // Pre-populate el primer paso antes de activar el root para evitar
        // que aparezca un placeholder breve mientras se asignan imagen/texto.
        if (def.steps != null && def.steps.Length > 0)
        {
            PopupStep firstStep = def.steps[0];

            if (popupImage != null)
            {
                if (firstStep.image != null && firstStep.image.texture != null)
                {
                    popupImage.gameObject.SetActive(true);
                    popupImage.texture = firstStep.image.texture;

                    RectTransform rt = popupImage.rectTransform;
                    if (rt != null)
                    {
                        float texW = firstStep.image.texture.width;
                        float texH = firstStep.image.texture.height;
                        if (texH > 0f)
                        {
                            float targetH = popupImageHeight;
                            float scale = targetH / texH;
                            float targetW = texW * scale;
                            rt.sizeDelta = new Vector2(targetW, targetH);
                        }
                    }
                }
                else
                {
                    popupImage.gameObject.SetActive(false);
                    popupImage.texture = null;
                }
            }

            if (popupText != null)
            {
                popupText.gameObject.SetActive(true);
                popupText.text = firstStep.text ?? string.Empty;
            }
        }

        popupRoot.SetActive(true);

        // Bloquear gameplay mientras el popup esté activo
        JuegoController.Instance?.SetGameplayLocked(true);

        // Fade-in
        float t = 0f;
        popupGroup.alpha = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            popupGroup.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        popupGroup.alpha = 1f;

        // Mostrar pasos
        for (int s = 0; s < def.steps.Length; s++)
        {
            PopupStep step = def.steps[s];

            if (popupImage != null)
            {
                if (step.image != null && step.image.texture != null)
                {
                    popupImage.gameObject.SetActive(true);
                    popupImage.texture = step.image.texture;

                    // Ajustar ancho manteniendo altura fija (popupImageHeight)
                    RectTransform rt = popupImage.rectTransform;
                    if (rt != null)
                    {
                        float texW = step.image.texture.width;
                        float texH = step.image.texture.height;
                        if (texH > 0f)
                        {
                            float targetH = popupImageHeight;
                            float scale = targetH / texH;
                            float targetW = texW * scale;
                            rt.sizeDelta = new Vector2(targetW, targetH);
                        }
                    }
                }
                else
                {
                    popupImage.gameObject.SetActive(false);
                    popupImage.texture = null;
                }
            }

            if (popupText != null)
            {
                popupText.gameObject.SetActive(true);
                popupText.text = step.text ?? string.Empty;
            }

            // Esperar confirm
            bool waiting = true;
            System.Action<InputAction.CallbackContext> handler = _ => waiting = false;
            confirmAction.performed += handler;
            while (waiting)
            {
                yield return null;
            }
            confirmAction.performed -= handler;
        }

        // Ocultar contenido inmediatamente antes del fade-out para que no permanezca visible
        if (popupImage != null)
        {
            popupImage.gameObject.SetActive(false);
            popupImage.texture = null;
        }

        if (popupText != null)
        {
            popupText.text = string.Empty;
            popupText.gameObject.SetActive(false);
        }

        // Fade-out
        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            popupGroup.alpha = 1f - Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        popupGroup.alpha = 0f;

        popupRoot.SetActive(false);
        popupRoutine = null;
        IsOpen = false;

        if (JuegoController.Instance != null)
        {
            if (DialogoController.Instance == null || !DialogoController.Instance.IsOpen)
            {
                JuegoController.Instance.SetGameplayLocked(false);
            }
        }
    }
}
