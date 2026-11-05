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
	[SerializeField] private LineRenderer m_targetLineRenderer;

	[Header("Target Line")]
	[SerializeField] private Color m_validTargetColor = Color.green;
	[SerializeField] private Color m_invalidTargetColor = Color.red;
	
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

		if (m_targetLineRenderer != null)
			m_targetLineRenderer.enabled = false;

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

	public void ShowTargetLine(Vector3 start, Vector3 end, bool isValid) {

		if (!isActiveAndEnabled || 
			m_targetLineRenderer == null) {
			ClearPreview();
			return;
		}

		m_validPositions.Clear();
		m_gridPreviewView?.Clear();

		Color color = isValid ? m_validTargetColor : m_invalidTargetColor;
		
		m_targetLineRenderer.useWorldSpace = true;
		m_targetLineRenderer.positionCount = 2;
		
		m_targetLineRenderer.SetPosition(0, start);
		m_targetLineRenderer.SetPosition(1, end);
		
		m_targetLineRenderer.startColor = color;
		m_targetLineRenderer.endColor = color;
		
		m_targetLineRenderer.enabled = true;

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

		if (m_targetLineRenderer != null)
			m_targetLineRenderer.enabled = false;
	}

	private void OnDisable() {
		ClearPreview();
	}

}
