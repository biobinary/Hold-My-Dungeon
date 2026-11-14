using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class GroundAreaAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly AbilityVFXController m_abilityVFXController;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public GroundAreaAction(
		Unit actor, 
		AbilityDefinition definition, 
		AbilityTarget target,
		AbilityVFXController abilityVFXController) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_abilityVFXController = abilityVFXController;

	}

	public bool TryPrepare() {

		if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(
			m_definition, 
			out _))
			return false;

		return AbilityTargetValidator.IsSelectionValid(
			m_definition, 
			m_actor, 
			m_target
		);

	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		GridSystem grid = m_actor.GridSystem;
		bool useGridDistance =
			m_definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance;

		float radiusWorld = m_definition.ImpactRadius;
		if (useGridDistance)
			radiusWorld *= grid.GetCellSize();

		UnitVFXAnchors anchors = m_actor.GetComponent<UnitVFXAnchors>();
		AbilityVFXContext casterContext = 
			anchors != null ? anchors.CreateContext() : default;

		foreach (Vector3 point in m_target.GroundPoints) {

			Vector3 center = point;
			
			if (useGridDistance &&
				grid.TryGetGridPosition(point, out Vector2Int cell) &&
				grid.TryGetWorldPosition(cell, out Vector3 cellCenter)) {
			
				center = cellCenter;
			
			}

			if (m_abilityVFXController != null) {

				AbilityVFXContext impactContext = casterContext.WithImpact(
					center, 
					Vector3.up, 
					radiusWorld
				);
				
				m_abilityVFXController.PlayImpact(
					m_definition.VFXProfile, 
					impactContext
				);

			}

		}

	}

}
