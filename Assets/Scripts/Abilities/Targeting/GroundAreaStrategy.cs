using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GroundAreaStrategy", menuName = "Abilities/Targeting/Ground Area")]
public class GroundAreaStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter,
		AbilityDefinition abilityDefinition) {

		return new Session(
			caster, 
			actionExecutor,
			combatManager,
			previewPresenter, 
			abilityDefinition
		);

	}

	private sealed class Session : IAbilityTargetingSession {

		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private const float GroundRayOffset = 0.05f;

		private readonly Unit m_caster;
		private readonly ActionExecutor m_actionExecutor;
		private readonly CombatManager m_combatManager;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly AbilityDefinition m_abilityDefinition;
		
		private readonly List<(WorldTarget Target, long RingId, bool IsValid)> m_selectedTargets = new();
		private readonly List<Vector3> m_validImpactCenters = new();
		private readonly List<Unit> m_gridUnits = new();
		private readonly Dictionary<Vector2Int, UnitFaction> m_affectedCells = new();
		private readonly Dictionary<Vector2Int, long> m_unitMarkerIds = new();
		private readonly List<Vector2Int> m_cellsToClear = new();

		private GridMap m_gridMap;
		private int m_requiredTargetCount;
		private long m_rangeRingId = -1;
		private long m_hoverRingId = -1;
		private Vector3? m_hoverImpactCenter;
		private bool m_isFinished;


		public Session(
			Unit caster,
			ActionExecutor actionExecutor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter,
			AbilityDefinition abilityDefinition) {

			m_caster = caster;
			m_actionExecutor = actionExecutor;
			m_combatManager = combatManager;
			m_previewPresenter = previewPresenter;
			m_abilityDefinition = abilityDefinition;

		}

		public void OnEnter() {

			if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(m_abilityDefinition, out m_requiredTargetCount)) {
				Cancel();
				return;
			}

			if (m_caster == null || !m_caster.IsOnGrid) {
				Cancel();
				return;
			}

			m_gridMap = m_caster.GridSystem.GridMap;

			UpdateRangeRing();

		}

		public void Tick(WorldTarget target) {

			if (!IsCasterValid()) {
				Cancel();
				return;
			}

			UpdateRangeRing();
			TryUpdateHover(target, out _);
			UpdateImpactGridPreview();

		}

		public void Next(WorldTarget target) {

			if (!IsCasterValid()) {
				Cancel();
				return;
			}

			if (!TryUpdateHover(target, out WorldTarget groundTarget)) {
				UpdateImpactGridPreview();
				return;
			}

			m_selectedTargets.Add((groundTarget, m_hoverRingId, m_hoverImpactCenter.HasValue));
			m_hoverRingId = -1;
			m_hoverImpactCenter = null;

			if (m_selectedTargets.Count < m_requiredTargetCount) {
				UpdateImpactGridPreview();
				return;
			}

			WorldTarget[] targets = new WorldTarget[m_selectedTargets.Count];
			for (int i = 0; i < targets.Length; i++)
				targets[i] = m_selectedTargets[i].Target;

			OnExit();
			OnComplete?.Invoke(new AbilityTarget {
				Caster = m_caster,
				Targets = targets
			});

		}

		public void Back() {

			if (!IsCasterValid()) {
				Cancel();
				return;
			}

			if (m_selectedTargets.Count == 0) {
				Cancel();
				return;
			}

			int lastIndex = m_selectedTargets.Count - 1;
			HideRing(m_selectedTargets[lastIndex].RingId);
			m_selectedTargets.RemoveAt(lastIndex);
			UpdateImpactGridPreview();

		}

		public void OnExit() {

			if (m_isFinished)
				return;

			m_isFinished = true;
			HideRing(m_rangeRingId);
			HideRing(m_hoverRingId);

			foreach (var selection in m_selectedTargets)
				HideRing(selection.RingId);

			m_selectedTargets.Clear();
			ClearUnitGridPreview();

		}

		private bool IsCasterValid() {

			if (m_isFinished)
				return false;

			if (m_caster == null || !m_caster.isActiveAndEnabled)
				return false;

			if (!m_caster.IsAlive || m_caster.IsKnockdown)
				return false;


			GridSystem gridSystem = m_caster.GridSystem;

			if (gridSystem == null || !m_caster.IsOnGrid)
				return false;

			if (!gridSystem.TryGetGridObject(m_caster.GridPosition, out GridObject cell))
				return false;

			if (cell == null || !cell.ContainsUnit(m_caster))
				return false;

			if (m_actionExecutor == null ||
				!m_actionExecutor.isActiveAndEnabled ||
				m_actionExecutor.IsExecuting)
				return false;

			if (m_combatManager == null || !m_combatManager.CanAct(m_caster))
				return false;

			return true;

		}

		private void Cancel() {

			if (m_isFinished)
				return;

			OnExit();
			OnCancel?.Invoke();

		}

		private bool TryUpdateHover(WorldTarget pointerTarget, out WorldTarget groundTarget) {

			groundTarget = ResolveGroundTarget(pointerTarget);
			m_hoverImpactCenter = null;
			
			if (!groundTarget.HasHit) {
				HideRing(m_hoverRingId);
				m_hoverRingId = -1;
				return false;
			}

			UnitMotor motor = m_caster.UnitMotor;
			if (motor != null)
				motor.FaceTowards(groundTarget.Position);

			bool isValid = AbilityTargetValidator.IsCandidateValid(
				m_abilityDefinition,
				m_caster,
				groundTarget
			);

			if (isValid)
				m_hoverImpactCenter = groundTarget.Position;

			UpdateRing(
				ref m_hoverRingId, 
				groundTarget.Position, 
				m_abilityDefinition.ImpactRadius,
				isValid
			);
			
			return true;

		}

		private void UpdateImpactGridPreview() {

			if (m_previewPresenter == null)
				return;

			float radius = m_abilityDefinition.ImpactRadius;
			CollectValidImpactCenters(radius);

			if (m_validImpactCenters.Count == 0) {
				ClearUnitGridPreview();
				return;
			}

			CollectAffectedCells(radius * radius);
			UpdateUnitGridMarkers();

		}

		private void CollectValidImpactCenters(float radius) {

			m_validImpactCenters.Clear();

			if (m_hoverImpactCenter.HasValue)
				m_validImpactCenters.Add(m_hoverImpactCenter.Value);

			for (int i = 0; i < m_selectedTargets.Count; i++) {
				
				var selection = m_selectedTargets[i];
				
				bool isValid = AbilityTargetValidator.IsCandidateValid(
					m_abilityDefinition, m_caster, selection.Target
				);

				Vector3 center = selection.Target.Position;
				
				if (selection.IsValid != isValid || selection.RingId < 0) {
					UpdateRing(ref selection.RingId, center, radius, isValid);
					selection.IsValid = isValid;
					m_selectedTargets[i] = selection;
				}

				if (isValid)
					m_validImpactCenters.Add(center);

			}

		}

		private void CollectAffectedCells(float radiusSquared) {

			m_affectedCells.Clear();
			m_caster.GridSystem.GridMap.CopyUnits(m_gridUnits);

			foreach (Unit unit in m_gridUnits) {
				
				if (unit == null || !unit.isActiveAndEnabled || !unit.IsAlive || !unit.IsOnGrid)
					continue;

				UnitFaction faction = unit.UnitFaction;
				if (faction == UnitFaction.None)
					continue;

				AbilityTargetRules rules = m_abilityDefinition.TargetRules;
				bool isAlly = faction == m_caster.UnitFaction;

				if (rules.Relation == AbilityTargetRelation.Ally && !isAlly)
					continue;

				if (rules.Relation == AbilityTargetRelation.Enemy && isAlly)
					continue;

				if (!IsWithinImpactRadius(unit.transform.position, radiusSquared))
					continue;

				Vector2Int gridPosition = unit.GridPosition;
				if (faction == m_caster.UnitFaction && m_affectedCells.ContainsKey(gridPosition))
					continue;

				m_affectedCells[gridPosition] = faction;
			
			}

		}

		private bool IsWithinImpactRadius(Vector3 position, float radiusSquared) {

			foreach (Vector3 center in m_validImpactCenters) {
				
				float x = position.x - center.x;
				float z = position.z - center.z;

				if (x * x + z * z <= radiusSquared)
					return true;
			
			}

			return false;

		}

		private void UpdateUnitGridMarkers() {

			m_cellsToClear.Clear();
			foreach (var marker in m_unitMarkerIds) {
				
				if (m_affectedCells.ContainsKey(marker.Key))
					continue;

				m_previewPresenter.HideUnitGridIndicator(marker.Value);
				m_cellsToClear.Add(marker.Key);
			
			}

			foreach (Vector2Int gridPosition in m_cellsToClear)
				m_unitMarkerIds.Remove(gridPosition);

			foreach (var cell in m_affectedCells) {
				Vector2Int gridPosition = cell.Key;
				UnitFaction faction = cell.Value;

				if (m_unitMarkerIds.TryGetValue(gridPosition, out long id)) {
					if (m_previewPresenter.UpdateUnitGridIndicator(id, gridPosition, faction))
						continue;

					m_unitMarkerIds.Remove(gridPosition);
				}

				if (m_previewPresenter.TryShowUnitGridIndicator(gridPosition, faction, out id))
					m_unitMarkerIds.Add(gridPosition, id);
			
			}

		}

		private void ClearUnitGridPreview() {

			if (m_previewPresenter != null) {
				foreach (long id in m_unitMarkerIds.Values)
					m_previewPresenter.HideUnitGridIndicator(id);
			}

			m_unitMarkerIds.Clear();

		}

		private WorldTarget ResolveGroundTarget(WorldTarget pointerTarget) {

			Collider pointerCollider = pointerTarget.Collider;
			
			if (!pointerTarget.HasHit || pointerCollider == null)
				return default;

			return RaycastGround(pointerTarget.Position);

		}

		private WorldTarget RaycastGround(Vector3 point) {
			
			Vector3 origin = point + Vector3.up * GroundRayOffset;
			
			if (!Physics.Raycast(
					origin,
					Vector3.down,
					out RaycastHit hit,
					Mathf.Infinity,
					m_abilityDefinition.TargetRules.TargetLayers,
					QueryTriggerInteraction.Ignore))
				return default;

			return new WorldTarget(hit);

		}

		private void UpdateRangeRing() {

			float radius = m_abilityDefinition.Range;
			if (radius <= 0f)
				return;

			Vector3 center = m_caster.transform.position;
			
			if (m_abilityDefinition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance) {

				if (!m_caster.GridSystem.TryGetWorldPosition(m_caster.GridPosition, out center))
					return;

				radius *= m_gridMap.CellSize;

			}

			UpdateRing(ref m_rangeRingId, center, radius);

		}

		private void UpdateRing(ref long id, Vector3 center, float radius, bool isValid = true) {

			if (m_previewPresenter == null)
				return;

			if (id < 0) {
				m_previewPresenter.TryShowAreaRing(center, radius, isValid, out id);
				return;
			}

			m_previewPresenter.ShowAreaRing(
				id, center, radius, isValid
			);

		}

		private void HideRing(long id) {

			if (id >= 0 && m_previewPresenter != null)
				m_previewPresenter.HideAreaRing(id);

		}

	}

}
