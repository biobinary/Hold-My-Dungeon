using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class GridEnemyPreviewView : MonoBehaviour {

	[Header("References")]
	[SerializeField] private GridMarker m_gridMarkerPrefab;
	[SerializeField, Min(0f)] private float m_surfaceOffset = 0.03f;

	[Header("Colors")]
	[SerializeField] private Color m_borderColor = new(1f, 0.1f, 0.1f, 1f);
	[SerializeField] private Color m_fillColor = new(1f, 0.35f, 0.35f, 1f);

	private IObjectPool<GridMarker> m_markerPool;
	private readonly List<GridMarker> m_activeMarkers = new();

	private void Awake() {

		if (m_gridMarkerPrefab == null) {
			Debug.LogError("Enemy grid preview requires a GridMarker prefab.", this);
			enabled = false;
			return;
		}

		m_markerPool = new ObjectPool<GridMarker>(
			createFunc: CreateMarker,
			actionOnRelease: ReleaseMarker,
			actionOnDestroy: DestroyMarker,
			defaultCapacity: 16,
			maxSize: 128
		);

	}

	public void ShowCells(
		IReadOnlyList<(Vector2Int GridPos, Vector3 WorldPos)> positions, 
		float cellSize) {

		if (!isActiveAndEnabled || m_markerPool == null)
			return;

		if (positions == null || cellSize <= 0f) {
			Clear();
			return;
		}

		int markerCount = positions.Count;
		ReleaseExtraMarkers(markerCount);

		while (m_activeMarkers.Count < markerCount)
			m_activeMarkers.Add(m_markerPool.Get());

		Vector3 surfaceOffset = Vector3.up * m_surfaceOffset;
		
		for (int i = 0; i < markerCount; i++) {
		
			var (gridPosition, worldPosition) = positions[i];
			
			GridMarker marker = m_activeMarkers[i];
			marker.Setup(gridPosition, worldPosition + surfaceOffset, cellSize);
			marker.SetColors(m_borderColor, m_fillColor);

			if (!marker.gameObject.activeSelf)
				marker.gameObject.SetActive(true);
		
		}

	}

	public void Clear() {
		ReleaseExtraMarkers(0);
	}

	private void ReleaseExtraMarkers(int countToKeep) {

		while (m_activeMarkers.Count > countToKeep) {
		
			int lastIndex = m_activeMarkers.Count - 1;
			GridMarker marker = m_activeMarkers[lastIndex];
			
			m_activeMarkers.RemoveAt(lastIndex);
			m_markerPool.Release(marker);
		
		}

	}

	private GridMarker CreateMarker() {
		GridMarker marker = Instantiate(m_gridMarkerPrefab, transform);
		marker.gameObject.SetActive(false);
		return marker;
	}

	private void ReleaseMarker(GridMarker marker) {

		if (marker == null)
			return;

		marker.ResetVisuals();
		marker.gameObject.SetActive(false);

	}

	private void DestroyMarker(GridMarker marker) {
		if (marker != null)
			Destroy(marker.gameObject);
	}

	private void OnDisable() {
		Clear();
	}

	private void OnDestroy() {
		Clear();
		m_markerPool?.Clear();
	}

}
