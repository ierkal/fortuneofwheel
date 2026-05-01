namespace Game.Domain.Wheels
{
    public interface ISpinResolver
    {
        int Resolve(Wheel wheel, IRandomProvider random);
    }
}