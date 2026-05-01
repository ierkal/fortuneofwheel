using UnityEngine;
using Game.Domain.Rewards;

namespace Game.Data.Rewards
{
    [CreateAssetMenu(menuName = "Game/Reward", fileName = "Reward")]
    public sealed class RewardSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private Sprite _icon;
        [SerializeField] private Sprite _cardImage;

        public RewardId Id => new RewardId(_id);
        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public Sprite CardImage => _cardImage;
    }
}