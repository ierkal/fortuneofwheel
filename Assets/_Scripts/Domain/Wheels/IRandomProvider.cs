namespace Game.Domain.Wheels
{
    public interface IRandomProvider
    {
        int Next(int minInclusive, int maxExclusive);
    }
}