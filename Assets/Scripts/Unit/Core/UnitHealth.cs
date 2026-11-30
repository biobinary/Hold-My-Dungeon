using System;
using UnityEngine;

public class UnitHealth : MonoBehaviour {

	public event Action<int, int> OnChanged;
	public event Action OnHealthDepleted;
	public event Action OnHealthRestored;
	internal event Action<Unit, int> OnHealthDeltaApplied;

	[SerializeField, Min(1)] private int m_maxHealth = 30;
	[SerializeField] private PlayerStats m_playerStats;

	public int Current { get; private set; }
	public bool HasHealth => Current > 0;
	public int Max => Mathf.Max(1, m_maxHealth) +
		(m_playerStats != null ? m_playerStats.MaxHealthBonus : 0);

	private Unit m_unit;

	internal void SetOwner(Unit unit) {
		m_unit = unit;
	}

	private void Awake() {
		Current = Max;
	}

	internal bool CanIncreaseMax(int amount) {
		
		if (m_playerStats == null || amount <= 0)
			return false;

		if (!HasHealth && !CanHeal(amount))
			return false;

		return Max <= int.MaxValue - amount;

	}

	internal void IncreaseMax(int amount) {
		
		if (!CanIncreaseMax(amount))
			return;

		m_playerStats.AddMaxHealthBonus(amount);
		
		if (!HasHealth) {
			Heal(amount);
			return;
		}

		Current += amount;
		OnChanged?.Invoke(Current, Max);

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

	internal bool CanHeal(int amount) {
		
		if (amount <= 0 || Current >= Max)
			return false;

		return (
			HasHealth || 
			(m_unit != null && m_unit.IsKnockdown)
		);
	
	}

	public void Heal(int amount) {
		
		if (!CanHeal(amount))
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
