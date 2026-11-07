
using UnityEngine;

public class UnitLocomotionAnimator : MonoBehaviour {
	
	[Header("References")]
	[SerializeField] private UnitMotor m_motor;
	[SerializeField] private Animator m_animator;

	[Header("Animation Settings")]
	[SerializeField, Min(0.01f)]
	private float m_animationSmoothTime = 0.3f;

	private const float MinLocomotionThreshold = 0f;
	private const float MaxLocomotionThreshold = 2f;

	private static readonly int SpeedScaleHash = 
		Animator.StringToHash("SpeedScale");

	private float m_smoothedSpeed;
	private float m_smoothVelocity;

	private void Awake() {
		
		if (m_motor == null || m_animator == null) {
			Debug.LogError("Missing component references.", this);
			enabled = false;
			return;
		}

		m_animator.SetFloat(SpeedScaleHash, MinLocomotionThreshold);
	
	}

	private void Update() {
		UpdateLocomotion();
	}

	private void UpdateLocomotion() {
		
		float normalizedSpeed = GetNormalizedSpeed();

		m_smoothedSpeed = Mathf.SmoothDamp(
			m_smoothedSpeed,
			normalizedSpeed,
			ref m_smoothVelocity,
			m_animationSmoothTime
		);

		float blendValue = Mathf.Lerp(
			MinLocomotionThreshold,
			MaxLocomotionThreshold,
			m_smoothedSpeed
		);

		m_animator.SetFloat(SpeedScaleHash, blendValue);
	
	}

	private float GetNormalizedSpeed() {

		if (m_motor.MaxSpeed <= Mathf.Epsilon)
			return 0f;

		return Mathf.Clamp01(
			m_motor.CurrentSpeed / m_motor.MaxSpeed
		);

	}

}
