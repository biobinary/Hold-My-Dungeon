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
	[FormerlySerializedAs("m_gridEnemyPreviewView")]
	[SerializeField] private GridUnitPreviewView m_gridUnitPreviewView;
	[SerializeField] private PathIndicatorView m_pathIndicatorView;
	[SerializeField] private AreaRingIndicatorView m_areaRingIndicatorView;
	[SerializeField] private TargetingLineView m_targetingLineView;
	
	private readonly List<(Vector2Int, Vector3)> m_validPositions = new();

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	public void ShowGridHighlight(IReadOnlyList<Vector2Int> validGridPositions) {

		if (!isActiveAndEnabled)
			return;

		if (m_gridPathPreviewView == null)
			return;

		if (m_gridSystem == null || !m_gridSystem.HasActiveGrid || 
			validGridPositions == null || validGridPositions.Count == 0) {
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

	public bool TryShowUnitGridIndicator(Vector2Int gridPosition, UnitFaction faction, out long id) {

		id = -1;
		if (!TryGetGridIndicatorPlacement(gridPosition, out Vector3 worldPosition, out float cellSize))
			return false;

		return m_gridUnitPreviewView.TryShowIndicator(
			gridPosition,
			worldPosition,
			cellSize,
			faction,
			out id
		);

	}

	public bool UpdateUnitGridIndicator(long id, Vector2Int gridPosition, UnitFaction faction) {

		if (!TryGetGridIndicatorPlacement(gridPosition, out Vector3 worldPosition, out float cellSize)) {
			HideUnitGridIndicator(id);
			return false;
		}

		return m_gridUnitPreviewView.UpdateIndicator(
			id,
			gridPosition,
			worldPosition,
			cellSize,
			faction
		);

	}

	public void HideUnitGridIndicator(long id) {
		if (m_gridUnitPreviewView != null)
			m_gridUnitPreviewView.HideIndicator(id);
	}

	private bool TryGetGridIndicatorPlacement(
		Vector2Int gridPosition,
		out Vector3 worldPosition,
		out float cellSize) {

		worldPosition = default;
		cellSize = 0f;

		if (!isActiveAndEnabled || m_gridUnitPreviewView == null || m_gridSystem == null)
			return false;

		if (!m_gridSystem.TryGetWorldPosition(gridPosition, out worldPosition))
			return false;

		cellSize = m_gridSystem.GetCellSize();
		return cellSize > 0f;

	}

	public void ShowPathNavigation(IReadOnlyList<Vector3> waypoints) {

		if (!isActiveAndEnabled || m_pathIndicatorView == null)
			return;

		m_pathIndicatorView.SetPath(waypoints);

	}

	public bool TryShowAreaRing(Vector3 center, float radius, out long id) {
		return TryShowAreaRing(center, radius, true, out id);	
	}

	public bool TryShowAreaRing(Vector3 center, float radius, bool isValid, out long id) {
		
		id = -1;
		if (!isActiveAndEnabled || m_areaRingIndicatorView == null)
			return false;

		return m_areaRingIndicatorView.TryShowIndicator(center, radius, isValid, out id);

	}
	public void ShowAreaRing(long id, Vector3 center, float radius) {
		ShowAreaRing(id, center, radius, true);
	}

	public void ShowAreaRing(long id, Vector3 center, float radius, bool isValid) {
	
		if (isActiveAndEnabled && m_areaRingIndicatorView != null)
			m_areaRingIndicatorView.ShowIndicator(id, center, radius, isValid);
	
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
		m_gridUnitPreviewView?.Clear();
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
