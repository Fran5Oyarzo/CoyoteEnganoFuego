using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CapaMusicaTrigger : MonoBehaviour
{
    [Tooltip("Índice de la capa de música a afectar.")]
    [SerializeField] private int indiceCapa = 1;

    [Tooltip("Clip opcional que se asignará a la capa al activarla.")]
    [SerializeField] private AudioClip clip;

    [Range(0f, 1f)]
    [Tooltip("Volumen objetivo que aporta esta zona al entrar el jugador.")]
    [SerializeField] private float aporteVolumen = 1f;

    [Tooltip("Duración del fade al entrar/salir (segundos).")]
    [SerializeField] private float fadeDuration = 0.35f;

    [Tooltip("Si está activo, la capa reinicia su reproducción al entrar (solo si se asigna clip la primera vez).")]
    [SerializeField] private bool reiniciarAlEntrar = false;

    // Contadores y acumuladores por capa (compartidos entre instancias)
    private static readonly Dictionary<int, int> counts = new Dictionary<int, int>();
    private static readonly Dictionary<int, float> cumulativeVolume = new Dictionary<int, float>();
    private static readonly Dictionary<int, AudioClip> assignedClip = new Dictionary<int, AudioClip>();
    private static readonly List<CapaMusicaTrigger> instances = new List<CapaMusicaTrigger>();

    private void Awake()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null)
        {
            Debug.LogWarning("CapaMusicaTrigger: requiere un BoxCollider2D.", this);
            enabled = false;
            return;
        }

        if (!col.isTrigger)
        {
            Debug.LogWarning("CapaMusicaTrigger: el BoxCollider2D debe tener 'Is Trigger' activado.", this);
        }
        colliderRef = col;
    }

    private BoxCollider2D colliderRef;

    private void OnEnable()
    {
        if (!instances.Contains(this)) instances.Add(this);
    }

    private void OnDisable()
    {
        if (instances.Contains(this)) instances.Remove(this);
    }

    private void OnDestroy()
    {
        if (instances.Contains(this)) instances.Remove(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        int idx = indiceCapa;

        if (!counts.ContainsKey(idx)) counts[idx] = 0;
        counts[idx] = counts[idx] + 1;

        float prev = 0f;
        cumulativeVolume.TryGetValue(idx, out prev);
        float next = Mathf.Clamp01(prev + aporteVolumen);
        cumulativeVolume[idx] = next;

        // Si es la primera activación y hay clip, asignarlo (no forzamos cambios de clip posteriores)
        if (!assignedClip.ContainsKey(idx) && clip != null)
        {
            assignedClip[idx] = clip;
            MusicaController.Instance?.ActivarCapa(idx, clip, next, reiniciarAlEntrar);
            MusicaController.Instance?.SetLayerTemporaryFlag(idx, true);
            return;
        }

        // Ajustar volumen acorde al acumulado
        if (MusicaController.Instance != null)
        {
            MusicaController.Instance.AjustarVolumenCapa(idx, next, fadeDuration);
            MusicaController.Instance?.SetLayerTemporaryFlag(idx, true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Player"))
            return;

        int idx = indiceCapa;

        if (!counts.ContainsKey(idx))
        {
            return;
        }

        counts[idx] = Mathf.Max(0, counts[idx] - 1);

        float prev = 0f;
        cumulativeVolume.TryGetValue(idx, out prev);
        float next = Mathf.Clamp01(prev - aporteVolumen);

        if (next <= 0f)
        {
            cumulativeVolume.Remove(idx);
            assignedClip.Remove(idx);
            counts.Remove(idx);

            // Si no quedan contribuciones, bajar a 0
            MusicaController.Instance?.AjustarVolumenCapa(idx, 0f, fadeDuration);
            MusicaController.Instance?.SetLayerTemporaryFlag(idx, false);
            return;
        }

        cumulativeVolume[idx] = next;
        MusicaController.Instance?.AjustarVolumenCapa(idx, next, fadeDuration);
    }

    // Recalcula las contribuciones de todas las instancias para una posición dada
    public static void RecalculateForPosition(Vector2 position)
    {
        if (MusicaController.Instance == null) return;

        counts.Clear();
        cumulativeVolume.Clear();
        assignedClip.Clear();

        // Recolectar volúmenes y clips desde triggers que contengan la posición
        foreach (var inst in instances)
        {
            if (inst == null || inst.colliderRef == null) continue;

            if (inst.colliderRef.OverlapPoint(position))
            {
                int idx = inst.indiceCapa;
                if (!counts.ContainsKey(idx)) counts[idx] = 0;
                counts[idx] = counts[idx] + 1;

                float prev = 0f;
                cumulativeVolume.TryGetValue(idx, out prev);
                cumulativeVolume[idx] = Mathf.Clamp01(prev + inst.aporteVolumen);

                if (!assignedClip.ContainsKey(idx) && inst.clip != null)
                {
                    assignedClip[idx] = inst.clip;
                }
            }
        }

        int capasCount = MusicaController.Instance.CapasCount;
        for (int i = 0; i < capasCount; i++)
        {
            float v = 0f;
            cumulativeVolume.TryGetValue(i, out v);

            AudioClip clipToAssign = null;
            assignedClip.TryGetValue(i, out clipToAssign);

            if (v > 0f)
            {
                if (clipToAssign != null)
                {
                    MusicaController.Instance.ActivarCapa(i, clipToAssign, v, false);
                }
                else
                {
                    MusicaController.Instance.AjustarVolumenCapa(i, v, -1f);
                }
            }
            else
            {
                MusicaController.Instance.AjustarVolumenCapa(i, 0f, -1f);
            }
        }
    }
}
