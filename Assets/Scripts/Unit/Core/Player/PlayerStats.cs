using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerStats : MonoBehaviour {

	public int MaxHealthBonus { get; private set; }
	public int MaxActionPointsBonus { get; private set; }
	public int MovementAPCostReductionPercent { get; private set; }
	public int AttackDamageBonusPercent { get; private set; }
	public int SpellShiftSlotBonus { get; private set; }

	internal void AddMaxHealthBonus(int amount) {
		MaxHealthBonus += amount;
	}

	internal void AddMaxActionPointsBonus(int amount) {
		MaxActionPointsBonus += amount;
	}

	internal bool CanAddMovementAPCostReduction(int percent) {
		return percent > 0 && percent < 100 - MovementAPCostReductionPercent;
	}

	internal void AddMovementAPCostReduction(int percent) {
		if (CanAddMovementAPCostReduction(percent))
			MovementAPCostReductionPercent += percent;
	}

	internal bool CanAddAttackDamageBonus(int percent) {
		return percent > 0 && AttackDamageBonusPercent <= int.MaxValue - percent;
	}

	internal void AddAttackDamageBonus(int percent) {
		if (CanAddAttackDamageBonus(percent))
			AttackDamageBonusPercent += percent;
	}

	internal bool CanAddSpellShiftSlots(int amount) {
		return amount > 0 && SpellShiftSlotBonus <= int.MaxValue - amount;
	}

	internal void AddSpellShiftSlots(int amount) {
		if (CanAddSpellShiftSlots(amount))
			SpellShiftSlotBonus += amount;
	}

}
