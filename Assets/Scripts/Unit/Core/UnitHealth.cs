using System;
using UnityEngine;

public class UnitHealth : MonoBehaviour {

	public event Action<int, int> OnChanged;
	public event Action OnHealthDepleted;
	public event Action OnHealthRestored;

	[SerializeField, Min(1)] private int m_maxHealth = 30;

	public int Current { get; private set; }
	public int Max => Mathf.Max(1, m_maxHealth);
	public bool HasHealth => Current > 0;

	private void Awake() {
		Current = Max;
	}

	public void TakeDamage(int amount) {
	
		if (amount <= 0 || !HasHealth)
			return;

		Current -= Mathf.Min(amount, Current);

		try {
			if (!HasHealth)
				OnHealthDepleted?.Invoke();
	
		} finally {
			OnChanged?.Invoke(Current, Max);
		
		}
	
	}

	public void Heal(int amount) {
		
		if (amount <= 0 || !HasHealth || Current == Max)
			return;

		Current += Mathf.Min(amount, Max - Current);
		OnChanged?.Invoke(Current, Max);
		OnHealthRestored?.Invoke();

	}

}
