using System;
using System.Collections;
using UnityEngine;

public class MainMenuCutscene : MonoBehaviour {

	private const int IntroductionLayer = 0;
	private static readonly int k_introductionTrigger = Animator.StringToHash("Introduction");
	private static readonly int k_introductionState = Animator.StringToHash("Base Layer.Introduction");

	[Header("References")]
	[SerializeField] private Animator m_animator;

	private Coroutine m_introductionRoutine;
	private bool m_introductionCompleted;

	public void PlayIntroduction(Action onCompleted) {
		
		if (m_introductionCompleted) {
			onCompleted?.Invoke();
			return;
		}

		if (m_introductionRoutine != null || !isActiveAndEnabled)
			return;

		if (!HasActiveAnimator()) {
			Debug.LogError("Assign an active Animator for the main menu introduction.", this);
			return;
		}

		var currentState = m_animator.GetCurrentAnimatorStateInfo(IntroductionLayer);
		if (currentState.fullPathHash != k_introductionState)
			m_animator.SetTrigger(k_introductionTrigger);

		m_introductionRoutine = StartCoroutine(WaitForIntroduction(onCompleted));
	
	}

	private void OnDisable() {
	
		if (m_introductionRoutine == null)
			return;

		StopCoroutine(m_introductionRoutine);
		m_introductionRoutine = null;
	
	}

	private IEnumerator WaitForIntroduction(Action onCompleted) {
	
		while (true) {
		
			yield return null;

			if (!HasActiveAnimator()) {
				m_introductionRoutine = null;
				yield break;
			}

			if (m_animator.IsInTransition(IntroductionLayer))
				continue;

			var state = m_animator.GetCurrentAnimatorStateInfo(IntroductionLayer);
			if (state.fullPathHash == k_introductionState && state.normalizedTime >= 1f)
				break;
		
		}

		m_introductionRoutine = null;
		m_introductionCompleted = true;
	
		onCompleted?.Invoke();
	
	}

	private bool HasActiveAnimator() {
		
		if (m_animator == null || !m_animator.isActiveAndEnabled)
			return false;

		return (
			m_animator.runtimeAnimatorController != null && 
			m_animator.layerCount > IntroductionLayer
		);
	
	}

}
