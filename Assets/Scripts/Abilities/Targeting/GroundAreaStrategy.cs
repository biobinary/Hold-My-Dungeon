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
		private readonly AreaUnitPreview m_areaUnitPreview;
		
		private readonly List<(WorldTarget Target, long RingId, bool IsValid)> m_selectedTargets = new();
		private readonly List<Vector3> m_validImpactCenters = new();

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
			m_areaUnitPreview = new AreaUnitPreview(previewPresenter);

		}

		public void OnEnter() {

			if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(
				m_abilityDefinition, 
				out m_requiredTargetCount)) {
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
			m_areaUnitPreview.Clear();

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

			UpdateImpactRing(
				ref m_hoverRingId, 
				groundTarget.Position, 
				isValid
			);
			
			return true;

		}

		private void UpdateImpactGridPreview() {

			if (m_previewPresenter == null)
				return;

			AbilityTargetRules rules = m_abilityDefinition.TargetRules;
			CollectValidImpactCenters();

			m_areaUnitPreview.Update(
				m_caster, 
				rules.Relation, 
				rules.RangeMode,
				m_validImpactCenters, 
				m_abilityDefinition.ImpactRadius
			);

		}

		private void CollectValidImpactCenters() {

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
					UpdateImpactRing(ref selection.RingId, center, isValid);
					selection.IsValid = isValid;
					m_selectedTargets[i] = selection;
				}

				if (isValid)
					m_validImpactCenters.Add(center);

			}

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

		private void UpdateImpactRing(ref long id, Vector3 center, bool isValid) {
			
			float radius = m_abilityDefinition.ImpactRadius;
			
			if (m_abilityDefinition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance) {
				
				GridSystem grid = m_caster.GridSystem;
				radius *= grid.GetCellSize();
			
				if (grid.TryGetGridPosition(center, out Vector2Int cell) &&
					grid.TryGetWorldPosition(cell, out Vector3 cellCenter))
					center = cellCenter;
			
			}

			UpdateRing(ref id, center, radius, isValid);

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

			UpdateRing(
				ref m_rangeRingId, 
				center, 
				radius
			);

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
