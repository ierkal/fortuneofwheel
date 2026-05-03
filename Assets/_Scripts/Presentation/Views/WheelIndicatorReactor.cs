using DG.Tweening;
using UnityEngine;
using Game.Domain.Wheels;

namespace Game.Presentation.Views
{
    public sealed class WheelIndicatorReactor : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private RectTransform _wheelRoot;
        [SerializeField] private RectTransform _indicatorRect;

        [Header("Tick reaction")]
        [SerializeField, Range(2f, 25f)] private float _maxTickAngle = 12f;
        [SerializeField, Range(0.02f, 0.2f)] private float _tickOutDuration = 0.05f;
        [SerializeField, Range(0.05f, 0.3f)] private float _tickReturnDuration = 0.12f;

        [Header("Speed scaling")]
        [SerializeField, Range(50f, 1000f)] private float _maxIntensitySpeed = 300f;

        private const float SliceAngle = 360f / Wheel.SliceCount;  

        private float _previousWheelAngle;
        private float _accumulatedDelta;  
        private Tween _activeTickTween;
        private float _restAngleZ;

        private void Awake()
        {
            _restAngleZ = _indicatorRect.localEulerAngles.z;
            if (_restAngleZ > 180f) _restAngleZ -= 360f;   
        }

        private void OnEnable()
        {
            _previousWheelAngle = _wheelRoot.localEulerAngles.z;
            _accumulatedDelta = 0f;
        }

        private void OnDisable()
        {
            _activeTickTween?.Kill();
            _activeTickTween = null;
        }

        private void LateUpdate()
        {
            float currentWheelAngle = _wheelRoot.localEulerAngles.z;

            float frameDelta = Mathf.DeltaAngle(_previousWheelAngle, currentWheelAngle);
            _previousWheelAngle = currentWheelAngle;

            _accumulatedDelta += Mathf.Abs(frameDelta);

            float angularSpeed = Mathf.Abs(frameDelta) / Mathf.Max(Time.deltaTime, 0.001f);

            while (_accumulatedDelta >= SliceAngle)
            {
                _accumulatedDelta -= SliceAngle;
                Tick(angularSpeed);
            }
        }

        private void Tick(float angularSpeed)
        {
            float intensity = Mathf.Clamp01(angularSpeed / _maxIntensitySpeed);
            float tickAngle = _maxTickAngle * intensity;

            _activeTickTween?.Kill();

            float kickedAngle = _restAngleZ - tickAngle;
            float duration = _tickOutDuration + _tickReturnDuration;

            Sequence seq = DOTween.Sequence();
            seq.Append(
                _indicatorRect.DOLocalRotate(
                    new Vector3(0, 0, kickedAngle),
                    _tickOutDuration,
                    RotateMode.Fast)
                    .SetEase(Ease.OutQuad));
            seq.Append(
                _indicatorRect.DOLocalRotate(
                    new Vector3(0, 0, _restAngleZ),
                    _tickReturnDuration,
                    RotateMode.Fast)
                    .SetEase(Ease.OutBack));

            _activeTickTween = seq;
        }
    }
}