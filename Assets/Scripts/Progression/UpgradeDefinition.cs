using System.Collections.Generic;
using UnityEngine;

public abstract class UpgradeDefinition : ScriptableObject {

	[Header("Progression")]
	[SerializeField, Min(1)] private int m_minimumWave = 1;
	[SerializeField, Min(0)] private int m_maxPickedAmount = 1;

	public int MinimumWave => m_minimumWave;
	public int MaxPickedAmount => m_maxPickedAmount;
	public abstract string Description { get; }

	internal bool CanOffer(IReadOnlyList<Unit> party) {
		
		foreach (Unit unit in party) {
		
			if (IsEligible(unit) && CanApplyTo(unit))
				return true;
		
		}

		return false;
	
	}

	internal void Apply(IReadOnlyList<Unit> party) {

		HashSet<Unit> affectedUnits = new();
		
		foreach (Unit unit in party) {
		
			if (!IsEligible(unit) || !CanApplyTo(unit))
				continue;

			if (affectedUnits.Add(unit))
				ApplyTo(unit);
		
		}

	}

	protected abstract bool CanApplyTo(Unit unit);
	protected abstract void ApplyTo(Unit unit);

	private static bool IsEligible(Unit unit) {

		if (unit == null)
			return false;

		return (
			unit.UnitFaction == UnitFaction.Player && 
			unit.IsAlive
		);

	}

}
