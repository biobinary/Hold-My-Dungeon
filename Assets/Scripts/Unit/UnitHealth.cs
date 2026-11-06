using System;
using UnityEngine;

public class UnitHealth : MonoBehaviour {

	public event Action<int, int> OnChanged;
	public event Action OnDied;
	public event Action OnRecovered;

	[SerializeField, Min(1)] private int m_maxHealth = 30;

	public int Current { get; private set; }
	public int Max => Mathf.Max(1, m_maxHealth);
	public bool IsAlive => Current > 0;

	private void Awake() {
		Current = Max;
	}

	public void TakeDamage(int amount) {
	
		if (amount <= 0 || !IsAlive)
			return;

		Current -= Mathf.Min(amount, Current);
		bool becameDead = Current == 0;

		try {
			OnChanged?.Invoke(Current, Max);
	
		} finally {
		
			if (becameDead)
				OnDied?.Invoke();
		
		}
	
	}

	public void Heal(int amount) {
		
		if (amount <= 0 || !IsAlive || Current == Max)
			return;

		Current += Mathf.Min(amount, Max - Current);
		OnChanged?.Invoke(Current, Max);

	}

	public bool RecoverFromKnockdown(int amount) {

		if (amount <= 0 || IsAlive)
			return false;

		Current = Mathf.Min(amount, Max);

		try {
			OnChanged?.Invoke(Current, Max);

		} finally {
			OnRecovered?.Invoke();

		}

		return true;

	}

}
