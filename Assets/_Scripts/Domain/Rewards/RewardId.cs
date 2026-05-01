using System;

namespace Game.Domain.Rewards
{
    
    public readonly struct RewardId : IEquatable<RewardId>
    {
        private readonly string _value;

        public RewardId(string value)
        {
            _value = value ?? string.Empty;
        }

        public string Value => _value ?? string.Empty;

        public bool IsValid => !string.IsNullOrEmpty(_value);

        public bool Equals(RewardId other) =>
            string.Equals(_value, other._value, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is RewardId other && Equals(other);

        public override int GetHashCode() => _value?.GetHashCode() ?? 0;

        public override string ToString() => Value;

        public static bool operator ==(RewardId a, RewardId b) => a.Equals(b);
        public static bool operator !=(RewardId a, RewardId b) => !a.Equals(b);
    }
}