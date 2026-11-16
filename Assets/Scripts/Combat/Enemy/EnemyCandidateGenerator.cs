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

	private const int MaxProjectileAimChecksPerUnit = 4;
	private const int MaxGroundAnchorUnits = 6;

	private readonly CombatManager m_combatManager;
	private readonly EnemyAbilityEffectEstimator m_effectEstimator = new();
	private readonly List<Unit> m_participants = new();
	private readonly List<Unit> m_enemyParticipants = new();
	private readonly List<Collider> m_colliders = new();
	private readonly List<WorldTarget> m_worldTargets = new();
	private readonly List<Vector3> m_groundPoints = new();
	private readonly HashSet<Vector2> m_groundSamples = new();

	internal EnemyCandidateGenerator(CombatManager combatManager) {
		m_combatManager = combatManager ?? throw new ArgumentNullException(nameof(combatManager));
	}

	internal void Collect(Unit actor, List<EnemyCastCandidate> results) {
		
		results.Clear();
		
		if (!m_combatManager.IsInCombat || !m_combatManager.CanAct(actor))
			return;

		if (!actor.IsOnGrid || actor.UnitAbilitySet == null || actor.ActionPoints == null)
			return;

		UnitAbilityAnimator animator = actor.UnitAbilityAnimator;
		if (animator == null)
			return;

		CollectParticipants(actor);

		IReadOnlyList<AbilityInstance> loadout = actor.UnitAbilitySet.Abilities;
		
		foreach (AbilityInstance ability in loadout) {
			
			if (ability == null || !ability.IsReady)
				continue;

			AbilityDefinition definition = ability.Definition;
			
			if (definition == null || !actor.ActionPoints.CanSpend(definition.APCost))
				continue;

			if (!TryReadEffects(definition, out AbilityEffects effects))
				continue;

			if (!animator.CanPlayCast(definition.AnimationData))
				continue;

			bool preferAllies = definition.TargetRules.Relation == AbilityTargetRelation.Ally ||
				effects.HealAmount > effects.BaseDamage;
			
			m_participants.Sort((left, right) => 
				CompareParticipants(actor, left, right, preferAllies)
			);
			
			foreach (AbilityTarget selection in GetSelections(actor, definition)) {
			
				if (!AbilityTargetValidator.IsSelectionValid(definition, actor, selection))
					continue;

				EnemyAbilityEstimate estimate = m_effectEstimator.Estimate(
					definition, 
					selection, 
					effects, 
					m_participants
				);

				results.Add(
					new EnemyCastCandidate(
						ability, 
						selection, 
						estimate
					)
				);
			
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
		Unit actor, 
		Unit left, Unit right, 
		bool preferAllies) {
		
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

		Vector2Int origin = actor.GridPosition;
		Vector2Int leftCell = left.GridPosition;
		Vector2Int rightCell = right.GridPosition;
		
		int distance = (leftCell - origin).sqrMagnitude.CompareTo((rightCell - origin).sqrMagnitude);
		if (distance != 0)
			return distance;

		int x = leftCell.x.CompareTo(rightCell.x);
		if (x != 0)
			return x;

		int z = leftCell.y.CompareTo(rightCell.y);
		return z != 0 ? z : left.GetEntityId().CompareTo(right.GetEntityId());

	}

	private IEnumerable<AbilityTarget> GetSelections(Unit actor, AbilityDefinition definition) {

		AbilityTargetRules rules = definition.TargetRules;

		switch (rules.Selection) {

			case AbilityTargetSelection.SingleUnit:

				foreach (Unit unit in m_participants) {
					
					if (unit != actor && AbilityTargetValidator.IsRelationValid(rules.Relation, actor, unit)) {
						
						AbilityTarget singleUnitTarget = new AbilityTarget {
							Caster = actor,
							TargetUnit = unit
						};
						
						yield return singleUnitTarget;

					}

				}

				break;

			case AbilityTargetSelection.Self:
				AbilityTarget selfTtarget = new AbilityTarget { Caster = actor };
				yield return selfTtarget;
				break;

			case AbilityTargetSelection.SingleWorldTarget:
			case AbilityTargetSelection.MultiWorldTarget:
				
				int projectileCount = rules.Selection == AbilityTargetSelection.SingleWorldTarget ? 1 : rules.TargetCount;
				
				if (projectileCount < 1)
					break;

				CollectWorldTargets(actor, definition);
				
				foreach (WorldTarget[] targets in BuildTargetSets(m_worldTargets, projectileCount)) {
					
					AbilityTarget multiWorldTarget = new AbilityTarget { 
						Caster = actor, 
						Targets = targets 
					};
					
					yield return multiWorldTarget;
				
				}
				
				break;

			case AbilityTargetSelection.SingleGroundArea:
			case AbilityTargetSelection.MultiGroundArea:
				
				if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(definition, out int centerCount))
					break;

				CollectGroundPoints(actor, definition);
				
				foreach (Vector3[] centers in BuildTargetSets(m_groundPoints, centerCount)) {
					
					AbilityTarget groundTarget = new AbilityTarget { 
						Caster = actor, 
						GroundPoints = centers 
					};

					yield return groundTarget;

				}
				
				break;

			case AbilityTargetSelection.SingleGridCell:
				
				foreach (GridObject cell in GetGridTargets(actor)) {
					
					AbilityTarget gridTarget = new AbilityTarget { 
						Caster = actor, 
						GridCell = cell 
					};

					yield return gridTarget;

				}
				
				break;
		
		}

	}

	private void CollectWorldTargets(
		Unit actor, AbilityDefinition definition) {
		
		m_worldTargets.Clear();
		
		foreach (Unit unit in m_participants) {
		
			if (unit == actor || !AbilityTargetValidator.IsRelationValid(definition.TargetRules.Relation, actor, unit))
				continue;

			if (!TryFindWorldTarget(actor, unit, definition, out WorldTarget target))
				continue;

			m_worldTargets.Add(target);
		
		}

	}

	private bool TryFindWorldTarget(Unit actor, Unit unit, AbilityDefinition definition, out WorldTarget target) {
		
		target = default;
		int layers = definition.TargetRules.TargetLayers.value;
		
		m_colliders.Clear();
		
		unit.GetComponentsInChildren(false, m_colliders);
		
		m_colliders.RemoveAll(collider => 
			!IsAimCollider(collider, unit, layers)
		);

		Transform targetPoint = unit.TargetPoint;
		bool isTargetPointValid = (
			targetPoint != null &&
			targetPoint.gameObject.activeInHierarchy
		);

		Vector3 aimPoint = isTargetPointValid ? 
			targetPoint.position : 
			unit.transform.position;
		
		m_colliders.Sort((left, right) => CompareAimColliders(left, right, aimPoint));

		int checkCount = Mathf.Min(
			m_colliders.Count, 
			MaxProjectileAimChecksPerUnit
		);
		
		for (int i = 0; i < checkCount; i++) {
		
			Collider collider = m_colliders[i];
			WorldTarget candidate = new(
				collider, 
				collider.bounds.center, 
				unit.transform
			);
			
			if (!AbilityTargetValidator.IsCandidateValid(definition, actor, candidate))
				continue;

			target = candidate;
			return true;
		
		}

		return false;

	}

	private static bool IsAimCollider(Collider collider, Unit unit, int layers) {
		
		if (collider == null || !collider.enabled || collider.isTrigger)
			return false;

		if ((layers & (1 << collider.gameObject.layer)) == 0)
			return false;

		return collider.GetComponentInParent<Unit>() == unit;

	}

	private static int CompareAimColliders(Collider left, Collider right, Vector3 aimPoint) {
		
		float leftDistance = (left.bounds.center - aimPoint).sqrMagnitude;
		float rightDistance = (right.bounds.center - aimPoint).sqrMagnitude;
		
		int distance = leftDistance.CompareTo(rightDistance);
		return distance != 0 ? distance : left.GetEntityId().CompareTo(right.GetEntityId());

	}

	private void CollectGroundPoints(Unit actor, AbilityDefinition definition) {
		
		m_groundPoints.Clear();
		m_groundSamples.Clear();
		
		int count = Mathf.Min(MaxGroundAnchorUnits, m_participants.Count);
		for (int i = 0; i < count; i++)
			TryAddGroundPoint(actor, definition, m_participants[i].transform.position);

		bool useGridDistance = definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance;
		float maxDistance = definition.ImpactRadius * 2f;
		
		for (int i = 0; i < count; i++) {
		
			Unit anchor = m_participants[i];
			Unit neighbor = null;
			
			float nearestDistance = maxDistance * maxDistance;
			
			for (int j = i + 1; j < count; j++) {
			
				Unit other = m_participants[j];
				
				float distance = GetGroundAnchorDistance(anchor, other, useGridDistance);
				if (distance > nearestDistance)
					continue;

				nearestDistance = distance;
				neighbor = other;
			
			}

			if (neighbor != null) {
				Vector3 midpoint = (anchor.transform.position + neighbor.transform.position) * 0.5f;
				TryAddGroundPoint(actor, definition, midpoint);
			}

		}

	}

	private static float GetGroundAnchorDistance(Unit from, Unit to, bool useGridDistance) {
		
		if (useGridDistance)
			return (from.GridPosition - to.GridPosition).sqrMagnitude;

		Vector3 offset = from.transform.position - to.transform.position;
		offset.y = 0f;

		return offset.sqrMagnitude;

	}

	private void TryAddGroundPoint(Unit actor, AbilityDefinition definition, Vector3 sample) {
		
		GridSystem grid = actor.GridSystem;
		
		if (!AbilityTargetValidator.TryGetGroundCell(grid, sample, out Vector2Int cell))
			return;

		if (!grid.TryGetWorldPosition(cell, out Vector3 center))
			return;

		AbilityTargetRules rules = definition.TargetRules;
		if (rules.RangeMode == AbilityTargetRangeMode.GridDistance)
			sample = center;

		if (!m_groundSamples.Add(new Vector2(sample.x, sample.z)))
			return;

		float height = Mathf.Max(1f, grid.GetCellSize());
		Vector3 origin = new(sample.x, center.y + height, sample.z);
		
		if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, height * 2f,
				rules.TargetLayers, QueryTriggerInteraction.Ignore))
			return;

		if (hit.collider == null || hit.collider.GetComponentInParent<Unit>() != null)
			return;

		if (AbilityTargetValidator.IsGroundAreaTargetValid(definition, actor, hit.point))
			m_groundPoints.Add(hit.point);

	}

	private static IEnumerable<GridObject> GetGridTargets(Unit actor) {
		
		GridSystem grid = actor.GridSystem;
		
		int width = grid.GetWidth();
		int height = grid.GetHeight();
		
		for (int x = 0; x < width; x++) {
		
			for (int z = 0; z < height; z++) {
			
				Vector2Int position = new(x, z);
				if (position == actor.GridPosition)
					continue;

				if (grid.TryGetGridObject(position, out GridObject cell))
					yield return cell;

			}

		}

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
