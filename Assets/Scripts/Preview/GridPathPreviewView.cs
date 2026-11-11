using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class GridPathPreviewView : MonoBehaviour {
	
	[Header("References")]
	[SerializeField] private GameObject m_gridMarkerPrefab;
	[SerializeField, Min(0f)] private float m_surfaceOffset = 0.02f;

	private const string ContainerName = "Grid Marker Container";

	private IObjectPool<GridMarker> m_gridMarkerPool;
	private Transform m_gridMarkerContainer;
	private GridMarker m_hoveredMarker;

	private readonly List<GridMarker> m_activeGridMarkers = new();

	private void Awake() {
		
		if (m_gridMarkerPrefab == null) {
			Debug.LogError("Grid highlight prefab is missing!", this);
			enabled = false;
			return;
		}

		if (!m_gridMarkerPrefab.TryGetComponent<GridMarker>(out _)) {
			Debug.LogError("Grid highlight prefab requires a GridMarker component!", this);
			enabled = false;
			return;
		}

		InitializePool();
	
	}

	private void InitializePool() {
		
		m_gridMarkerContainer = new GameObject(ContainerName).transform;
		m_gridMarkerContainer.SetParent(transform, false);

		m_gridMarkerPool = new ObjectPool<GridMarker>(
			createFunc: CreateGridMarker,
			actionOnGet: null,
			actionOnRelease: ReleaseGridMarker,
			actionOnDestroy: DestroyGridMarker,
			collectionCheck: true,
			defaultCapacity: 16,
			maxSize: 128
		);

	}

	public void ShowGridHighlight(
		IReadOnlyList<(Vector2Int GridPos, Vector3 WorldPos)> validPositions,
		float cellSize) {
		
		if (!isActiveAndEnabled || m_gridMarkerPool == null ||
			validPositions == null || validPositions.Count == 0 ||
			cellSize <= 0f) {
			Clear();
			return;
		}

		while (m_activeGridMarkers.Count > validPositions.Count) {
			
			int lastIndex = m_activeGridMarkers.Count - 1;
			GridMarker gridMarker = m_activeGridMarkers[lastIndex];

			m_activeGridMarkers.RemoveAt(lastIndex);
			m_gridMarkerPool.Release(gridMarker);

		}

		Vector3 targetScale = m_gridMarkerPrefab.transform.localScale * cellSize;

		for (int i = 0; i < validPositions.Count; i++) {

			var (gridPos, worldPos) = validPositions[i];
			GridMarker gridMarker;

			if(i < m_activeGridMarkers.Count) {
				gridMarker = m_activeGridMarkers[i];

			} else {
				gridMarker = m_gridMarkerPool.Get();
				m_activeGridMarkers.Add(gridMarker);

			}

			Vector3 targetPos = worldPos + Vector3.up * m_surfaceOffset;
			gridMarker.Setup(gridPos, targetPos, cellSize);
			
			if(!gridMarker.gameObject.activeSelf)
				gridMarker.gameObject.SetActive(true);

		}

	}

	public void SetHoveredCell(Vector2Int? gridPosition) {
		
		GridMarker nextMarker = null;

		if (isActiveAndEnabled && gridPosition.HasValue) {
			foreach (GridMarker gridMarker in m_activeGridMarkers) {
				if(gridMarker.GridPosition == gridPosition.Value) {
					nextMarker = gridMarker;
					break;
				}
			}
		}

		if (nextMarker != null && !nextMarker.isActiveAndEnabled)
			nextMarker = null;

		if (m_hoveredMarker == nextMarker) {
			
			if (nextMarker != null)
				nextMarker.SetHovered(true);
			
			return;

		}

		if (m_hoveredMarker != null)
			m_hoveredMarker.SetHovered(false);

		m_hoveredMarker = nextMarker;
		if (m_hoveredMarker != null)
			m_hoveredMarker.SetHovered(true);

	}

	public void Clear() {

		m_hoveredMarker = null;
		
		if (m_gridMarkerPool != null) {
		
			foreach (var gridMarker in m_activeGridMarkers) {
				m_gridMarkerPool.Release(gridMarker);
			}

		}

		m_activeGridMarkers.Clear();

	}

	private GridMarker CreateGridMarker() {
		
		GameObject gridMarker = Instantiate(
			m_gridMarkerPrefab,
			m_gridMarkerContainer
		);

		gridMarker.SetActive(false);
		return gridMarker.GetComponent<GridMarker>();
	
	}

	private void ReleaseGridMarker(GridMarker gridMarker) {
		
		if (gridMarker != null) {
			gridMarker.ResetVisuals();
			gridMarker.gameObject.SetActive(false);
		}

	}

	private void DestroyGridMarker(GridMarker gridMarker) {
		if (gridMarker != null)
			Destroy(gridMarker.gameObject);
	}

	private void OnDisable() {
		Clear();
	}

	private void OnDestroy() {
		Clear();
		m_gridMarkerPool?.Clear();
	}

}
