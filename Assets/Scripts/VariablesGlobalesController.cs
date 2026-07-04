using System.Collections.Generic;
using UnityEngine;

public static class VariablesGlobalesController
{
    private static readonly HashSet<string> flags = new HashSet<string>();
    private static readonly HashSet<string> elecciones = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        flags.Clear();
        elecciones.Clear();
    }

    public static void ActivarFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag))
        {
            return;
        }

        flags.Add(flag);
    }

    public static void DesactivarFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag))
        {
            return;
        }

        flags.Remove(flag);
    }

    public static bool TieneFlag(string flag)
    {
        if (string.IsNullOrWhiteSpace(flag))
        {
            return false;
        }

        return flags.Contains(flag);
    }

    public static void RegistrarEleccion(string idEleccion)
    {
        if (string.IsNullOrWhiteSpace(idEleccion))
        {
            return;
        }

        elecciones.Add(idEleccion);
    }

    public static bool FueElegida(string idEleccion)
    {
        if (string.IsNullOrWhiteSpace(idEleccion))
        {
            return false;
        }

        return elecciones.Contains(idEleccion);
    }

    public static void ClearAllFlags()
    {
        flags.Clear();
        elecciones.Clear();
    }
}