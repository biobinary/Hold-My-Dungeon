using UnityEngine;

public class ActionPoints : MonoBehaviour {

	public event System.Action<int, int> OnChanged;

	[SerializeField, Min(1)] private int m_maxAP = 6;

	public int Current { get; private set; }
	public int Max => m_maxAP;

	private void Awake() {
		Current = m_maxAP;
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
