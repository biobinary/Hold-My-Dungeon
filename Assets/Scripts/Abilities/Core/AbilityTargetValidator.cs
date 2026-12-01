using UnityEngine;

public static class AbilityTargetValidator {

	private const float GroundPointEndpointTolerance = 0.01f;

	public static bool IsSelectionValid(
		AbilityDefinition definition, 
		Unit caster, 
		AbilityTarget selection) => IsSelectionValid(definition, caster, selection, null);

	internal static bool IsSelectionValidAfterMove(
		AbilityDefinition definition, 
		Unit caster, 
		AbilityTarget selection, 
		MovementPlan move) {

		return (
			IsMovementProjectionValid(caster, move) && 
			IsSelectionValid(definition, caster, selection, move)
		);

	}

	internal static bool IsMovementProjectionValid(Unit caster, MovementPlan move) {

		if (move == null || !IsUnitValid(caster) || move.Actor != caster)
			return false;

		GridSystem grid = caster.GridSystem;
		if (!ReferenceEquals(move.Map, grid.GridMap) || move.Origin != caster.GridPosition)
			return false;

		if (move.Destination == move.Origin)
			return false;

		if (!grid.TryGetGridObject(move.Origin, out GridObject source) || !source.ContainsUnit(caster))
			return false;

		if (!TryGetGroundCell(grid, move.DestinationPosition, out Vector2Int destinationCell) ||
			destinationCell != move.Destination)
			return false;

		if (!grid.TryGetGridObject(destinationCell, out GridObject destination) || destination.HasOtherUnit(caster))
			return false;

		return true;

	}

	private static bool IsSelectionValid(
		AbilityDefinition definition,
		Unit caster,
		AbilityTarget selection,
		MovementPlan projectedMove) {

		if (selection.Caster != caster || definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null)
			return false;

		if (rules.Selection != AbilityTargetSelection.SingleUnit && selection.TargetUnit != null)
			return false;

		if (rules.Selection == AbilityTargetSelection.SingleGroundArea ||
			rules.Selection == AbilityTargetSelection.MultiGroundArea)
			return IsGroundAreaSelectionValid(definition, caster, selection, projectedMove);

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
				selection.TargetUnit,
				projectedMove
			);
		
		}

		if (rules.Selection == AbilityTargetSelection.SingleGridCell) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			return IsGridCellValid(
				definition, 
				caster, 
				selection.GridCell,
				projectedMove
			);

		}

		if (rules.Selection == AbilityTargetSelection.SelfArea) {
			
			if (selection.Targets != null && selection.Targets.Count != 0)
				return false;

			if (selection.GridCell != null)
				return false;

			return IsUnitValid(caster);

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

				if (!IsWorldTargetValid(definition, rules, caster, target, projectedMove))
					return false;

			}

			return true;

		} else if (rules.Selection == AbilityTargetSelection.SingleWorldTarget) {

			if (selection.Targets == null || selection.Targets.Count != 1)
				return false;

			return IsWorldTargetValid(
				definition, 
				rules,
				caster, 
				selection.Targets[0],
				projectedMove
			);

		} else {
			return false;

		}

	}

	public static bool IsCandidateValid(
		AbilityDefinition definition, 
		Unit caster, 
		WorldTarget candidate) => IsCandidateValid(definition, caster, candidate, null);

	internal static bool IsCandidateValidAfterMove(
		AbilityDefinition definition, 
		Unit caster, 
		WorldTarget candidate, 
		MovementPlan move) {

		return (
			IsMovementProjectionValid(caster, move) && 
			IsCandidateValid(definition, caster, candidate, move)
		);

	}

	private static bool IsCandidateValid(
		AbilityDefinition definition, 
		Unit caster, 
		WorldTarget candidate, 
		MovementPlan projectedMove) {

		if (definition == null || definition.TargetRules == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules.Selection == AbilityTargetSelection.SingleWorldTarget || 
			rules.Selection == AbilityTargetSelection.MultiWorldTarget )
			return IsWorldTargetValid(definition, rules, caster, candidate, projectedMove);

		return false;

	}

	public static bool IsUnitTargetValid(AbilityDefinition definition, Unit caster, Unit target) =>
		IsUnitTargetValid(definition, caster, target, null);

	private static bool IsUnitTargetValid(
		AbilityDefinition definition,
		Unit caster,
		Unit target,
		MovementPlan projectedMove) {

		if (definition == null)
			return false;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules == null || rules.Selection != AbilityTargetSelection.SingleUnit)
			return false;

		if (!IsUnitValid(caster) || caster.UnitFaction == UnitFaction.None)
			return false;

		if (!IsUnitValid(target, rules.RequireKnockdown) || target == caster)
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

		if (!IsInRange(definition, rules, caster, target, projectedMove))
			return false;

		if (!rules.RequireLineOfSight)
			return true;

		return HasUnitLineOfSight(caster, target, rules.ObstacleLayers, projectedMove);

	}

	public static bool IsGridCellValid(
		AbilityDefinition definition,
		Unit caster,
		GridObject candidate) => IsGridCellValid(definition, caster, candidate, null);

	private static bool IsGridCellValid(
		AbilityDefinition definition,
		Unit caster,
		GridObject candidate,
		MovementPlan projectedMove) {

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
		if (!IsGridCellInRange(definition, rules, caster, cell, center, projectedMove))
			return false;

		if (rules.RequireEmptyCell) {
			bool containsCaster = projectedMove == null
				? candidate.ContainsUnit(caster)
				: cell == projectedMove.Destination;
			if (containsCaster || candidate.HasOtherUnit(caster))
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

		return HasPointLineOfSight(caster, center, obstacleLayers, projectedMove);

	}

	private static bool IsGridCellInRange(
		AbilityDefinition definition,
		AbilityTargetRules rules,
		Unit caster,
		Vector2Int cell,
		Vector3 center,
		MovementPlan projectedMove) {

		if (rules.RangeMode == AbilityTargetRangeMode.Adjacent) {
			Vector2Int offset = cell - (projectedMove?.Destination ?? caster.GridPosition);
			if (offset == Vector2Int.zero)
				return false;

			return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
		}

		if (!IsFinite(definition.Range) || definition.Range < 0f)
			return false;

		return IsWorldTargetInRange(definition, rules, caster, cell, center, projectedMove);
	}

	private static bool HasPointLineOfSight(
		Unit caster,
		Vector3 point,
		LayerMask obstacleLayers,
		MovementPlan projectedMove,
		float endpointTolerance = 0f) {

		if (!TryGetProjectileOrigin(caster, projectedMove, out Vector3 start))
			return false;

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
		AbilityTarget selection,
		MovementPlan projectedMove) {

		if (!TryGetGroundAreaTargetCount(definition, out int count))
			return false;

		if (selection.GroundPoints == null || selection.GroundPoints.Count != count)
			return false;

		if (selection.GridCell != null)
			return false;

		if (selection.Targets != null && selection.Targets.Count != 0)
			return false;

		foreach (Vector3 point in selection.GroundPoints) {
			if (!IsGroundAreaTargetValid(definition, caster, point, projectedMove))
				return false;
		}

		return true;
	}

	internal static bool TryGetGroundAreaTargetCount(
		AbilityDefinition definition, out int count) {
		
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
		Vector3 point) => IsGroundAreaTargetValid(definition, caster, point, null);

	internal static bool IsGroundAreaTargetValidAfterMove(
		AbilityDefinition definition, Unit caster, Vector3 point, MovementPlan move) {

		return (
			IsMovementProjectionValid(caster, move) && 
			IsGroundAreaTargetValid(definition, caster, point, move)
		);

	}

	private static bool IsGroundAreaTargetValid(
		AbilityDefinition definition,
		Unit caster,
		Vector3 point,
		MovementPlan projectedMove) {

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
		if (!IsWorldTargetInRange(definition, rules, caster, cell, point, projectedMove))
			return false;

		if (!rules.RequireLineOfSight)
			return true;

		return HasPointLineOfSight(caster, point, rules.ObstacleLayers, projectedMove, GroundPointEndpointTolerance);
	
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
		WorldTarget candidate,
		MovementPlan projectedMove) =>
		GetWorldTargetRejection(definition, rules, caster, candidate, projectedMove, out _) == null;

	private static string GetWorldTargetRejection(
		AbilityDefinition definition, AbilityTargetRules rules, Unit caster,
		WorldTarget candidate, MovementPlan projectedMove, out Collider blocker) {

		blocker = null;
		if (!IsUnitValid(caster))
			return "Caster unavailable (inactive, dead, knocked down, or off grid)";

		if (!TryGetProjectileOrigin(caster, projectedMove, out Vector3 origin))
			return "Projectile origin missing or inactive";

		GridSystem grid = caster.GridSystem;
		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			casterCell == null || !casterCell.ContainsUnit(caster))
			return "Caster missing from its grid cell";

		Collider collider = candidate.Collider;
		if (!candidate.HasHit || collider == null)
			return "Target hit or collider missing";

		if (!collider.enabled || !collider.gameObject.activeInHierarchy)
			return "Target collider disabled or inactive";

		if (collider.isTrigger)
			return "Target collider is a trigger";

		if (collider.transform.IsChildOf(caster.transform))
			return "Target collider belongs to caster";

		if ((rules.TargetLayers.value & (1 << collider.gameObject.layer)) == 0)
			return "Target layer excluded";

		if (candidate.Object == null || !candidate.Object.gameObject.activeInHierarchy)
			return "Target object missing or inactive";

		Vector2Int targetPosition;
		Unit target = collider.GetComponentInParent<Unit>();
		if (target != null) {
			
			if (!IsUnitValid(target))
				return "Target unit unavailable (inactive, dead, knocked down, or off grid)";

			if (target == caster)
				return "Target unit is caster";

			if (!ReferenceEquals(target.GridSystem, grid))
				return "Target belongs to a different grid";

			if (rules.Relation != AbilityTargetRelation.Any &&
				!IsRelationValid(rules.Relation, caster, target))
				return "Target faction relation rejected";

			targetPosition = target.GridPosition;
		
		} else if (!grid.TryGetGridPosition(candidate.Position, out targetPosition)) {
			return "Target point has no grid position";
		
		}

		if (!grid.IsValidGridPosition(targetPosition))
			return "Target cell outside grid";

		if (!IsWorldTargetInRange(definition, rules, caster, targetPosition, candidate.Position, projectedMove))
			return "Range check failed";

		return GetProjectilePathRejection(caster, rules, candidate, origin, out blocker);

	}

	internal static bool AreProjectilePathsClearAfterFacing(
		Unit caster, AbilityTargetRules rules, WorldTarget[] targets, MovementPlan projectedMove) {

		if (targets.Length == 0 || !TryGetProjectileOrigin(caster, projectedMove, out Vector3 origin))
			return false;

		UnitMotor motor = caster.UnitMotor;
		if (motor == null || motor.Controller == null || motor.IsFollowingPath)
			return true;

		Transform pivot = motor.Controller.transform;
		if (!caster.ProjectileOrigin.IsChildOf(pivot))
			return true;

		Vector3 offset = caster.ProjectileOrigin.position - pivot.position;
		Vector3 pivotPosition = origin - offset;
		Vector3 facing = targets[targets.Length - 1].Position - pivotPosition;
		facing.y = 0f;
		if (facing.sqrMagnitude < 0.0001f)
			return true;

		Quaternion rotation = Quaternion.LookRotation(facing, Vector3.up);
		Vector3 releaseOrigin = pivotPosition + rotation * (Quaternion.Inverse(pivot.rotation) * offset);
		if (releaseOrigin.Equals(origin))
			return true;

		for (int i = 0; i < targets.Length; i++) {
			WorldTarget target = targets[i];
			if (i > 0 && target.Collider == targets[i - 1].Collider && target.Position.Equals(targets[i - 1].Position))
				continue;

			if (GetProjectilePathRejection(caster, rules, target, releaseOrigin, out _) != null)
				return false;
		}

		return true;
	}

	private static string GetProjectilePathRejection(
		Unit caster, AbilityTargetRules rules, WorldTarget candidate, Vector3 origin, out Collider blocker) {

		blocker = null;
		Vector3 direction = candidate.Position - origin;
		float distance = direction.magnitude;
		if (!(distance > Mathf.Epsilon) || float.IsInfinity(distance))
			return "Invalid distance from projectile origin";

		if (rules.RequireLineOfSight) {
			blocker = FindWorldTargetBlocker(caster, candidate.Collider, origin, direction, distance,
				rules.TargetLayers.value | rules.ObstacleLayers.value);
			if (blocker != null)
				return "Line of sight blocked";
		}

		return null;

	}

	private static bool IsWorldTargetInRange(
		AbilityDefinition definition,
		AbilityTargetRules rules,
		Unit caster,
		Vector2Int targetCell,
		Vector3 targetPoint,
		MovementPlan projectedMove) {

		switch (rules.RangeMode) {

			case AbilityTargetRangeMode.GridDistance:
				Vector2Int castCell = projectedMove?.Destination ?? caster.GridPosition;
				return Vector2Int.Distance(castCell, targetCell) <= Mathf.Max(0f, definition.Range);

			case AbilityTargetRangeMode.WorldDistance:
				return IsWithinWorldRange(GetCastPosition(caster, projectedMove), targetPoint, definition.Range);

			default:
				return false;

		}

	}

	private static bool IsFinite(float value) {
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

	private static Collider FindWorldTargetBlocker(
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

		if (nearestCollider == null || nearestCollider == target)
			return null;

		Unit targetUnit = target.GetComponentInParent<Unit>();
		if (targetUnit != null && nearestCollider.GetComponentInParent<Unit>() == targetUnit)
			return null;

		return nearestCollider;

	}

	private static bool IsUnitValid(Unit unit, bool requireKnockdown = false) {
		
		if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive)
			return false;

		return unit.IsKnockdown == requireKnockdown && unit.IsOnGrid;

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
		AbilityDefinition definition,
		AbilityTargetRules rules,
		Unit caster,
		Unit target,
		MovementPlan projectedMove) {

		if (rules.RangeMode == AbilityTargetRangeMode.WorldDistance)
			return IsWithinWorldRange(GetCastPosition(caster, projectedMove), target.transform.position, definition.Range);

		Vector2Int castCell = projectedMove?.Destination ?? caster.GridPosition;
		Vector2Int offset = target.GridPosition - castCell;
		if (offset == Vector2Int.zero)
			return false;

		switch (rules.RangeMode) {
			
			case AbilityTargetRangeMode.Adjacent:
				return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
			
			case AbilityTargetRangeMode.GridDistance:
				return Vector2Int.Distance(castCell, target.GridPosition) <= Mathf.Max(0f, definition.Range);

			default:
				return false;

		}

	}

	private static Vector3 GetCastPosition(Unit caster, MovementPlan projectedMove) =>
		projectedMove?.DestinationPosition ?? caster.transform.position;

	private static bool TryGetProjectileOrigin(Unit caster, MovementPlan projectedMove, out Vector3 position) {

		position = default;

		Transform origin = caster.ProjectileOrigin;
		if (origin == null || !origin.gameObject.activeInHierarchy)
			return false;

		position = origin.position;

		if (projectedMove != null)
			position += projectedMove.DestinationPosition - caster.transform.position;

		return true;

	}

	private static bool IsWithinWorldRange(Vector3 origin, Vector3 destination, float range) {
		Vector2 offset = new Vector2(destination.x - origin.x, destination.z - origin.z);
		return offset.magnitude <= Mathf.Max(0f, range);
	}

	private static bool HasUnitLineOfSight(
		Unit caster,
		Unit target,
		LayerMask obstacleLayers,
		MovementPlan projectedMove) {

		Transform targetPoint = target.TargetPoint;

		if (targetPoint == null || !targetPoint.gameObject.activeInHierarchy)
			return false;

		Vector3 destination = targetPoint.position;
		Vector3 origin = GetCastPosition(caster, projectedMove);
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
