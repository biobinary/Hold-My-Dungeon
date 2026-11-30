using UnityEngine;

[CreateAssetMenu(fileName = "SpellCapacity", menuName = "Combat/Upgrades/Spell Capacity")]
public sealed class SpellShiftSlotUpgradeDefinition : UpgradeDefinition {

	[SerializeField, Min(1)] private int m_amount = 1;

	public override string Description =>
		$"Spell Shift slot count increases by {m_amount} for each living party member.";

	protected override bool CanApplyTo(Unit unit) {

		if (unit.UnitAbilitySet == null)
			return false;

		PlayerStats playerStats = unit.PlayerStats;
		return (
			playerStats != null && 
			playerStats.CanAddSpellShiftSlots(m_amount)
		);

	}

	protected override void ApplyTo(Unit unit) {
		unit.PlayerStats.AddSpellShiftSlots(m_amount);
	}

}
