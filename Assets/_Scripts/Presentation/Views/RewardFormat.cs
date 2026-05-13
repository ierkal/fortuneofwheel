namespace Game.Presentation.Views
{
    public static class RewardFormat
    {
        public static string Count(int amount) => amount > 0 ? $"x{amount}" : "";
    }
}