using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Game.Data.Audio;
using Game.Data.Configs;
using Game.Data.Wheels;
using Game.Domain.Events;

namespace Game.Presentation.Views
{
    public sealed class AudioManager : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private EventBusProvider _busProvider;
        [SerializeField] private ZoneProgressionSO _zoneProgression;
        [SerializeField] private AudioCatalogSO _catalog;

        [Header("Tier audio cues")]
        [Tooltip("Plays the SafeZoneReached cue when the player lands on this tier (e.g. silver).")]
        [SerializeField] private WheelConfigSO _safeTier;
        [Tooltip("Plays the SuperZoneReached cue when the player lands on this tier (e.g. gold).")]
        [SerializeField] private WheelConfigSO _superTier;

        [Header("Mixing")]
        [SerializeField, Range(0f, 1f)] private float _masterVolume = 1f;
        [SerializeField, Min(2)] private int _poolSize = 4;
        [SerializeField, Range(0.05f, 0.5f)] private float _fadeOutDuration = 0.15f;

        private SubscriptionScope _subs;
        private List<AudioSource> _pool;
        private int _nextPoolIndex;

        private AudioSource _spinSource;
        private AudioClip _spinClip;
        private AudioSource _bombSource;
        private AudioClip _bombClip;

        private void Awake()
        {
            _pool = new List<AudioSource>(_poolSize);
            for (int i = 0; i < _poolSize; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _pool.Add(src);
            }
        }

        private void OnEnable()
        {
            if (_busProvider == null || _busProvider.Bus == null)
            {
                Debug.LogWarning("[AudioManager] Bus unavailable.");
                return;
            }
            _subs = new SubscriptionScope(_busProvider.Bus);
            _subs.Subscribe<SpinStartedEvent>(OnSpinStarted);
            _subs.Subscribe<SpinAnimationCompletedEvent>(OnSpinAnimationCompleted);
            _subs.Subscribe<RevealedEvent>(OnRevealed);
            _subs.Subscribe<BombHitEvent>(OnBombHit);
            _subs.Subscribe<RevivedEvent>(OnRevived);
            _subs.Subscribe<SessionResetEvent>(OnSessionReset);
            _subs.Subscribe<ZoneChangedEvent>(OnZoneChanged);
        }

        private void OnDisable()
        {
            _subs?.Dispose();
            _subs = null;
        }
        private void OnSpinStarted(SpinStartedEvent _)
        {
            _spinSource = Play(AudioEvent.SpinStart);
            _spinClip = _spinSource != null ? _spinSource.clip : null;
        }

        private void OnSpinAnimationCompleted(SpinAnimationCompletedEvent _)
        {
            FadeOutAndStop(_spinSource, _spinClip, _fadeOutDuration);
            _spinSource = null;
            _spinClip = null;
        }
        private void OnBombHit(BombHitEvent _)
        {
            _bombSource = Play(AudioEvent.BombHit);
            _bombClip = _bombSource != null ? _bombSource.clip : null;
        }

        private void OnRevived(RevivedEvent _)
        {
            FadeOutAndStop(_bombSource, _bombClip, _fadeOutDuration);
            _bombSource = null;
            _bombClip = null;
        }

        private void OnSessionReset(SessionResetEvent _)
        {
            FadeOutAndStop(_bombSource, _bombClip, _fadeOutDuration);
            _bombSource = null;
            _bombClip = null;
        }

        private void OnRevealed(RevealedEvent _) => Play(AudioEvent.Reveal);

        private void OnZoneChanged(ZoneChangedEvent e)
        {
            WheelConfigSO cfg = _zoneProgression.ResolveConfigForZone(e.NewZone);
            if (cfg == null) return;

            if (cfg == _superTier)
            {
                Play(AudioEvent.SuperZoneReached);
            }
            else if (cfg == _safeTier)
            {
                Play(AudioEvent.SafeZoneReached);
            }
        }

        private AudioSource Play(AudioEvent audioEvent)
        {
            if (_catalog == null) return null;
            if (!_catalog.TryGet(audioEvent, out AudioCatalogSO.Entry entry)) return null;
            if (entry.Clip == null) return null;

            AudioSource src = NextSource();

            src.DOKill();

            src.clip = entry.Clip;
            src.volume = entry.Volume * _masterVolume;
            src.Play();
            return src;
        }

        private void FadeOutAndStop(AudioSource src, AudioClip expectedClip, float duration)
        {
            if (src == null || src.clip != expectedClip || !src.isPlaying) return;

            src.DOFade(0f, duration)
               .OnComplete(() =>
               {
                   if (src != null && src.clip == expectedClip)
                   {
                       src.Stop();
                       src.volume = 1f;
                   }
               });
        }

        private AudioSource NextSource()
        {
            AudioSource src = _pool[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _pool.Count;
            return src;
        }
    }
}
