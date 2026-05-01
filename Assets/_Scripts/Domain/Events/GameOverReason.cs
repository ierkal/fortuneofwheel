namespace Game.Domain.Events
{
    public enum GameOverReason
    {
        Bomb,   // player gave up after a bomb hit
        Leave   // player pressed the leave button
    }
}