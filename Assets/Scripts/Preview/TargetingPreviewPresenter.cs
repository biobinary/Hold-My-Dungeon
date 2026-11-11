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
	[SerializeField] private LineRenderer m_targetLineRenderer;
	[SerializeField] private PathIndicatorView m_pathIndicatorView;
	[SerializeField] private AreaRingIndicatorView m_areaRingIndicatorView;

	[Header("Target Line")]
	[SerializeField, Min(3)] private int m_targetLinePointCount = 5;
	[SerializeField] private Color m_validTargetColor = Color.green;
	[SerializeField] private Color m_invalidTargetColor = Color.red;
	
	private readonly List<(Vector2Int, Vector3)> m_validPositions = new();
	private readonly List<(Vector2Int, Vector3)> m_enemyPositions = new();
	private readonly HashSet<Vector2Int> m_uniqueEnemyCells = new();
	private readonly GradientColorKey[] m_targetLineColorKeys = new GradientColorKey[2];
	private Gradient m_targetLineGradient;
	private Color m_targetLineColor;

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	public void ShowGridHighlight(IReadOnlyList<Vector2Int> validGridPositions) {

		if (!isActiveAndEnabled || m_gridSystem == null || !m_gridSystem.HasActiveGrid ||
			m_gridPathPreviewView == null || validGridPositions == null || validGridPositions.Count == 0) {
			ClearGridPathAndLine();
			return;
		}

		if (m_targetLineRenderer != null) {
			m_targetLineRenderer.enabled = false;
			m_targetLineRenderer.positionCount = 0;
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

	public void ShowTargetLine(Vector3 start, Vector3 end, bool isValid) {

		if (!isActiveAndEnabled || 
			m_targetLineRenderer == null) {
			ClearGridPathAndLine();
			return;
		}

		m_validPositions.Clear();
		m_gridPathPreviewView?.Clear();

		Color color = isValid ? m_validTargetColor : m_invalidTargetColor;
		int pointCount = Mathf.Max(3, m_targetLinePointCount);
		
		m_targetLineRenderer.useWorldSpace = true;
		m_targetLineRenderer.positionCount = pointCount;
		
		for (int i = 0; i < pointCount; i++) {
			float t = (float)i / (pointCount - 1);
			m_targetLineRenderer.SetPosition(i, Vector3.Lerp(start, end, t));
		}

		UpdateTargetLineGradient(color);
		m_targetLineRenderer.enabled = true;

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

	public void ClearPreview() {
		ClearGridPathAndLine();
		m_areaRingIndicatorView?.Clear();
		m_gridEnemyPreviewView?.Clear();
	}

	private void UpdateTargetLineGradient(Color color) {

		if (m_targetLineGradient == null) {
			m_targetLineGradient = new Gradient();
			m_targetLineGradient.SetAlphaKeys(new[] {
				new GradientAlphaKey(0.0f, 0.0f),
				new GradientAlphaKey(1.0f, 0.25f),
				new GradientAlphaKey(1.0f, 0.75f),
				new GradientAlphaKey(0.0f, 1.0f)
			});
		} else if (m_targetLineColor.Equals(color)) {
			return;
		}

		m_targetLineColor = color;
		m_targetLineColorKeys[0] = new GradientColorKey(color, 0.0f);
		m_targetLineColorKeys[1] = new GradientColorKey(color, 1.0f);
		m_targetLineGradient.SetColorKeys(m_targetLineColorKeys);
		m_targetLineRenderer.colorGradient = m_targetLineGradient;

	}

	private void ClearGridPathAndLine() {
		
		m_validPositions.Clear();
		m_gridPathPreviewView?.Clear();
		m_pathIndicatorView?.Clear();

		if (m_targetLineRenderer != null) {
			m_targetLineRenderer.enabled = false;
			m_targetLineRenderer.positionCount = 0;
		}

	}

	private void OnDisable() {
		ClearPreview();
	}

}
