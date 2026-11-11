using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class TargetingPreviewPresenter : MonoBehaviour<GridSystem> {

	private GridSystem m_gridSystem;

	[Header("Views")]
	[FormerlySerializedAs("m_gridPreviewView")]
	[SerializeField] private GridPathPreviewView m_gridPathPreviewView;
	[SerializeField] private GridEnemyPreviewView m_gridEnemyPreviewView;
	[SerializeField] private PathIndicatorView m_pathIndicatorView;
	[SerializeField] private AreaRingIndicatorView m_areaRingIndicatorView;
	[SerializeField] private TargetingLineView m_targetingLineView;
	
	private readonly List<(Vector2Int, Vector3)> m_validPositions = new();
	private readonly List<(Vector2Int, Vector3)> m_enemyPositions = new();
	private readonly HashSet<Vector2Int> m_uniqueEnemyCells = new();

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	public void ShowGridHighlight(IReadOnlyList<Vector2Int> validGridPositions) {

		if (!isActiveAndEnabled || m_gridSystem == null || !m_gridSystem.HasActiveGrid ||
			m_gridPathPreviewView == null || validGridPositions == null || validGridPositions.Count == 0) {
			ClearGridPathAndLine();
			return;
		}

		m_validPositions.Clear();

		foreach (Vector2Int gridPosition in validGridPositions) {
			if(m_gridSystem.TryGetWorldPosition(gridPosition, out Vector3 worldPosition))
				m_validPositions.Add((gridPosition, worldPosition));
		}

		m_gridPathPreviewView.ShowGridHighlight(
			m_validPositions,
			m_gridSystem.GetCellSize()
		);

	}

	public void SetHoveredCell(Vector2Int? gridPosition) {

		if (!isActiveAndEnabled || m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			gridPosition = null;

		if (m_gridPathPreviewView == null)
			return;

		m_gridPathPreviewView.SetHoveredCell(gridPosition);

	}

	public void SetSelectedEnemyCells(IReadOnlyList<Vector2Int> cells) {

		if (m_gridEnemyPreviewView == null)
			return;

		if (!isActiveAndEnabled || cells == null || cells.Count == 0) {
			m_gridEnemyPreviewView.Clear();
			return;
		}

		if (m_gridSystem == null || !m_gridSystem.HasActiveGrid) {
			m_gridEnemyPreviewView.Clear();
			return;
		}

		m_enemyPositions.Clear();
		m_uniqueEnemyCells.Clear();

		foreach (Vector2Int cell in cells) {
			
			if (!m_uniqueEnemyCells.Add(cell))
				continue;

			if (m_gridSystem.TryGetWorldPosition(cell, out Vector3 worldPosition))
				m_enemyPositions.Add((cell, worldPosition));

		}

		m_gridEnemyPreviewView.ShowCells(m_enemyPositions, m_gridSystem.GetCellSize());

	}

	public void ShowPathNavigation(IReadOnlyList<Vector3> waypoints) {

		if (!isActiveAndEnabled || m_pathIndicatorView == null)
			return;

		m_pathIndicatorView.SetPath(waypoints);

	}

	public bool TryShowAreaRing(Vector3 center, float radius, out long id) {

		id = -1;
		if (!isActiveAndEnabled || m_areaRingIndicatorView == null)
			return false;

		return m_areaRingIndicatorView.TryShowIndicator(center, radius, out id);

	}

	public void ShowAreaRing(long id, Vector3 center, float radius) {

		if (isActiveAndEnabled && m_areaRingIndicatorView != null)
			m_areaRingIndicatorView.ShowIndicator(id, center, radius);

	}

	public void HideAreaRing(long id) {

		if (m_areaRingIndicatorView != null)
			m_areaRingIndicatorView.HideIndicator(id);

	}

	public bool TryShowLineTarget(Vector3 start, Vector3 end, bool isValid, out long id) {

		id = -1;
		if (!isActiveAndEnabled || m_targetingLineView == null)
			return false;

		return m_targetingLineView.TryShowLine(
			start, 
			end, 
			isValid,
			out id
		);

	}

	public void ShowLineTarget(long id, Vector3 start, Vector3 end, bool isValid) {

		if (isActiveAndEnabled && m_targetingLineView != null)
			m_targetingLineView.ShowLine(id, start, end, isValid);

	}

	public void HideLineTarget(long id) {

		if (m_targetingLineView != null)
			m_targetingLineView.HideLine(id);

	}

	public void ClearPreview() {
		ClearGridPathAndLine();
		m_areaRingIndicatorView?.Clear();
		m_gridEnemyPreviewView?.Clear();
		m_targetingLineView?.Clear();
	}

	private void ClearGridPathAndLine() {
		
		m_validPositions.Clear();
		m_gridPathPreviewView?.Clear();
		m_pathIndicatorView?.Clear();

	}

	private void OnDisable() {
		ClearPreview();
	}

}
