using System;
using System.Collections.Generic;
using UnityEngine;
using static EnemyAbilityEffectEstimator;

internal readonly struct EnemyCastCandidate {

	internal AbilityInstance Ability { get; }
	internal AbilityTarget Selection { get; }
	internal EnemyAbilityEstimate Estimate { get; }
	internal int APCost => Ability.Definition.APCost;

	internal EnemyCastCandidate(AbilityInstance ability, AbilityTarget selection, EnemyAbilityEstimate estimate) {

		Ability = ability;
		Selection = selection;
		Estimate = estimate;

	}

}

internal sealed class EnemyCandidateGenerator {

	private const int MaxTargetChecks = 12;
	private const int MaxLegalSelections = 4;
	private const int MaxProjectileAimChecksPerUnit = 4;
	private const int MaxGroundAnchorUnits = 6;

	private readonly CombatManager m_combatManager;
	private readonly EnemyAbilityEffectEstimator m_effectEstimator = new();
	private readonly List<Unit> m_participants = new();
	private readonly List<Unit> m_enemyParticipants = new();
	private readonly List<(AbilityInstance Ability, AbilityEffects Effects)> m_readyAbilities = new();
	private readonly Dictionary<Unit, List<Collider>> m_aimColliders = new();
	private readonly List<GridObject> m_gridTargets = new();
	private readonly List<WorldTarget> m_worldTargets = new();
	private readonly List<Vector3> m_groundPoints = new();
	private readonly HashSet<Vector2> m_groundSamples = new();

	private Unit m_actor;
	private int m_availableAP;
	private int m_remainingTargetChecks;

	internal IReadOnlyList<Unit> Participants => m_participants;
	internal int MinimumCastCost { get; private set; } = int.MaxValue;
	internal bool HasReadyHealingAbility { get; private set; }

	internal EnemyCandidateGenerator(CombatManager combatManager) {

		m_combatManager = combatManager ?? throw new ArgumentNullException(nameof(combatManager));

	}

	internal bool BeginDecision(Unit actor) {

		m_actor = null;

		m_participants.Clear();
		m_readyAbilities.Clear();
		m_aimColliders.Clear();

		MinimumCastCost = int.MaxValue;
		HasReadyHealingAbility = false;

		if (!m_combatManager.IsInCombat || !m_combatManager.CanAct(actor))
			return false;

		if (!actor.IsOnGrid || actor.ActionPoints == null)
			return false;

		m_actor = actor;
		m_availableAP = actor.ActionPoints.Current;

		CollectParticipants(actor);

		Vector2Int origin = actor.GridPosition;
		m_participants.Sort(
			(left, right) => 
				CompareParticipants(
					actor, 
					origin, 
					left, 
					right, 
					preferAllies: false
				)
		);

		CollectReadyAbilities(actor);

		return true;

	}

	private void CollectReadyAbilities(Unit actor) {

		UnitAbilityAnimator animator = actor.UnitAbilityAnimator;

		if (animator == null || actor.UnitAbilitySet == null)
			return;

		IReadOnlyList<AbilityInstance> loadout = actor.UnitAbilitySet.Abilities;

		foreach (AbilityInstance ability in loadout) {

			if (ability == null || !ability.IsReady)
				continue;

			AbilityDefinition definition = ability.Definition;

			if (definition == null || !actor.ActionPoints.CanSpend(definition.APCost))
				continue;

			if (!TryReadEffects(definition, out AbilityEffects effects))
				continue;

			if (!definition.TargetRules.IsConfigured || 
				!animator.CanPlayCast(definition.AnimationData))
				continue;

			m_readyAbilities.Add((ability, effects));

			MinimumCastCost = Mathf.Min(MinimumCastCost, definition.APCost);
			HasReadyHealingAbility |= effects.HealAmount > 0;

		}

	}

	internal void Collect(MovementPlan projectedMove, List<EnemyCastCandidate> results) {

		results.Clear();

		int castBudget = m_availableAP - (projectedMove?.APCost ?? 0);

		if (m_actor == null || castBudget < MinimumCastCost)
			return;

		if (projectedMove != null && 
			!AbilityTargetValidator.IsMovementProjectionValid(m_actor, projectedMove))
			return;

		Vector2Int origin = projectedMove?.Destination ?? m_actor.GridPosition;

		foreach ((AbilityInstance Ability, AbilityEffects Effects) ready in 
			m_readyAbilities) {

			AbilityDefinition definition = ready.Ability.Definition;

			if (definition.APCost > castBudget)
				continue;

			bool preferAllies = (
				definition.TargetRules.Relation == AbilityTargetRelation.Ally ||
				ready.Effects.HealAmount > ready.Effects.BaseDamage
			);

			m_participants.Sort(
				(left, right) => 
					CompareParticipants(
						m_actor, 
						origin, 
						left, 
						right, 
						preferAllies
					)
			);

			m_remainingTargetChecks = MaxTargetChecks;

			int legalCount = 0;

			foreach (AbilityTarget selection in 
				GetLegalSelections(m_actor, definition, projectedMove)) {

				EnemyAbilityEstimate estimate = m_effectEstimator.Estimate(
					definition, 
					selection, 
					ready.Effects, 
					m_participants, 
					projectedMove
				);
				
				results.Add(new EnemyCastCandidate(ready.Ability, selection, estimate));
				
				legalCount++;
				if (legalCount == MaxLegalSelections)
					break;

			}

		}

	}

	private void CollectParticipants(Unit actor) {

		m_combatManager.CopyParticipants(UnitFaction.Player, m_participants);
		m_combatManager.CopyParticipants(UnitFaction.Enemy, m_enemyParticipants);

		m_participants.AddRange(m_enemyParticipants);
		m_participants.RemoveAll(
			unit => !IsAvailableParticipant(actor, unit)
		);

	}

	private static bool IsAvailableParticipant(Unit actor, Unit unit) {

		if (unit == null || !unit.isActiveAndEnabled || !unit.IsOnGrid)
			return false;

		return unit.IsAlive && !unit.IsKnockdown && ReferenceEquals(unit.GridSystem, actor.GridSystem);

	}

	private static int CompareParticipants(
		Unit actor, Vector2Int origin, Unit left, Unit right, bool preferAllies) {

		bool leftPreferred = (left.UnitFaction == actor.UnitFaction) == preferAllies;
		bool rightPreferred = (right.UnitFaction == actor.UnitFaction) == preferAllies;

		int priority = rightPreferred.CompareTo(leftPreferred);

		if (priority != 0)
			return priority;

		if (preferAllies && leftPreferred) {

			int leftMissing = left.UnitHealth.Max - left.UnitHealth.Current;
			int rightMissing = right.UnitHealth.Max - right.UnitHealth.Current;
			int missingHealth = rightMissing.CompareTo(leftMissing);

			if (missingHealth != 0)
				return missingHealth;

		}

		Vector2Int leftCell = left == actor ? origin : left.GridPosition;
		Vector2Int rightCell = right == actor ? origin : right.GridPosition;

		int distance = (leftCell - origin).sqrMagnitude.CompareTo((rightCell - origin).sqrMagnitude);

		if (distance != 0)
			return distance;

		int x = leftCell.x.CompareTo(rightCell.x);

		if (x != 0)
			return x;

		int z = leftCell.y.CompareTo(rightCell.y);

		return z != 0 ? z : left.GetEntityId().CompareTo(right.GetEntityId());

	}

	private IEnumerable<AbilityTarget> GetLegalSelections(
		Unit actor, AbilityDefinition definition, MovementPlan projectedMove) {

		AbilityTargetRules rules = definition.TargetRules;

		switch (rules.Selection) {

			case AbilityTargetSelection.SingleUnit:
				
				foreach (Unit unit in m_participants) {

					if (m_remainingTargetChecks == 0)
						break;

					if (unit == actor || 
						!AbilityTargetValidator.IsRelationValid(rules.Relation, actor, unit))
						continue;

					AbilityTarget selection = new AbilityTarget { 
						Caster = actor, 
						TargetUnit = unit 
					};

					if (CheckSelection(definition, actor, selection, projectedMove))
						yield return selection;

				}

				break;

			case AbilityTargetSelection.Self:
			case AbilityTargetSelection.SelfArea:
				
				AbilityTarget self = new AbilityTarget { 
					Caster = actor 
				};

				if (CheckSelection(definition, actor, self, projectedMove))
					yield return self;
				
				break;

			case AbilityTargetSelection.SingleWorldTarget:
			case AbilityTargetSelection.MultiWorldTarget:
				
				int projectileCount = rules.Selection == AbilityTargetSelection.SingleWorldTarget ? 1 : rules.TargetCount;
				if (projectileCount < 1)
					break;

				CollectWorldTargets(actor, definition, projectedMove);

				foreach (WorldTarget[] targets in BuildTargetSets(m_worldTargets, projectileCount)) {
					if (!AbilityTargetValidator.AreProjectilePathsClearAfterFacing(actor, rules, targets, projectedMove))
						continue;
					
					AbilityTarget worldTarget = new AbilityTarget { 
						Caster = actor, 
						Targets = targets 
					};

					yield return worldTarget;

				}

				break;

			case AbilityTargetSelection.SingleGroundArea:
			case AbilityTargetSelection.MultiGroundArea:
				
				if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(definition, out int centerCount))
					break;

				CollectGroundPoints(actor, definition, projectedMove);

				foreach (Vector3[] centers in BuildTargetSets(m_groundPoints, centerCount)) {

					AbilityTarget groundTarget = new AbilityTarget {
						Caster = actor,
						GroundPoints = centers
					};

					yield return groundTarget;

				}
				
				break;

			case AbilityTargetSelection.SingleGridCell:
				
				CollectGridTargets(actor, definition, projectedMove);

				foreach (GridObject cell in m_gridTargets) {

					if (m_remainingTargetChecks == 0)
						break;

					AbilityTarget selection = new AbilityTarget { 
						Caster = actor, 
						GridCell = cell 
					};

					if (CheckSelection(definition, actor, selection, projectedMove))
						yield return selection;

				}

				break;

		}
	}

	private bool CheckSelection(
		AbilityDefinition definition, 
		Unit actor, 
		AbilityTarget selection, 
		MovementPlan projectedMove) {

		if (!TryUseTargetCheck())
			return false;

		return projectedMove == null
			? AbilityTargetValidator.IsSelectionValid(definition, actor, selection)
			: AbilityTargetValidator.IsSelectionValidAfterMove(definition, actor, selection, projectedMove);

	}

	private bool TryUseTargetCheck() {

		if (m_remainingTargetChecks == 0)
			return false;

		m_remainingTargetChecks--;
		return true;

	}

	private void CollectWorldTargets(
		Unit actor, 
		AbilityDefinition definition, 
		MovementPlan projectedMove) {

		m_worldTargets.Clear();

		foreach (Unit unit in m_participants) {

			if (m_remainingTargetChecks == 0 || m_worldTargets.Count == MaxLegalSelections)
				break;

			if (unit == actor || 
				!AbilityTargetValidator.IsRelationValid(definition.TargetRules.Relation, actor, unit))
				continue;

			if (TryFindWorldTarget(actor, unit, definition, projectedMove, out WorldTarget target))
				m_worldTargets.Add(target);

		}

	}

	private bool TryFindWorldTarget(
		Unit actor, 
		Unit unit, 
		AbilityDefinition definition, 
		MovementPlan projectedMove, 
		out WorldTarget target) {

		target = default;
		
		int layers = definition.TargetRules.TargetLayers.value;
		int checkedColliders = 0;

		foreach (Collider collider in GetAimColliders(unit)) {

			if ((layers & (1 << collider.gameObject.layer)) == 0)
				continue;

			if (checkedColliders == MaxProjectileAimChecksPerUnit || !TryUseTargetCheck())
				break;

			checkedColliders++;
			WorldTarget candidate = new(collider, collider.bounds.center, unit.transform);
			bool valid = projectedMove == null
				? AbilityTargetValidator.IsCandidateValid(definition, actor, candidate)
				: AbilityTargetValidator.IsCandidateValidAfterMove(definition, actor, candidate, projectedMove);

			if (!valid)
				continue;

			target = candidate;

			return true;

		}

		return false;

	}

	private List<Collider> GetAimColliders(Unit unit) {

		if (m_aimColliders.TryGetValue(unit, out List<Collider> colliders))
			return colliders;

		colliders = new List<Collider>();
		unit.GetComponentsInChildren(false, colliders);
		colliders.RemoveAll(
			collider => !IsAimCollider(collider, unit)
		);

		Transform targetPoint = unit.TargetPoint;
		
		bool hasAimPoint = (
			targetPoint != null && 
			targetPoint.gameObject.activeInHierarchy
		);
		
		Vector3 aimPoint = hasAimPoint ? targetPoint.position : unit.transform.position;
		
		colliders.Sort(
			(left, right) => 
				CompareAimColliders(
					left, 
					right, 
					aimPoint
				)
		);
		
		m_aimColliders.Add(unit, colliders);

		return colliders;

	}

	private static bool IsAimCollider(Collider collider, Unit unit) {

		if (collider == null || !collider.enabled || collider.isTrigger)
			return false;

		return collider.GetComponentInParent<Unit>() == unit;

	}

	private static int CompareAimColliders(Collider left, Collider right, Vector3 aimPoint) {

		float leftDistance = (left.bounds.center - aimPoint).sqrMagnitude;
		float rightDistance = (right.bounds.center - aimPoint).sqrMagnitude;

		int distance = leftDistance.CompareTo(rightDistance);

		return distance != 0 ? distance : left.GetEntityId().CompareTo(right.GetEntityId());

	}

	private void CollectGroundPoints(
		Unit actor, AbilityDefinition definition, MovementPlan projectedMove) {

		m_groundPoints.Clear();
		m_groundSamples.Clear();
		
		int count = Mathf.Min(MaxGroundAnchorUnits, m_participants.Count);
		bool useGridDistance = definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance;
		float maxDistance = definition.ImpactRadius * 2f;

		for (int i = 0; i < count; i++) {

			if (m_groundPoints.Count == MaxLegalSelections || m_remainingTargetChecks == 0)
				break;

			Unit anchor = m_participants[i];
			Vector3 position = GetProjectedPosition(anchor, projectedMove);
			Unit neighbor = null;
			float nearestDistance = maxDistance * maxDistance;

			for (int j = i + 1; j < count; j++) {

				Unit other = m_participants[j];
				float distance = GetGroundAnchorDistance(
					anchor, 
					other, 
					useGridDistance, 
					projectedMove
				);

				if (distance > nearestDistance)
					continue;

				nearestDistance = distance;
				neighbor = other;

			}

			if (neighbor != null) {

				Vector3 midpoint = (position + GetProjectedPosition(neighbor, projectedMove)) * 0.5f;
				TryAddGroundPoint(actor, definition, midpoint, projectedMove);

			}

			if (m_groundPoints.Count < MaxLegalSelections)
				TryAddGroundPoint(actor, definition, position, projectedMove);

		}

	}

	private static float GetGroundAnchorDistance(
		Unit from, Unit to, bool useGridDistance, MovementPlan projectedMove) {

		if (useGridDistance)
			return (GetProjectedCell(from, projectedMove) - GetProjectedCell(to, projectedMove)).sqrMagnitude;

		Vector3 offset = GetProjectedPosition(from, projectedMove) - GetProjectedPosition(to, projectedMove);
		offset.y = 0f;

		return offset.sqrMagnitude;

	}

	private static Vector2Int GetProjectedCell(Unit unit, MovementPlan projectedMove) =>
		projectedMove != null && projectedMove.Actor == unit ? projectedMove.Destination : unit.GridPosition;

	private static Vector3 GetProjectedPosition(Unit unit, MovementPlan projectedMove) =>
		projectedMove != null && projectedMove.Actor == unit ? projectedMove.DestinationPosition : unit.transform.position;

	private void TryAddGroundPoint(Unit actor, AbilityDefinition definition, Vector3 sample, MovementPlan projectedMove) {

		GridSystem grid = actor.GridSystem;

		if (!AbilityTargetValidator.TryGetGroundCell(grid, sample, out Vector2Int cell))
			return;

		if (!grid.TryGetWorldPosition(cell, out Vector3 center))
			return;

		AbilityTargetRules rules = definition.TargetRules;

		if (rules.RangeMode == AbilityTargetRangeMode.GridDistance)
			sample = center;

		if (!m_groundSamples.Add(new Vector2(sample.x, sample.z)) || !TryUseTargetCheck())
			return;

		float height = Mathf.Max(1f, grid.GetCellSize());
		Vector3 origin = new(sample.x, center.y + height, sample.z);

		if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, height * 2f,
				rules.TargetLayers, QueryTriggerInteraction.Ignore))
			return;

		if (hit.collider == null || hit.collider.GetComponentInParent<Unit>() != null)
			return;

		bool valid = projectedMove == null
			? AbilityTargetValidator.IsGroundAreaTargetValid(definition, actor, hit.point)
			: AbilityTargetValidator.IsGroundAreaTargetValidAfterMove(definition, actor, hit.point, projectedMove);

		if (valid)
			m_groundPoints.Add(hit.point);

	}

	private void CollectGridTargets(
		Unit actor, AbilityDefinition definition, MovementPlan projectedMove) {

		m_gridTargets.Clear();
		
		GridSystem grid = actor.GridSystem;
		
		Vector2Int origin = GetProjectedCell(actor, projectedMove);
		Vector3 originPosition = GetProjectedPosition(actor, projectedMove);
		
		AbilityTargetRules rules = definition.TargetRules;
		
		int width = grid.GetWidth();
		int height = grid.GetHeight();

		for (int x = 0; x < width; x++) {

			for (int z = 0; z < height; z++) {

				Vector2Int position = new(x, z);

				if (position == origin || !grid.TryGetGridObject(position, out GridObject cell))
					continue;

				if (rules.RequireEmptyCell && cell.HasOtherUnit(actor))
					continue;

				if (IsWithinGridTargetRange(grid, definition, origin, originPosition, position))
					m_gridTargets.Add(cell);

			}

		}

		Unit opponent = m_participants.Find(
			unit => unit.UnitFaction != actor.UnitFaction);

		Unit woundedAlly = m_participants.Find(unit => {

			bool isNotSelf = unit != actor;
			bool isAlly = unit.UnitFaction == actor.UnitFaction;
			bool isWounded = unit.UnitHealth.Current < unit.UnitHealth.Max;

			return isNotSelf && isAlly && isWounded;

		});

		Vector2Int attack = opponent != null ? 
			opponent.GridPosition : origin;
		
		Vector2Int support = woundedAlly != null ? 
			woundedAlly.GridPosition : origin;
		
		Vector2Int retreat = origin + (origin - attack);
		
		m_gridTargets.Sort(
			(left, right) => 
				CompareGridTargets(
					left, 
					right, 
					origin, 
					attack, 
					support, 
					retreat
				)
		);

	}

	private static bool IsWithinGridTargetRange(
		GridSystem grid, 
		AbilityDefinition definition, 
		Vector2Int origin, 
		Vector3 originPosition, 
		Vector2Int target) {

		Vector2Int offset = target - origin;
		AbilityTargetRangeMode mode = definition.TargetRules.RangeMode;

		if (mode == AbilityTargetRangeMode.Adjacent)
			return Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;

		float range = definition.Range;

		if (float.IsNaN(range) || float.IsInfinity(range) || range < 0f)
			return false;

		if (mode == AbilityTargetRangeMode.GridDistance)
			return offset.magnitude <= range;

		if (mode != AbilityTargetRangeMode.WorldDistance || !grid.TryGetWorldPosition(target, out Vector3 position))
			return false;

		Vector3 displacement = position - originPosition;
		displacement.y = 0f;

		return displacement.magnitude <= range;

	}

	private static int CompareGridTargets(
		GridObject left, GridObject right, 
		Vector2Int origin, Vector2Int attack, Vector2Int support, Vector2Int retreat) {

		Vector2Int leftCell = left.gridPosition;
		Vector2Int rightCell = right.gridPosition;
		
		int priority = DistanceToNearestAnchor(leftCell, origin, attack, support, retreat)
			.CompareTo(DistanceToNearestAnchor(rightCell, origin, attack, support, retreat));

		if (priority != 0)
			return priority;

		int x = leftCell.x.CompareTo(rightCell.x);

		return x != 0 ? x : leftCell.y.CompareTo(rightCell.y);

	}

	private static int DistanceToNearestAnchor(
		Vector2Int cell,
		Vector2Int origin, Vector2Int attack, Vector2Int support, Vector2Int retreat) {

		int originDistance = (cell - origin).sqrMagnitude;
		int attackDistance = (cell - attack).sqrMagnitude;
		int supportDistance = (cell - support).sqrMagnitude;
		int retreatDistance = (cell - retreat).sqrMagnitude;

		int nearestDistance = Mathf.Min(originDistance, attackDistance);
		nearestDistance = Mathf.Min(nearestDistance, supportDistance);
		nearestDistance = Mathf.Min(nearestDistance, retreatDistance);

		return nearestDistance;

	}

	private static IEnumerable<T[]> BuildTargetSets<T>(IReadOnlyList<T> anchors, int requiredCount) {

		if (anchors.Count == 0)
			yield break;

		if (requiredCount > 1 && anchors.Count > 1) {

			T[] spread = new T[requiredCount];

			for (int i = 0; i < spread.Length; i++)
				spread[i] = anchors[i % anchors.Count];

			yield return spread;

		}

		foreach (T anchor in anchors) {

			T[] focused = new T[requiredCount];

			for (int i = 0; i < focused.Length; i++)
				focused[i] = anchor;

			yield return focused;

		}

	}

}
