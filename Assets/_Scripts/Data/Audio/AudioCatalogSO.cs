using System.Collections.Generic;
using UnityEngine;

namespace Game.Data.Audio
{
    [CreateAssetMenu(menuName = "Game/Audio Catalog", fileName = "AudioCatalog")]
    public sealed class AudioCatalogSO : ScriptableObject
    {
        [System.Serializable]
        public struct Entry
        {
            public AudioEvent Event;
            public AudioClip Clip;
            [Range(0f, 1f)] public float Volume;
        }

        [SerializeField] private Entry[] _entries;

        private Dictionary<AudioEvent, Entry> _byEvent;

        public bool TryGet(AudioEvent audioEvent, out Entry entry)
        {
            EnsureBuilt();
            return _byEvent.TryGetValue(audioEvent, out entry);
        }

        private void EnsureBuilt()
        {
            if (_byEvent != null) return;
            _byEvent = new Dictionary<AudioEvent, Entry>(_entries?.Length ?? 0);
            if (_entries == null) return;
            for (int i = 0; i < _entries.Length; i++)
            {
                if (_entries[i].Clip == null) continue;
                if (_byEvent.ContainsKey(_entries[i].Event))
                {
                    Debug.LogWarning(
                        $"AudioCatalog '{name}' has duplicate entry for event {_entries[i].Event}.");
                    continue;
                }
                _byEvent[_entries[i].Event] = _entries[i];
            }
        }

#if UNITY_EDITOR
        private void OnValidate() { _byEvent = null; }
#endif
    }
}