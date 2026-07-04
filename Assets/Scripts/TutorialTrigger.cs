using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] private string popupId;
    [SerializeField] private string playerTag = "Player";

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
        if (other == null || !other.CompareTag(playerTag)) return;

        if (TutorialPopupManager.Instance != null && !string.IsNullOrWhiteSpace(popupId))
        {
            TutorialPopupManager.Instance.ShowPopupById(popupId);
        }
    }
}
