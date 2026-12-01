namespace Game.Interfaces
{
    public interface IBurnable
    {
        void ApplyBurn(float damagePerTick, int ticks, float interval);
    }
}
