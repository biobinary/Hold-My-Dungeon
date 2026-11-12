using System.Collections;
using UnityEngine;

public class TeleportationAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public TeleportationAction(
		Unit actor, 
		AbilityDefinition definition, 
		AbilityTarget target) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;

	}

	public bool TryPrepare() =>
		AbilityTargetValidator.IsSelectionValid(
			m_definition, 
			m_actor, 
			m_target
		);

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		Vector2Int targetGridPos = m_target.GridCell.gridPosition;
		GridSystem grid = m_actor.GridSystem;
		
		if(!grid.TryGetWorldPosition(targetGridPos, out Vector3 worldPosition))
			yield break;

		UnitMotor unitMotor = m_actor.UnitMotor;
		if(unitMotor != null) {
			unitMotor.Teleport(worldPosition);
			yield break;
		}


		m_actor.transform.position = worldPosition;
		yield break;

	}

}
