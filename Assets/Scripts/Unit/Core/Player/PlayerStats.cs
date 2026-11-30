using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerStats : MonoBehaviour {

	public int MaxHealthBonus { get; private set; }
	public int MaxActionPointsBonus { get; private set; }

	internal void AddMaxHealthBonus(int amount) {
		MaxHealthBonus += amount;
	}

	internal void AddMaxActionPointsBonus(int amount) {
		MaxActionPointsBonus += amount;
	}

}
