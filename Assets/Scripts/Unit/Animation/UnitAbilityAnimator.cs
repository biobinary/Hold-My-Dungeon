using System;
using UnityEngine;

public class UnitAbilityAnimator : MonoBehaviour {

	[Header("Dependencies")]
	[SerializeField] private Animator m_animator;

	[Header("Animation Settings")]
	[SerializeField] private string m_locomotionState = "Base Layer.Locomotion";
	[SerializeField] private float m_transitionDuration = 0.1f;

	private enum Phase {
		Idle,
		Preparing,
		Casting
	}

	private Phase m_currentPhase = Phase.Idle;

	private Action m_onRelease;
	private Action m_onFinished;
	private Action<bool> m_onInterrupted;

	private bool m_hasReleased;

	public bool IsPreparing => m_currentPhase == Phase.Preparing;
	public bool IsCasting => m_currentPhase == Phase.Casting;

	private void OnDisable() {

		if (IsCasting)
			InterruptCast();
		else
			ClearState();

	}

	public void PlayPrepare(AbilityAnimationData data) {

		bool isAnimatorValid = (
			m_animator != null &&
			m_animator.isActiveAndEnabled &&
			m_animator.runtimeAnimatorController != null
		);

		bool isDataValid = (
			data != null && !string.IsNullOrEmpty(data.PrepareState)
		);

		if (IsCasting || !isActiveAndEnabled || !isAnimatorValid)
			return;

		if (!isDataValid)
			return;

		ClearState();
		m_currentPhase = Phase.Preparing;

		m_animator.CrossFadeInFixedTime(
			data.PrepareState,
			m_transitionDuration,
			0,
			0f
		);

	}

	public bool CanPlayCast(AbilityAnimationData data) {

		bool isAnimatorValid = (
			m_animator != null && 
			m_animator.isActiveAndEnabled &&
			m_animator.runtimeAnimatorController != null
		);

		bool isDataValid = (
			data != null && !string.IsNullOrEmpty(data.CastState)
		);

		if (!isActiveAndEnabled || 
			IsCasting ||
			!isAnimatorValid ||
			!isDataValid)
			return false;

		return m_animator.HasState(0, Animator.StringToHash(data.CastState));

	}

	public bool PlayCast(
		AbilityAnimationData data,
		Action onRelease,
		Action onFinished,
		Action<bool> onInterrupted = null) {

		if (!CanPlayCast(data))
			return false;

		m_onRelease = onRelease;
		m_onFinished = onFinished;
		m_onInterrupted = onInterrupted;

		m_hasReleased = false;
		m_currentPhase = Phase.Casting;

		m_animator.CrossFadeInFixedTime(
			data.CastState,
			m_transitionDuration,
			0,
			0f
		);

		return true;

	}

	public void CancelPrepare() {

		if (!IsPreparing)
			return;

		ReturnToLocomotion();

	}

	public void Anim_Release() {

		if (!IsCasting || m_hasReleased)
			return;

		m_hasReleased = true;
		m_onRelease?.Invoke();

	}

	public void Anim_CastFinished() {

		if (!IsCasting)
			return;

		if (!m_hasReleased) {

			Debug.LogWarning(
				"Cast finished without a release event.",
				this
			);

		}

		Action completed = m_onFinished;
		ReturnToLocomotion();
		completed?.Invoke();

	}

	public void InterruptCast() {
		
		if (!IsCasting)
			return;

		bool released = m_hasReleased;
		Action<bool> interrupted = m_onInterrupted;

		ReturnToLocomotion();

		interrupted?.Invoke(released);

	}

	private void ReturnToLocomotion() {
		
		ClearState();

		if (m_animator == null || !m_animator.isActiveAndEnabled ||
			m_animator.runtimeAnimatorController == null)
			return;

		m_animator.CrossFadeInFixedTime(
			m_locomotionState,
			m_transitionDuration,
			0
		);

	}

	private void ClearState() {
		
		m_currentPhase = Phase.Idle;

		m_onRelease = null;
		m_onFinished = null;
		m_onInterrupted = null;

		m_hasReleased = false;
	
	}

}
