using UnityEngine;

public class PlantaNivel2 : MonoBehaviour, IInteractuable
{
    [SerializeField] private string flagPlanta;
    [SerializeField] private bool requiereLupa = true;
    [SerializeField] private AudioClip sfxRecolectar;

    public string TextoInteraccion => "Examinar";

    public bool PuedeInteractuar => true;

    public void Interactuar()
    {
        if (requiereLupa &&
            !VariablesGlobalesController.TieneFlag("tiene_lupa"))
        {
            Debug.Log("Necesitas algo para observar mejor.");
            return;
        }

        VariablesGlobalesController.ActivarFlag(flagPlanta);

        if (MusicaController.Instance != null && sfxRecolectar != null)
        {
            MusicaController.Instance.ReproducirEfecto(sfxRecolectar);
        }

        Debug.Log("Planta examinada: " + flagPlanta);
    }
}