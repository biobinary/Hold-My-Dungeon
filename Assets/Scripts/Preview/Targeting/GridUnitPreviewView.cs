using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class GridUnitPreviewView : MonoBehaviour {

	[Serializable]
	private struct FactionColorPreset {
		public UnitFaction Faction;
		public Color BorderColor;
		public Color FillColor;
	}

	[Header("References")]
	[SerializeField] private GridMarker m_gridMarkerPrefab;
	[SerializeField, Min(0f)] private float m_surfaceOffset = 0.03f;

	[Header("Colors")]
	[SerializeField] private FactionColorPreset[] m_factionColorPresets = Array.Empty<FactionColorPreset>();

	private readonly Dictionary<long, GridMarker> m_activeMarkers = new();
	private IObjectPool<GridMarker> m_markerPool;
	private long m_lastMarkerId = -1;

	private void Awake() {

		if (m_gridMarkerPrefab == null) {
			Debug.LogError("Unit grid preview requires a GridMarker prefab.", this);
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

	internal bool TryShowIndicator(
		Vector2Int gridPosition,
		Vector3 worldPosition,
		float cellSize,
		UnitFaction faction,
		out long id) {

		id = -1;

		if (!isActiveAndEnabled || m_markerPool == null || cellSize <= 0f)
			return false;

		if (!TryGetColorPreset(faction, out FactionColorPreset preset))
			return false;

		if (IsCellOccupied(gridPosition))
			return false;

		GridMarker marker = m_markerPool.Get();
		if (!TryApplyMarker(marker, gridPosition, worldPosition, cellSize, preset)) {
			m_markerPool.Release(marker);
			return false;
		}

		id = ++m_lastMarkerId;
		m_activeMarkers.Add(id, marker);
		marker.gameObject.SetActive(true);
		return true;

	}

	internal bool UpdateIndicator(
		long id,
		Vector2Int gridPosition,
		Vector3 worldPosition,
		float cellSize,
		UnitFaction faction) {

		if (!m_activeMarkers.TryGetValue(id, out GridMarker marker))
			return false;

		if (marker.GridPosition != gridPosition && IsCellOccupied(gridPosition)) {
			HideIndicator(id);
			return false;
		}

		if (cellSize <= 0f || !TryGetColorPreset(faction, out FactionColorPreset preset)) {
			HideIndicator(id);
			return false;
		}

		if (!TryApplyMarker(marker, gridPosition, worldPosition, cellSize, preset)) {
			HideIndicator(id);
			return false;
		}

		return true;

	}

	internal void HideIndicator(long id) {
		if (m_activeMarkers.Remove(id, out GridMarker marker))
			m_markerPool.Release(marker);
	}

	internal void Clear() {

		foreach (GridMarker marker in m_activeMarkers.Values)
			m_markerPool.Release(marker);

		m_activeMarkers.Clear();

	}

	private bool IsCellOccupied(Vector2Int gridPosition) {

		foreach (GridMarker marker in m_activeMarkers.Values) {
			if (marker.GridPosition == gridPosition)
				return true;
		}

		return false;

	}

	private bool TryGetColorPreset(UnitFaction faction, out FactionColorPreset preset) {

		foreach (FactionColorPreset candidate in m_factionColorPresets) {
			if (candidate.Faction != faction)
				continue;

			preset = candidate;
			return true;
		}

		preset = default;
		return false;

	}

	private bool TryApplyMarker(
		GridMarker marker,
		Vector2Int gridPosition,
		Vector3 worldPosition,
		float cellSize,
		FactionColorPreset preset) {

		marker.Setup(gridPosition, worldPosition + Vector3.up * m_surfaceOffset, cellSize, preset.Faction);
		if (!marker.enabled)
			return false;

		marker.SetColors(preset.BorderColor, preset.FillColor);
		return true;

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
		m_markerPool?.Clear();
	}

}
