using UnityEngine;

public class EnemyDetectionTrigger : MonoBehaviour {

	[SerializeField] private CombatEncounter encounter;

	private void OnTriggerEnter(Collider other) {
	
		Unit unit = other.GetComponentInParent<Unit>();

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive || unit.IsKnockdown)
			return;

		if (unit.UnitFaction != UnitFaction.Player)
			return;

		encounter.Activate(unit);
	
	}

}
