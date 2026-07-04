using System;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogoAsset", menuName = "CoyoteFuego/Dialogos/Dialogo")]
public class DialogoAsset : ScriptableObject
{
    [SerializeField] private string nodoInicialId = "inicio";
    [SerializeField] private DialogoNodo[] nodos;
    [SerializeField] private AudioClip sfxAlIniciar;
    [SerializeField] private AccionCapaMusica[] capasActivarAlIniciar;
    [SerializeField] private int[] capasDesactivarAlIniciar;

    public string NodoInicialId => nodoInicialId;

    public DialogoNodo[] Nodos => nodos;

    public AudioClip SfxAlIniciar => sfxAlIniciar;

    public AccionCapaMusica[] CapasActivarAlIniciar => capasActivarAlIniciar;

    public int[] CapasDesactivarAlIniciar => capasDesactivarAlIniciar;

    public bool TryObtenerNodo(string id, out DialogoNodo nodo)
    {
        if (string.IsNullOrWhiteSpace(id) || nodos == null)
        {
            nodo = null;
            return false;
        }

        for (int index = 0; index < nodos.Length; index++)
        {
            if (nodos[index] != null && string.Equals(nodos[index].id, id, StringComparison.OrdinalIgnoreCase))
            {
                nodo = nodos[index];
                return true;
            }
        }

        nodo = null;
        return false;
    }
}

[Serializable]
public class AccionCapaMusica
{
    [Range(0, 7)]
    [Tooltip("Índice de la capa de música a activar o ajustar.")]
    public int indiceCapa;

    [Tooltip("Clip opcional que se asignará a la capa al activarla.")]
    public AudioClip clip;

    [Range(0f, 1f)]
    [Tooltip("Volumen objetivo de la capa.")]
    public float volumen = 1f;

    [Tooltip("Si está activo, la capa reinicia desde el inicio al activarse.")]
    public bool reiniciarAlActivar = true;
}

[Serializable]
public class DialogoNodo
{
    [Tooltip("Identificador único de este nodo.")]
    public string id = "inicio";

    [Tooltip("Lado que habla en este nodo.")]
    public LadoDialogo ladoHablante = LadoDialogo.Npc;

    [Tooltip("Si está desactivado, este nodo no muestra hablantes, imágenes ni títulos, aunque tenga lado asignado.")]
    public bool mostrarHablante = true;

    [Tooltip("Nombre del hablante. Si está vacío, se oculta el rótulo.")]
    public string hablante;

    [Tooltip("Si está activo, el nodo usa el nombre y retrato del participante asociado en lugar de estos valores.")]
    public bool usarParticipanteAsociado = true;

    [Tooltip("Imagen asociada al hablante. Puede quedar vacía.")]
    public Sprite retrato;

    [Tooltip("Nombre alternativo para este nodo cuando no se use el participante asociado.")]
    public string nombreAlternativo;

    [Tooltip("Retrato alternativo para este nodo cuando no se use el participante asociado.")]
    public Sprite retratoAlternativo;

    [TextArea(3, 8)]
    [Tooltip("Texto principal que se mostrará con efecto caracter por caracter.")]
    public string mensaje;

    [Tooltip("Nodo siguiente cuando no hay opciones.")]
    public string siguienteNodoId;

    [Tooltip("Saltos condicionales evaluados en orden antes de usar el siguiente nodo normal.")]
    public DialogoSiguienteCondicional[] siguientesCondicionales;

    [Tooltip("Flag requerida para que este nodo se pueda mostrar.")]
    public string requiereFlag;

    [Tooltip("Si existe esta flag, este nodo quedará bloqueado y no se mostrará.")]
    public string bloqueaSiFlag;

    [Tooltip("Si existe cualquiera de estas flags, este nodo quedará bloqueado y no se mostrará.")]
    public string[] bloqueaSiFlags;

    [Tooltip("Flag que se activa al entrar en este nodo.")]
    public string marcaFlagAlEntrar;

    [Tooltip("Efecto de sonido al entrar en este nodo.")]
    public AudioClip sfxAlEntrar;

    [Tooltip("Capas de música que se activan al entrar en este nodo.")]
    public AccionCapaMusica[] capasActivarAlEntrar;

    [Tooltip("Índices de capas que se desactivan al entrar en este nodo.")]
    public int[] capasDesactivarAlEntrar;

    [Tooltip("Opciones disponibles desde este nodo.")]
    public DialogoOpcion[] opciones;

    [Tooltip("Id del popup tutorial a mostrar cuando se muestran las opciones de este nodo.")]
    public string tutorialId;

    [Tooltip("Id de rutina a ejecutar al entrar en este nodo. Se resuelve en RutinasDialogoController.")]
    public string rutinaAlEntrar;

    public bool PuedeMostrarse()
    {
        if (!string.IsNullOrWhiteSpace(requiereFlag) && !VariablesGlobalesController.TieneFlag(requiereFlag))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(bloqueaSiFlag) && VariablesGlobalesController.TieneFlag(bloqueaSiFlag))
        {
            return false;
        }

        if (bloqueaSiFlags != null)
        {
            for (int i = 0; i < bloqueaSiFlags.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(bloqueaSiFlags[i]) && VariablesGlobalesController.TieneFlag(bloqueaSiFlags[i]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public string ObtenerSiguienteNodoId()
    {
        if (siguientesCondicionales != null)
        {
            for (int index = 0; index < siguientesCondicionales.Length; index++)
            {
                DialogoSiguienteCondicional siguiente = siguientesCondicionales[index];
                if (siguiente != null && siguiente.CumpleCondicion())
                {
                    return siguiente.siguienteNodoId;
                }
            }
        }

        return siguienteNodoId;
    }
}

[Serializable]
public class DialogoSiguienteCondicional
{
    [Tooltip("Flag que debe existir para usar este salto.")]
    public string requiereFlag;

    [Tooltip("Todas estas flags deben existir para usar este salto.")]
    public string[] requiereFlags;

    [Tooltip("Flag que no debe existir para usar este salto.")]
    public string bloqueaSiFlag;

    [Tooltip("Ninguna de estas flags debe existir para usar este salto.")]
    public string[] bloqueaSiFlags;

    [Tooltip("Nodo destino si esta condición se cumple.")]
    public string siguienteNodoId;

    public bool CumpleCondicion()
    {
        if (!string.IsNullOrWhiteSpace(requiereFlag) && !VariablesGlobalesController.TieneFlag(requiereFlag))
        {
            return false;
        }

        if (requiereFlags != null)
        {
            for (int index = 0; index < requiereFlags.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(requiereFlags[index]) && !VariablesGlobalesController.TieneFlag(requiereFlags[index]))
                {
                    return false;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(bloqueaSiFlag) && VariablesGlobalesController.TieneFlag(bloqueaSiFlag))
        {
            return false;
        }

        if (bloqueaSiFlags != null)
        {
            for (int index = 0; index < bloqueaSiFlags.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(bloqueaSiFlags[index]) && VariablesGlobalesController.TieneFlag(bloqueaSiFlags[index]))
                {
                    return false;
                }
            }
        }

        return !string.IsNullOrWhiteSpace(siguienteNodoId);
    }
}

[Serializable]
public class DialogoOpcion
{
    [Tooltip("Identificador único de la opción. Se usa para recordar decisiones durante el runtime.")]
    public string id = "opcion";

    [TextArea(2, 4)]
    [Tooltip("Texto visible en el botón de la opción.")]
    public string texto;

    [Tooltip("Nodo al que salta esta opción.")]
    public string siguienteNodoId;

    [Tooltip("Flag requerida para que esta opción sea visible.")]
    public string requiereFlag;

    [Tooltip("Flag que se activa al elegir esta opción.")]
    public string marcaFlagAlElegir;

    [Tooltip("Flag que se desactiva al elegir esta opción.")]
    public string desactivaFlagAlElegir;

    [Tooltip("Efecto de sonido al elegir esta opción.")]
    public AudioClip sfxAlElegir;

    [Tooltip("Capas de música que se activan al elegir esta opción.")]
    public AccionCapaMusica[] capasActivarAlElegir;

    [Tooltip("Índices de capas que se desactivan al elegir esta opción.")]
    public int[] capasDesactivarAlElegir;

    [Tooltip("Id de rutina a ejecutar al elegir esta opción. Se resuelve en RutinasDialogoController.")]
    public string rutinaAlElegir;

    [Tooltip("Si está activo, la opción desaparece después de haber sido elegida una vez en esta partida.")]
    public bool unaSolaVez;

    public bool PuedeMostrarse()
    {
        if (!string.IsNullOrWhiteSpace(requiereFlag) && !VariablesGlobalesController.TieneFlag(requiereFlag))
        {
            return false;
        }

        if (unaSolaVez && !string.IsNullOrWhiteSpace(id) && VariablesGlobalesController.FueElegida(id))
        {
            return false;
        }

        return true;
    }
}