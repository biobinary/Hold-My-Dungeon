using UnityEngine;

public static class AbilityTargetValidator {

	public static bool IsSelectionValid(
		AbilityDefinition definition, 
		Unit caster, 
		AbilityTarget selection) {

		if (selection.Caster != caster || definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return false;

		if (rules.Selection == AbilityTargetSelection.Self) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			return IsUnitValid(caster);

		}

		if(rules.Selection == AbilityTargetSelection.MultiWorldTarget) {
			
			if (selection.Targets == null || selection.Targets.Count != rules.TargetCount)
				return false;


			foreach(WorldTarget target in selection.Targets) {

				if (!IsCandidateValid(definition, caster, target))
					return false;

			}

			return true;

		} else if (
			rules.Selection == AbilityTargetSelection.SingleUnit || 
			rules.Selection == AbilityTargetSelection.SingleWorldTarget) {

			if (selection.Targets == null || selection.Targets.Count != 1)
				return false;

			return IsCandidateValid(
				definition, 
				caster, 
				selection.Targets[0]
			);

		} else {
			return false;

		}

	}

	public static bool IsCandidateValid(
		AbilityDefinition definition, Unit caster, WorldTarget candidate) {

		if (definition == null || definition.TargetRules == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules.Selection == AbilityTargetSelection.SingleWorldTarget || 
			rules.Selection == AbilityTargetSelection.MultiWorldTarget )
			return IsWorldTargetValid(definition, rules, caster, candidate);

		if (rules.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		if (!IsUnitValid(caster) || caster.UnitFaction == UnitFaction.None)
			return false;

		Collider collider = candidate.Collider;
		if (!candidate.HasHit || collider == null || !collider.enabled ||
			!collider.gameObject.activeInHierarchy)
			return false;

		Unit target = collider.GetComponentInParent<Unit>();
		if (!IsUnitValid(target) || target == caster)
			return false;

		if (!IsRelationValid(rules.Relation, caster, target))
			return false;

		GridSystem grid = caster.GridSystem;
		if (grid == null || !ReferenceEquals(grid, target.GridSystem))
			return false;

		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			casterCell == null || !casterCell.ContainsUnit(caster))
			return false;

		if (!grid.TryGetGridObject(target.GridPosition, out GridObject targetCell) ||
			targetCell == null || !targetCell.ContainsUnit(target))
			return false;

		if (!IsInRange(definition, rules, caster, target))
			return false;

		if (rules.RequireLineOfSight && !HasLineOfSight(caster, target, collider, rules.ObstacleLayers))
			return false;

		return true;

	}

	private static bool IsWorldTargetValid(
		AbilityDefinition definition, 
		AbilityTargetRules rules, 
		Unit caster, 
		WorldTarget candidate) {

		if (!IsUnitValid(caster))
			return false;

		Transform origin = caster.ProjectileOrigin;
		if (origin == null || !origin.gameObject.activeInHierarchy)
			return false;

		GridSystem grid = caster.GridSystem;
		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			casterCell == null || !casterCell.ContainsUnit(caster))
			return false;

		Collider collider = candidate.Collider;
		if (!candidate.HasHit || collider == null || !collider.enabled || collider.isTrigger)
			return false;

		if (!collider.gameObject.activeInHierarchy || collider.transform.IsChildOf(caster.transform))
			return false;

		if ((rules.TargetLayers.value & (1 << collider.gameObject.layer)) == 0)
			return false;

		if (candidate.Object == null || !candidate.Object.gameObject.activeInHierarchy)
			return false;

		Vector2Int targetPosition;
		Unit target = collider.GetComponentInParent<Unit>();
		if (target != null) {
			
			if (!IsUnitValid(target) || target == caster)
				return false;

			if (!ReferenceEquals(target.GridSystem, grid))
				return false;

			if (rules.Relation != AbilityTargetRelation.Any &&
				!IsRelationValid(rules.Relation, caster, target))
				return false;

			targetPosition = target.GridPosition;
		
		} else if (!grid.TryGetGridPosition(candidate.Position, out targetPosition)) {
			return false;
		
		}

		if (!grid.IsValidGridPosition(targetPosition))
			return false;

		switch (rules.RangeMode) {
		
			case AbilityTargetRangeMode.GridDistance:
				if (Vector2Int.Distance(caster.GridPosition, targetPosition) > Mathf.Max(0f, definition.Range))
					return false;
				break;
			
			case AbilityTargetRangeMode.WorldDistance:
				if (!IsWithinWorldRange(caster.transform.position, candidate.Position, definition.Range))
					return false;
				break;
			
			default:
				return false;
		
		}

		Vector3 direction = candidate.Position - origin.position;
		float distance = direction.magnitude;
		if (!(distance > Mathf.Epsilon) || float.IsInfinity(distance))
			return false;

		if (rules.RequireLineOfSight &&
			!HasWorldTargetLineOfSight(caster, collider, origin.position, direction, distance,
				rules.TargetLayers.value | rules.ObstacleLayers.value))
			return false;

		return true;

	}

	private static bool HasWorldTargetLineOfSight(
		Unit caster, 
		Collider target, 
		Vector3 origin, 
		Vector3 direction, 
		float distance, 
		LayerMask layers) {

		const float endpointTolerance = 0.01f;
		RaycastHit[] hits = Physics.RaycastAll(
			origin, direction / distance, distance + endpointTolerance, layers, QueryTriggerInteraction.Ignore);

		float nearestDistance = float.PositiveInfinity;
		Collider nearestCollider = null;
		
		foreach (RaycastHit hit in hits) {
			Collider collider = hit.collider;
			if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
				continue;

			if (collider.transform.IsChildOf(caster.transform) || hit.distance >= nearestDistance)
				continue;

			nearestCollider = collider;
			nearestDistance = hit.distance;
		}

		return nearestCollider == null || nearestCollider == target;

	}

	private static bool IsUnitValid(Unit unit) {
		return unit != null && unit.isActiveAndEnabled && unit.IsAlive &&
			!unit.IsKnockdown && unit.IsOnGrid;
	}

	private static bool IsRelationValid(AbilityTargetRelation relation, Unit caster, Unit target) {

		if (target.UnitFaction == UnitFaction.None)
			return false;

		switch (relation) {
		
			case AbilityTargetRelation.Enemy:
				return target.UnitFaction != caster.UnitFaction;
			
			case AbilityTargetRelation.Ally:
				return target.UnitFaction == caster.UnitFaction;
			
			case AbilityTargetRelation.Any:
				return true;
			
			default:
				return false;
		
		}

	}

	private static bool IsInRange(
		AbilityDefinition definition, AbilityTargetRules rules, Unit caster, Unit target) {

		if (rules.RangeMode == AbilityTargetRangeMode.WorldDistance)
			return IsWithinWorldRange(caster.transform.position, target.transform.position, definition.Range);

		Vector2Int offset = target.GridPosition - caster.GridPosition;
		if (offset == Vector2Int.zero)
			return false;

		switch (rules.RangeMode) {
			
			case AbilityTargetRangeMode.Adjacent:
				return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
			
			case AbilityTargetRangeMode.GridDistance:
				return Vector2Int.Distance(caster.GridPosition, target.GridPosition) <= Mathf.Max(0f, definition.Range);

			default:
				return false;

		}

	}

	private static bool IsWithinWorldRange(Vector3 origin, Vector3 destination, float range) {
		Vector2 offset = new Vector2(destination.x - origin.x, destination.z - origin.z);
		return offset.magnitude <= Mathf.Max(0f, range);
	}

	private static bool HasLineOfSight(Unit caster, Unit target, Collider collider, LayerMask obstacleLayers) {

		Vector3 destination = collider.bounds.center;
		Vector3 origin = caster.transform.position;
		origin.y = destination.y;
		Vector3 direction = destination - origin;
		float distance = direction.magnitude;

		if (distance <= Mathf.Epsilon)
			return false;

		RaycastHit[] hits = Physics.RaycastAll(
			origin, direction / distance, distance, obstacleLayers, QueryTriggerInteraction.Ignore);

		foreach (RaycastHit hit in hits) {
			Collider obstruction = hit.collider;
			if (obstruction == null || obstruction.transform.IsChildOf(caster.transform))
				continue;

			if (obstruction.transform.IsChildOf(target.transform))
				continue;

			return false;
		}

		return true;

	}

}
