using UnityEngine;

public class ActionPoints : MonoBehaviour {

	public event System.Action<int, int> OnChanged;

	[SerializeField, Min(1)] private int m_maxAP = 6;
	[SerializeField] private PlayerStats m_playerStats;

	public int Current { get; private set; }
	public int Max => m_maxAP +
		(m_playerStats != null ? m_playerStats.MaxActionPointsBonus : 0);

	private void Awake() {
		Current = Max;
	}

	internal bool CanIncreaseMax(int amount) {
		
		if (m_playerStats == null || amount <= 0)
			return false;

		return Max <= int.MaxValue - amount;

	}

	internal void IncreaseMax(int amount) {
		
		if (!CanIncreaseMax(amount))
			return;

		m_playerStats.AddMaxActionPointsBonus(amount);
		Current += amount;
		
		OnChanged?.Invoke(Current, Max);

	}

	public bool CanSpend(int amount) {
		return amount >= 0 && Current >= amount;
	}

	public bool TrySpend(int amount) {

		if (!CanSpend(amount))
			return false;

		Current -= amount;
		OnChanged?.Invoke(Current, Max);

		return true;

	}

	public void Refill() {
		Current = Max;
		OnChanged?.Invoke(Current, Max);
	}

}
