using Game.Data.Rewards;
using UnityEngine;

[CreateAssetMenu(fileName = "SuperZoneBonusCatalog", menuName = "Game/Super Zone Bonus Catalog")]
public sealed class SuperZoneBonusCatalogSO : ScriptableObject
{
    [SerializeField] private RewardSO[] _rewards;

    public int Count => _rewards == null ? 0 : _rewards.Length;

    public RewardSO GetByIndexOrNull(int index)
    {
        if (_rewards == null || index < 0 || index >= _rewards.Length) return null;
        return _rewards[index];
    }
}