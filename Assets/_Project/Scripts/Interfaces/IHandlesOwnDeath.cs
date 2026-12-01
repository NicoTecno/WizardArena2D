namespace Game.Interfaces
{
    /// <summary>
    /// Marca a quien reproduce su propia secuencia de muerte y se destruye solo.
    /// Health no destruye el GameObject si encuentra un componente con esta interfaz.
    /// </summary>
    public interface IHandlesOwnDeath
    {
    }
}
