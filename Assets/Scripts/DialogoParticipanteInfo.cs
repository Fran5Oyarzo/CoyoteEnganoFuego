using System;
using UnityEngine;

public enum LadoDialogo
{
    Coyote,
    Npc
}

[Serializable]
public class DialogoParticipanteInfo
{
    [SerializeField] private string nombre;
    [SerializeField] private Sprite retrato;
    [SerializeField] private bool mostrarNombre = true;
    [SerializeField] private bool mostrarRetrato = true;
    [SerializeField] private LadoDialogo lado = LadoDialogo.Npc;

    public string Nombre => nombre;

    public Sprite Retrato => retrato;

    public bool MostrarNombre => mostrarNombre;

    public bool MostrarRetrato => mostrarRetrato;

    public LadoDialogo Lado => lado;

    public bool TieneNombreVisible()
    {
        return mostrarNombre && !string.IsNullOrWhiteSpace(nombre);
    }

    public bool TieneRetratoVisible()
    {
        return mostrarRetrato && retrato != null;
    }
}