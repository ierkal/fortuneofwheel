namespace Game.Domain.Wheel
{
    public interface IRandomProvider
    {
        int Next(int minInclusive, int maxExclusive);
    }
}