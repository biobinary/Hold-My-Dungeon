using System;
using UnityEngine;

public class UnitHealth : MonoBehaviour {

	public event Action<int, int> OnChanged;
	public event Action OnHealthDepleted;
	public event Action OnHealthRestored;
	internal event Action<Unit, int> OnHealthDeltaApplied;

	[SerializeField, Min(1)] private int m_maxHealth = 30;

	public int Current { get; private set; }
	public int Max => Mathf.Max(1, m_maxHealth);
	public bool HasHealth => Current > 0;

	private Unit m_unit;

	internal void SetOwner(Unit unit) {
		m_unit = unit;
	}

	private void Awake() {
		Current = Max;
	}

	public void TakeDamage(int amount) {
	
		if (amount <= 0 || !HasHealth)
			return;

		int appliedDamage = Mathf.Min(amount, Current);
		Current -= appliedDamage;

		try {
			if (!HasHealth)
				OnHealthDepleted?.Invoke();
	
		} finally {
			OnChanged?.Invoke(Current, Max);
		
		}

		OnHealthDeltaApplied?.Invoke(m_unit, -appliedDamage);
	
	}

	public void Heal(int amount) {
		
		if (amount <= 0 || Current >= Max)
			return;

		if (!HasHealth && (m_unit == null || !m_unit.IsKnockdown))
			return;

		int appliedHealing = Mathf.Min(amount, Max - Current);
		Current += appliedHealing;

		try {
			OnChanged?.Invoke(Current, Max);
		
		} finally {
			OnHealthRestored?.Invoke();
		
		}

		OnHealthDeltaApplied?.Invoke(m_unit, appliedHealing);

	}

}
