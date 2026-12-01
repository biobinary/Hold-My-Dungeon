using System.Collections;
using UnityEngine;
using Sisus.Init;

public class ShiftingStone : MonoBehaviour<VFXRuntime> {

	[Header("References")]
	[SerializeField] private Animator m_animator;
	[SerializeField] private GameObject m_wallDustPrefab;

	[Header("SFX")]
	[SerializeField] private string m_stoneShiftSFXID;

	private const string BuryStateName = "Bury";
	private const string RiseStateName = "Rise";
	private const float AnimationTimeout = 5f;

	private static readonly int BuryTrigger =
		Animator.StringToHash("Bury");

	private static readonly int RiseTrigger =
		Animator.StringToHash("Rise");

	public bool HasCompletedBury {
		
		get {
		
			if (m_animator == null || !m_animator.isActiveAndEnabled)
				return false;

			if (m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
				return false;

			AnimatorStateInfo state = m_animator.GetCurrentAnimatorStateInfo(0);
			if (!state.IsName(BuryStateName))
				return false;

			return state.normalizedTime >= 1f;

		}

	}

	private VFXRuntime m_VFXRuntime;

	private VFXHandle m_handle;

	protected override void Init(VFXRuntime runtime) {
		m_VFXRuntime = runtime;
	}

	public IEnumerator PlayRise() {

		if (m_handle != null)
			m_handle.Stop();

		VFXSpawnRequest spawnRequest = new(
			m_wallDustPrefab,
			transform.position,
			Quaternion.identity,
			Vector3.one
		);

		m_handle = m_VFXRuntime.Play(spawnRequest);

		yield return PlayAndWait(
			RiseTrigger,
			RiseStateName
		);

		if(m_handle != null)
			m_handle.Stop();

	}

	public IEnumerator PlayBury() {

		if (m_handle != null)
			m_handle.Stop();

		VFXSpawnRequest spawnRequest = new(
			m_wallDustPrefab,
			transform.position,
			Quaternion.identity,
			Vector3.one
		);

		m_handle = m_VFXRuntime.Play(spawnRequest);

		yield return PlayAndWait(
			BuryTrigger,
			BuryStateName
		);

		if (m_handle != null)
			m_handle.Stop();

	}

	private void PlayStoneShiftSFX() {

		if (string.IsNullOrWhiteSpace(m_stoneShiftSFXID))
			return;

		if (!Service.TryGetFor(this, out AudioManager audioManager))
			return;

		Random.State gameplayRandomState = Random.state;
		try {
			audioManager.PlayAt(m_stoneShiftSFXID, transform.position);
		} finally {
			Random.state = gameplayRandomState;
		}

	}

	private IEnumerator PlayAndWait(
		int triggerHash,
		string stateName
	) {

		if (m_animator == null || !m_animator.isActiveAndEnabled ||
			m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
			yield break;

		m_animator.ResetTrigger(BuryTrigger);
		m_animator.ResetTrigger(RiseTrigger);

		AnimatorStateInfo currentState = m_animator.GetCurrentAnimatorStateInfo(0);
		bool startsNewMotion = !currentState.IsName(stateName);
		if (startsNewMotion)
			m_animator.SetTrigger(triggerHash);

		bool enteredState = false;
		float previousTime = 0f;
		float elapsedWithoutProgress = 0f;

		while (true) {
			
			if (m_animator == null || !m_animator.isActiveAndEnabled ||
				m_animator.runtimeAnimatorController == null || m_animator.layerCount == 0)
				yield break;

			AnimatorStateInfo state = m_animator.GetCurrentAnimatorStateInfo(0);
			
			if (state.IsName(stateName)) {
			
				if (state.normalizedTime >= 1f)
					yield break;

				if (startsNewMotion && !enteredState)
					PlayStoneShiftSFX();

				if (!enteredState || !Mathf.Approximately(state.normalizedTime, previousTime)) {
					enteredState = true;
					previousTime = state.normalizedTime;
					elapsedWithoutProgress = 0f;
				
				} else {
					elapsedWithoutProgress += Time.deltaTime;
				
				}

			} else {
				
				if (enteredState)
					yield break;

				elapsedWithoutProgress += Time.deltaTime;

			}

			if (elapsedWithoutProgress >= AnimationTimeout)
				yield break;

			yield return null;

		}

	}

}
