namespace Game.Domain.Wheel
{
    public interface ISpinResolver
    {
        int Resolve(Wheel wheel, IRandomProvider random);
    }
}