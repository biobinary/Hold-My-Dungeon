using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class TargetingLineView : MonoBehaviour {

	[SerializeField] private LineRenderer m_linePrefab;

	[Header("Target Line")]
	[SerializeField, Min(3)] private int m_targetLinePointCount = 5;
	[SerializeField] private Color m_validTargetColor = Color.green;
	[SerializeField] private Color m_invalidTargetColor = Color.red;

	private readonly Dictionary<long, LineRenderer> m_activeLines = new();
	private IObjectPool<LineRenderer> m_linePool;
	private long m_lastLineId = -1;

	private readonly GradientColorKey[] m_targetLineColorKeys = new GradientColorKey[2];
	private Gradient m_targetLineGradient;
	private Color m_targetLineColor;

	private void Awake() {

		if (m_linePrefab == null) {
			Debug.LogError("Line Renderer prefab is missing!", this);
			enabled = false;
			return;
		}

		m_linePool = new ObjectPool<LineRenderer>(
			createFunc: CreateLine,
			actionOnRelease: line => line.gameObject.SetActive(false),
			actionOnDestroy: line => Destroy(line.gameObject),
			defaultCapacity: 16,
			maxSize: 128
		);

	}

	internal bool TryShowLine(Vector3 start, Vector3 end, bool isValid, out long id) {

		id = -1;

		if (!isActiveAndEnabled || m_linePool == null)
			return false;

		Color color = isValid ? m_validTargetColor : m_invalidTargetColor;
		int pointCount = Mathf.Max(3, m_targetLinePointCount);

		LineRenderer line = m_linePool.Get();

		line.useWorldSpace = true;
		line.positionCount = pointCount;

		for (int i = 0; i < pointCount; i++) {
			float t = (float)i / (pointCount - 1);
			line.SetPosition(i, Vector3.Lerp(start, end, t));
		}

		UpdateTargetLineGradient(color, line);

		line.gameObject.SetActive(true);
		line.enabled = true;

		id = ++m_lastLineId;
		m_activeLines.Add(id, line);

		return true;

	}

	internal void ShowLine(long id, Vector3 start, Vector3 end, bool isValid) {

		if (!m_activeLines.TryGetValue(id, out LineRenderer line))
			return;

		Color color = isValid ? m_validTargetColor : m_invalidTargetColor;
		int pointCount = Mathf.Max(3, m_targetLinePointCount);

		line.useWorldSpace = true;
		line.positionCount = pointCount;

		for (int i = 0; i < pointCount; i++) {
			float t = (float)i / (pointCount - 1);
			line.SetPosition(i, Vector3.Lerp(start, end, t));
		}

		UpdateTargetLineGradient(color, line);

	}

	internal void HideLine(long id) {

		if (m_activeLines.Remove(id, out LineRenderer line))
			m_linePool.Release(line);

	}

	internal void Clear() {

		foreach (LineRenderer line in m_activeLines.Values)
			m_linePool.Release(line);

		m_activeLines.Clear();

	}

	private LineRenderer CreateLine() {

		LineRenderer line = Instantiate(m_linePrefab, transform);
		line.gameObject.SetActive(false);
		return line;

	}

	private void OnDisable() {
		Clear();
	}

	private void OnDestroy() {
		m_linePool?.Clear();
	}

	private void UpdateTargetLineGradient(Color color, LineRenderer line) {

		if (m_targetLineGradient == null) {
			m_targetLineGradient = new Gradient();
			m_targetLineGradient.SetAlphaKeys(new[] {
				new GradientAlphaKey(0.0f, 0.0f),
				new GradientAlphaKey(1.0f, 0.15f),
				new GradientAlphaKey(1.0f, 0.85f),
				new GradientAlphaKey(0.25f, 1.0f)
			});

		} else if (m_targetLineColor.Equals(color)) {
			return;
		
		}

		m_targetLineColor = color;
		m_targetLineColorKeys[0] = new GradientColorKey(color, 0.0f);
		m_targetLineColorKeys[1] = new GradientColorKey(color, 1.0f);
		m_targetLineGradient.SetColorKeys(m_targetLineColorKeys);
		
		line.colorGradient = m_targetLineGradient;

	}

}
