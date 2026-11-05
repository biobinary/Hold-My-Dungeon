using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

[Service(LoadScene = "PreloadScene")]
public class TargetingPreviewPresenter : MonoBehaviour<GridSystem> {

	// Models / Services
	private GridSystem m_gridSystem;

	// Views
	[Header("Views")]
	[SerializeField] private GridPreviewView m_gridPreviewView;
	
	private readonly List<(Vector2Int, Vector3)> m_validPositions = new();

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	public void ShowGridHighlight(IReadOnlyList<Vector2Int> validGridPositions) {

		if (!isActiveAndEnabled || m_gridSystem == null || !m_gridSystem.HasActiveGrid ||
			m_gridPreviewView == null || validGridPositions == null || validGridPositions.Count == 0) {
			ClearPreview();
			return;
		}

		m_validPositions.Clear();

		foreach (Vector2Int gridPosition in validGridPositions) {
			if(m_gridSystem.TryGetWorldPosition(gridPosition, out Vector3 worldPosition))
				m_validPositions.Add((gridPosition, worldPosition));
		}

		m_gridPreviewView.ShowGridHighlight(
			m_validPositions,
			m_gridSystem.GetCellSize()
		);

	}

	public void SetHoveredCell(Vector2Int? gridPosition) {

		if (!isActiveAndEnabled || m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			gridPosition = null;

		if (m_gridPreviewView == null)
			return;

		m_gridPreviewView.SetHoveredCell(gridPosition);

	}

	public void ClearPreview() {
		m_validPositions.Clear();
		m_gridPreviewView?.Clear();
	}

	private void OnDisable() {
		ClearPreview();
	}

}
