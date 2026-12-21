using System;
using UnityEngine;

namespace Salesforce.GSAR.Unity
{
    /// <summary>
    /// Prototype safety gate that waits until the phone has been held still long
    /// enough before allowing an interactive incident to begin.
    ///
    /// This is deliberately conservative and must be calibrated on physical devices.
    /// It is not a medical, navigation, or fall-detection system.
    /// </summary>
    public sealed class MotionSafetyGate : MonoBehaviour
    {
        [Header("Stillness thresholds")]
        [SerializeField] private float accelerationDeltaThreshold = 0.045f;
        [SerializeField] private float rotationRateThreshold = 0.22f;
        [SerializeField] private float requiredStableSeconds = 1.5f;
        [SerializeField, Range(0.01f, 1f)] private float smoothing = 0.12f;

        public bool IsStable { get; private set; }
        public float StableProgress => requiredStableSeconds <= 0f
            ? 1f
            : Mathf.Clamp01(_stableSeconds / requiredStableSeconds);

        public event Action<bool> StabilityChanged;

        private Vector3 _smoothedAcceleration;
        private bool _hasAccelerationSample;
        private float _stableSeconds;

        private void OnEnable()
        {
            if (SystemInfo.supportsGyroscope)
                Input.gyro.enabled = true;

            _hasAccelerationSample = false;
            _stableSeconds = 0f;
            SetStable(false);
        }

        private void Update()
        {
            var acceleration = Input.acceleration;
            if (!_hasAccelerationSample)
            {
                _smoothedAcceleration = acceleration;
                _hasAccelerationSample = true;
            }

            _smoothedAcceleration = Vector3.Lerp(
                _smoothedAcceleration,
                acceleration,
                smoothing);

            var accelerationDelta = (acceleration - _smoothedAcceleration).magnitude;
            var rotationRate = SystemInfo.supportsGyroscope && Input.gyro.enabled
                ? Input.gyro.rotationRateUnbiased.magnitude
                : 0f;

            var stillNow = accelerationDelta <= accelerationDeltaThreshold &&
                           rotationRate <= rotationRateThreshold;

            if (stillNow)
                _stableSeconds += Time.unscaledDeltaTime;
            else
                _stableSeconds = 0f;

            SetStable(_stableSeconds >= requiredStableSeconds);
        }

        public void ResetGate()
        {
            _stableSeconds = 0f;
            SetStable(false);
        }

        private void SetStable(bool value)
        {
            if (IsStable == value) return;
            IsStable = value;
            StabilityChanged?.Invoke(value);
        }
    }
}
