using Sisus.Init;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UnitImpactFeedback : MonoBehaviour<FloatingHealthNumbersProvider> {

	[SerializeField] private UnitHealth m_health;

	private FloatingHealthNumbersProvider m_floatingHealthNumbers;

	protected override void Init(FloatingHealthNumbersProvider floatingHealthNumbers) {
		m_floatingHealthNumbers = floatingHealthNumbers;
	}

	private void OnEnable() {
		
		if (m_health == null)
			return;

		m_health.OnHealthDeltaApplied += HandleHealthDeltaApplied;

	}

	private void OnDisable() {
		
		if (!ReferenceEquals(m_health, null))
			m_health.OnHealthDeltaApplied -= HandleHealthDeltaApplied;

	}

	private void HandleHealthDeltaApplied(Unit unit, int healthDelta) {
		
		if (m_floatingHealthNumbers != null)
			m_floatingHealthNumbers.Show(unit, healthDelta);

	}

}
