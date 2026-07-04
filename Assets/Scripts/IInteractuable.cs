public interface IInteractuable
{
    string TextoInteraccion { get; }

    bool PuedeInteractuar { get; }

    void Interactuar();
}