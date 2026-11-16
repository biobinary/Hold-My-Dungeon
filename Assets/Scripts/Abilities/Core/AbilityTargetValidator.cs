using UnityEngine;

public static class AbilityTargetValidator {

	private const float GroundPointEndpointTolerance = 0.01f;

	public static bool IsSelectionValid(
		AbilityDefinition definition, 
		Unit caster, 
		AbilityTarget selection) {

		if (selection.Caster != caster || definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return false;

		if (rules.Selection != AbilityTargetSelection.SingleUnit && selection.TargetUnit != null)
			return false;

		if (rules.Selection == AbilityTargetSelection.SingleGroundArea ||
			rules.Selection == AbilityTargetSelection.MultiGroundArea)
			return IsGroundAreaSelectionValid(definition, caster, selection);

		if (selection.GroundPoints != null && selection.GroundPoints.Count != 0)
			return false;

		if (rules.Selection == AbilityTargetSelection.SingleUnit) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			if (selection.GridCell != null)
				return false;

			return IsUnitTargetValid(
				definition, 
				caster, 
				selection.TargetUnit
			);
		
		}

		if (rules.Selection == AbilityTargetSelection.SingleGridCell) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			return IsGridCellValid(
				definition, 
				caster, 
				selection.GridCell
			);

		}

		if (rules.Selection == AbilityTargetSelection.Self) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			return IsUnitValid(caster);

		}

		if (rules.Selection == AbilityTargetSelection.MultiWorldTarget) {
			
			if (selection.Targets == null || selection.Targets.Count != rules.TargetCount)
				return false;


			foreach(WorldTarget target in selection.Targets) {

				if (!IsCandidateValid(definition, caster, target))
					return false;

			}

			return true;

		} else if (rules.Selection == AbilityTargetSelection.SingleWorldTarget) {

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

		return false;

	}

	public static bool IsUnitTargetValid(AbilityDefinition definition, Unit caster, Unit target) {

		if (definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null || rules.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		if (!IsUnitValid(caster) || caster.UnitFaction == UnitFaction.None)
			return false;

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

		if (!rules.RequireLineOfSight)
			return true;

		return HasUnitLineOfSight(caster, target, rules.ObstacleLayers);

	}

	public static bool IsGridCellValid(
		AbilityDefinition definition,
		Unit caster,
		GridObject candidate) {

		if (definition == null || candidate == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null || rules.Selection != AbilityTargetSelection.SingleGridCell)
			return false;

		if (!IsUnitValid(caster))
			return false;

		GridSystem grid = caster.GridSystem;
		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			!casterCell.ContainsUnit(caster))
			return false;

		Vector2Int cell = candidate.gridPosition;
		if (!grid.TryGetGridObject(cell, out GridObject activeCell) ||
			!ReferenceEquals(activeCell, candidate))
			return false;

		Vector3 center = grid.GridMap.GridToWorld(cell.x, cell.y);
		if (!IsGridCellInRange(definition, rules, caster, cell, center))
			return false;

		if (rules.RequireEmptyCell) {
			if (candidate.ContainsUnit(caster) || candidate.HasOtherUnit(caster))
				return false;
		}

		if (rules.RequireWalkableCell) {
			UnitMotor motor = caster.UnitMotor;
			if (motor == null || !grid.Query.CanOccupyCell(caster, motor.Controller, cell))
				return false;
		}

		if (!rules.RequireLineOfSight)
			return true;

		int obstacleLayers = rules.ObstacleLayers.value;
		int targetLayers = rules.TargetLayers.value;
		obstacleLayers &= ~targetLayers;

		return HasPointLineOfSight(caster, center, obstacleLayers);

	}

	private static bool IsGridCellInRange(
		AbilityDefinition definition,
		AbilityTargetRules rules,
		Unit caster,
		Vector2Int cell,
		Vector3 center) {

		if (rules.RangeMode == AbilityTargetRangeMode.Adjacent) {
			Vector2Int offset = cell - caster.GridPosition;
			if (offset == Vector2Int.zero)
				return false;

			return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
		}

		if (!IsFinite(definition.Range) || definition.Range < 0f)
			return false;

		return IsWorldTargetInRange(definition, rules, caster, cell, center);
	}

	private static bool HasPointLineOfSight(
		Unit caster,
		Vector3 point,
		LayerMask obstacleLayers,
		float endpointTolerance = 0f) {

		Transform origin = caster.ProjectileOrigin;
		if (origin == null || !origin.gameObject.activeInHierarchy)
			return false;

		Vector3 start = origin.position;
		Vector3 direction = point - start;
		float distance = direction.magnitude;
		if (!IsFinite(distance))
			return false;

		if (distance <= Mathf.Max(Mathf.Epsilon, endpointTolerance))
			return true;

		foreach (RaycastHit hit in Physics.RaycastAll(
			start, direction / distance, distance - endpointTolerance,
			obstacleLayers, QueryTriggerInteraction.Ignore)) {

			Collider obstruction = hit.collider;
			if (obstruction == null || obstruction.transform.IsChildOf(caster.transform))
				continue;

			return false;
		}

		return true;
	}

	private static bool IsGroundAreaSelectionValid(
		AbilityDefinition definition,
		Unit caster,
		AbilityTarget selection) {

		if (!TryGetGroundAreaTargetCount(definition, out int count))
			return false;

		if (selection.GroundPoints == null || selection.GroundPoints.Count != count)
			return false;

		if (selection.GridCell != null)
			return false;

		if (selection.Targets != null && selection.Targets.Count != 0)
			return false;

		foreach (Vector3 point in selection.GroundPoints) {
			if (!IsGroundAreaTargetValid(definition, caster, point))
				return false;
		}

		return true;
	}

	internal static bool TryGetGroundAreaTargetCount(AbilityDefinition definition, out int count) {
		
		count = 0;
		
		if (definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return false;

		if (rules.RangeMode != AbilityTargetRangeMode.GridDistance &&
			rules.RangeMode != AbilityTargetRangeMode.WorldDistance)
			return false;

		if (!IsFinite(definition.Range) || definition.Range < 0f)
			return false;

		if (!IsFinite(definition.ImpactRadius) || definition.ImpactRadius <= 0f)
			return false;

		if (rules.Selection == AbilityTargetSelection.SingleGroundArea) {
			count = 1;
			return true;
		}

		if (rules.Selection != AbilityTargetSelection.MultiGroundArea || rules.TargetCount < 1)
			return false;

		count = rules.TargetCount;
		return true;
	}

	public static bool IsGroundAreaTargetValid(
		AbilityDefinition definition,
		Unit caster,
		Vector3 point) {

		if (!TryGetGroundAreaTargetCount(definition, out _))
			return false;

		if (!IsUnitValid(caster))
			return false;

		GridSystem grid = caster.GridSystem;
		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			casterCell == null || !casterCell.ContainsUnit(caster))
			return false;

		if (!TryGetGroundCell(grid, point, out Vector2Int cell))
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (!IsWorldTargetInRange(definition, rules, caster, cell, point))
			return false;

		if (!rules.RequireLineOfSight)
			return true;

		return HasPointLineOfSight(caster, point, rules.ObstacleLayers, GroundPointEndpointTolerance);
	
	}

	internal static bool TryGetGroundCell(GridSystem grid, Vector3 point, out Vector2Int cell) {

		cell = default;
		if (!IsFinite(point.x) || !IsFinite(point.y) || !IsFinite(point.z))
			return false;

		if (!grid.TryGetGridPosition(point, out cell))
			return false;

		return grid.IsValidGridPosition(cell);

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

		if (!IsWorldTargetInRange(definition, rules, caster, targetPosition, candidate.Position))
			return false;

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

	private static bool IsWorldTargetInRange(
		AbilityDefinition definition,
		AbilityTargetRules rules,
		Unit caster,
		Vector2Int targetCell,
		Vector3 targetPoint) {

		switch (rules.RangeMode) {

			case AbilityTargetRangeMode.GridDistance:
				return Vector2Int.Distance(caster.GridPosition, targetCell) <= Mathf.Max(0f, definition.Range);

			case AbilityTargetRangeMode.WorldDistance:
				return IsWithinWorldRange(caster.transform.position, targetPoint, definition.Range);

			default:
				return false;

		}

	}

	private static bool IsFinite(float value) {
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

	private static bool HasWorldTargetLineOfSight(
		Unit caster, 
		Collider target, 
		Vector3 origin, 
		Vector3 direction, 
		float distance, 
		LayerMask layers
		) {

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

	internal static bool IsRelationValid(AbilityTargetRelation relation, Unit caster, Unit target) =>
		IsRelationValid(relation, caster.UnitFaction, target);

	internal static bool IsRelationValid(AbilityTargetRelation relation, UnitFaction casterFaction, Unit target) {

		if (target.UnitFaction == UnitFaction.None)
			return false;

		switch (relation) {
		
			case AbilityTargetRelation.Enemy:
				return target.UnitFaction != casterFaction;
			
			case AbilityTargetRelation.Ally:
				return target.UnitFaction == casterFaction;
			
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

	private static bool HasUnitLineOfSight(
		Unit caster, Unit target, LayerMask obstacleLayers) {

		Transform targetPoint = target.TargetPoint;

		if (targetPoint == null || !targetPoint.gameObject.activeInHierarchy)
			return false;

		Vector3 destination = targetPoint.position;
		Vector3 origin = caster.transform.position;
		origin.y = destination.y;
		Vector3 direction = destination - origin;
		float distance = direction.magnitude;

		if (!IsFinite(distance) || distance <= Mathf.Epsilon)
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
