using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GridMap {

	public int Width => m_width;
	public int Height => m_height;
	public int CellSize => m_cellSize;

	public bool IsInitialized => m_isInitialized && m_owner != null;

	private readonly Transform m_owner;
	private readonly int m_width;
	private readonly int m_height;
	private readonly int m_cellSize;

	private readonly GridObject[,] m_gridObjectArray;
	private readonly GameObject m_debugPreviewPrefab;

	private GameObject m_debugPreviewContainer;
	private bool m_isInitialized;

	public GridMap(
		Transform owner,
		int width,
		int height,
		int cellSize,
		GameObject debugPreviewPrefab = null) {

		if (owner == null) 
			throw new ArgumentNullException(nameof(owner));

		if (width <= 0)
			throw new ArgumentOutOfRangeException(nameof(width));

		if (height <= 0)
			throw new ArgumentOutOfRangeException(nameof(height));

		if (cellSize <= 0)
			throw new ArgumentOutOfRangeException(nameof(cellSize));

		m_owner = owner;
		m_width = width;
		m_height = height;
		m_cellSize = cellSize;
		m_debugPreviewPrefab = debugPreviewPrefab;

		m_gridObjectArray = new GridObject[width, height];

	}

	public void Initialize() {

		if (m_isInitialized)
			return;

		for (int x = 0; x < m_width; x++) {
			for (int z = 0; z < m_height; z++) {
				Vector2Int position = new Vector2Int(x, z);
				m_gridObjectArray[x, z] = new GridObject(this, position);
			}
		}

		m_isInitialized = true;
	
	}

	public void ShowDebugPreview() {
		
		if (m_debugPreviewPrefab == null)
			return;

		if (!m_isInitialized)
			throw new InvalidOperationException(
				"GridMap must be initialized first."
			);

		if (m_debugPreviewContainer == null) {
			CreateDebugPreview();
			return;
		}

		if (!m_debugPreviewContainer.activeSelf)
			m_debugPreviewContainer.SetActive(true);

	}

	public void HideDebugPreview() {

		if (m_debugPreviewContainer == null)
			return;

		if (m_debugPreviewContainer.activeSelf)
			m_debugPreviewContainer.SetActive(false);

	}

	public void ClearDebugPreview() {

		if (m_debugPreviewContainer == null)
			return;

		// Deactivate immediately because Destroy completes at the end of the frame.
		m_debugPreviewContainer.SetActive(false);
		UnityEngine.Object.Destroy(m_debugPreviewContainer);
		m_debugPreviewContainer = null;

	}

	private void CreateDebugPreview() {
		
		m_debugPreviewContainer = new GameObject(
			"Grid Debug Preview Container"
		);

		m_debugPreviewContainer.SetActive(false);

		Transform container = m_debugPreviewContainer.transform;
		container.SetParent(m_owner, false);

		for (int x = 0; x < m_width; x++) {

			for (int z = 0; z < m_height; z++) {

				GameObject preview = UnityEngine.Object.Instantiate(
					m_debugPreviewPrefab,
					GridToWorld(x, z),
					m_owner.rotation,
					container
				);

				if (preview.TryGetComponent(out GridDebugObject debug)) {
					debug.SetGridObject(m_gridObjectArray[x, z]);
				}

			}

		}

		m_debugPreviewContainer.SetActive(true);
	
	}

	public Vector3 GridToWorld(int x, int z) {

		Vector3 localCenter = new Vector3(
			(x + 0.5f) * m_cellSize,
			0.0f,
			(z + 0.5f) * m_cellSize
		);

		return m_owner.TransformPoint(localCenter);

	}

	public Vector2Int WorldToGrid(Vector3 worldPosition) {
		Vector2 coordinates = WorldToGridCoordinates(worldPosition);

		return new Vector2Int(
			Mathf.FloorToInt(coordinates.x),
			Mathf.FloorToInt(coordinates.y)
		);

	}

	public Vector2 WorldToGridCoordinates(Vector3 worldPosition) {
		Vector3 local = m_owner.InverseTransformPoint(worldPosition);
		return new Vector2(local.x / m_cellSize, local.z / m_cellSize);
	}

	public bool TryGetGridObject(Vector2Int position, out GridObject gridObject) {

		gridObject = null;

		if (!m_isInitialized)
			return false;

		if (m_gridObjectArray == null || !IsValidGridPosition(position))
			return false;

		gridObject = m_gridObjectArray[position.x, position.y];
		return true;

	}

	internal void CopyUnits(List<Unit> results) {

		results.Clear();
		if (!IsInitialized)
			return;

		foreach (GridObject cell in m_gridObjectArray)
			cell.AppendUnitsTo(results);

	}

	public bool IsValidGridPosition(Vector2Int position) {
		return position.x >= 0 &&
			   position.x < m_width &&
			   position.y >= 0 &&
			   position.y < m_height;
	}

}
