using UnityEngine;
using Sisus.Init;

public class GridLevel : MonoBehaviour<GridSystem> {

	[Header("Settings")]
	[SerializeField] private GridMapDefinition m_gridMapData;
	[SerializeField] private bool m_showGridDebug = true;

	private GridSystem m_gridSystem;
	private GridMap m_registeredGridMap;

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	private void OnEnable() {

		if (m_gridSystem == null)
			return;

		if (m_gridMapData == null) {
			Debug.LogError("GridLevel requires a GridMapDefinition.", this);
			return;
		}

		m_registeredGridMap = m_gridSystem.RegisterNewGridMap(transform, m_gridMapData);
		UpdateDebugPreview();

	}

	private void OnDisable() {

		if (m_gridSystem != null && m_registeredGridMap != null)
			m_gridSystem.ClearGridMap(m_registeredGridMap);

		m_registeredGridMap = null;

	}

	private void OnValidate() {
	
		if (!Application.isPlaying)
			return;

		UpdateDebugPreview();

	}

	private void UpdateDebugPreview() {

		if (m_gridSystem == null || m_registeredGridMap == null ||
			!ReferenceEquals(m_registeredGridMap, m_gridSystem.GridMap))
			return;

		if(m_showGridDebug)
			m_gridSystem.ShowDebugPreview();
		else
			m_gridSystem.HideDebugPreview();

	}

}
