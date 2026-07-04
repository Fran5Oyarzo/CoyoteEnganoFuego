using System;
using UnityEngine;

[CreateAssetMenu(fileName = "ConfiguracionMusicaNivel", menuName = "CoyoteFuego/Audio/Configuracion de musica de nivel")]
public class ConfiguracionMusicaNivel : ScriptableObject
{
    [SerializeField] private CapaMusicaNivel[] capas = new CapaMusicaNivel[5];

    public CapaMusicaNivel[] Capas => capas;

    private void OnValidate()
    {
        if (capas == null)
        {
            capas = new CapaMusicaNivel[5];
            return;
        }

        // Asegurar que la configuración tenga al menos 5 capas y como máximo 8.
        if (capas.Length < 5)
        {
            Array.Resize(ref capas, 5);
        }

        if (capas.Length > 8)
        {
            Array.Resize(ref capas, 8);
        }
    }
}

[Serializable]
public class CapaMusicaNivel
{
    [Tooltip("Audio clip que reproducirá esta capa.")]
    public AudioClip clip;

    [Range(0f, 1f)]
    [Tooltip("Volumen objetivo de esta capa.")]
    public float volumen = 1f;

    [Tooltip("Si está activo, la capa se reproduce al configurar el nivel.")]
    public bool activa = true;

    [Tooltip("Si se asigna un clip nuevo, reinicia la capa desde el inicio.")]
    public bool reiniciarAlActivar = true;
}