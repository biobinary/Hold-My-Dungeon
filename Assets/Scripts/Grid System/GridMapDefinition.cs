using UnityEngine;

[CreateAssetMenu(fileName = "GridMapDefinition", menuName = "Scriptable Objects/Grid Map Definition")]
public sealed class GridMapDefinition : ScriptableObject {

	[Header("Dimensions")]
	[SerializeField, Min(1)] private int m_width = 20;
	[SerializeField, Min(1)] private int m_height = 20;
	[SerializeField, Min(1)] private int m_cellSize = 1;

	[Header("Debug")]
	[SerializeField] private GameObject m_gridDebugPreviewPrefab;

	public int Width => m_width;
	public int Height => m_height;
	public int CellSize => m_cellSize;
	public GameObject GridDebugPreview => m_gridDebugPreviewPrefab;

	private void OnValidate() {
		m_width = Mathf.Max(1, m_width);
		m_height = Mathf.Max(1, m_height);
		m_cellSize = Mathf.Max(1, m_cellSize);
	}

}
