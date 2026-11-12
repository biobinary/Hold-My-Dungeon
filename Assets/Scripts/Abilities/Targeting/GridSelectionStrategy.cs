using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GridSelectionStrategy", menuName = "Abilities/Targeting/Grid Selection")]
public sealed class GridSelectionStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter,
		AbilityDefinition abilityDefinition) {

		if (caster == null || !caster.IsOnGrid || abilityDefinition == null)
			return null;

		if (abilityDefinition.TargetRules?.Selection != AbilityTargetSelection.SingleGridCell)
			return null;

		return new Session(caster, abilityDefinition, previewPresenter);
	}

	private sealed class Session : IAbilityTargetingSession {

		private const float PhysicsRefreshInterval = 0.1f;

		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly AbilityDefinition m_definition;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly GridSystem m_grid;
		private readonly GridMap m_map;
		private readonly List<Vector2Int> m_validCells = new();

		private Vector2 m_previewRangeOrigin;
		private long m_previewOccupancyRevision;
		private float m_nextPhysicsRefresh;
		private bool m_finished;

		public Session(
			Unit caster,
			AbilityDefinition definition,
			TargetingPreviewPresenter previewPresenter) {

			m_caster = caster;
			m_definition = definition;
			m_previewPresenter = previewPresenter;
			m_grid = caster.GridSystem;
			m_map = m_grid.GridMap;
		}

		public void OnEnter() {
			if (EnsureActiveMap())
				RefreshRange();
		}

		public void Tick(WorldTarget target) {
			
			if (!EnsureActiveMap())
				return;

			if (ShouldRefreshRange())
				RefreshRange();

			UpdateHover(target);
		
		}

		public void Next(WorldTarget target) {
			
			if (!EnsureActiveMap())
				return;

			GridObject cell = UpdateHover(target);
			if (cell == null)
				return;

			m_finished = true;
			OnComplete?.Invoke(new AbilityTarget {
				Caster = m_caster,
				GridCell = cell
			});

		}

		public void Back() {
			
			if (m_finished)
				return;

			m_finished = true;
			OnCancel?.Invoke();
		
		}

		public void OnExit() {
			m_finished = true;
		}

		private bool EnsureActiveMap() {
		
			if (m_finished)
				return false;

			if (m_caster != null && m_caster.IsOnGrid && ReferenceEquals(m_grid.GridMap, m_map))
				return true;

			Back();
			return false;
		
		}

		private GridObject ResolveCell(WorldTarget target) {
		
			if (!target.HasHit)
				return null;

			if (!m_grid.TryGetGridPosition(target.Position, out Vector2Int position))
				return null;

			return m_grid.TryGetGridObject(position, out GridObject cell) ? cell : null;
		
		}

		private GridObject UpdateHover(WorldTarget target) {
		
			GridObject cell = ResolveCell(target);
			
			if (cell == null) {
				m_previewPresenter?.SetHoveredCell(null);
				return null;
			}

			bool isValid = AbilityTargetValidator.IsGridCellValid(m_definition, m_caster, cell);
			Vector2Int position = cell.gridPosition;
			if (isValid != m_validCells.Contains(position))
				RefreshRange();

			m_previewPresenter?.SetHoveredCell(isValid ? position : null);
			return isValid ? cell : null;
		
		}

		private bool ShouldRefreshRange() {
		
			if (m_previewOccupancyRevision != m_grid.OccupancyRevision)
				return true;

			if (!m_previewRangeOrigin.Equals(GetRangeOrigin()))
				return true;

			AbilityTargetRules rules = m_definition.TargetRules;
			if (!rules.RequireWalkableCell && !rules.RequireLineOfSight)
				return false;

			return Time.unscaledTime >= m_nextPhysicsRefresh;

		}

		private Vector2 GetRangeOrigin() {

			if (m_definition.TargetRules.RangeMode == AbilityTargetRangeMode.WorldDistance) {
				Vector3 position = m_caster.transform.position;
				return new Vector2(position.x, position.z);
			}

			Vector2Int cell = m_caster.GridPosition;
			return new Vector2(cell.x, cell.y);

		}

		private void RefreshRange() {

			m_previewRangeOrigin = GetRangeOrigin();
			m_previewOccupancyRevision = m_grid.OccupancyRevision;
			m_nextPhysicsRefresh = Time.unscaledTime + PhysicsRefreshInterval;
			m_validCells.Clear();

			for (int x = 0; x < m_map.Width; x++) {

				for (int z = 0; z < m_map.Height; z++) {

					Vector2Int position = new Vector2Int(x, z);

					if (!m_map.TryGetGridObject(position, out GridObject cell))
						continue;

					if (AbilityTargetValidator.IsGridCellValid(m_definition, m_caster, cell))
						m_validCells.Add(position);

				}

			}

			m_previewPresenter?.ShowGridHighlight(m_validCells);

		}

	}

}
