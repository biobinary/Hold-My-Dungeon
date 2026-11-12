using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class AreaRingIndicatorView : MonoBehaviour {

	[SerializeField] private AreaRingIndicator m_indicatorPrefab;
	[SerializeField] private float m_surfaceOffset = 0.02f;
	[SerializeField] private Color m_validTargetColor = Color.green;
	[SerializeField] private Color m_invalidTargetColor = Color.red;

	private readonly Dictionary<long, AreaRingIndicator> m_activeIndicators = new();
	private IObjectPool<AreaRingIndicator> m_indicatorPool;
	private long m_lastIndicatorId = -1;

	private void Awake() {

		if (m_indicatorPrefab == null) {
			Debug.LogError("Area Ring Indicator prefab is missing!", this);
			enabled = false;
			return;
		}

		m_indicatorPool = new ObjectPool<AreaRingIndicator>(
			createFunc: CreateIndicator,
			actionOnRelease: indicator => indicator.gameObject.SetActive(false),
			actionOnDestroy: indicator => Destroy(indicator.gameObject),
			defaultCapacity: 16,
			maxSize: 128
		);

	}

	internal bool TryShowIndicator(Vector3 center, float radius, bool isValid, out long id) {

		id = -1;
		if (!isActiveAndEnabled || m_indicatorPool == null)
			return false;

		if (!IsValidArea(center, radius))
			return false;

		AreaRingIndicator indicator = m_indicatorPool.Get();
		if (!indicator.TrySetRadius(radius)) {
			m_indicatorPool.Release(indicator);
			return false;
		}

		Color ringColor = isValid ? m_validTargetColor : m_invalidTargetColor;

		indicator.transform.position = center + Vector3.up * m_surfaceOffset;
		indicator.SetTargetColor(ringColor);

		id = ++m_lastIndicatorId;
		m_activeIndicators.Add(id, indicator);
		indicator.gameObject.SetActive(true);
		
		return true;

	}

	internal void ShowIndicator(long id, Vector3 center, float radius, bool isValid) {

		if (!m_activeIndicators.TryGetValue(id, out AreaRingIndicator indicator))
			return;

		if (!IsValidArea(center, radius) || !indicator.TrySetRadius(radius)) {
			HideIndicator(id);
			return;
		}

		Color ringColor = isValid ? m_validTargetColor : m_invalidTargetColor;

		indicator.transform.position = center + Vector3.up * m_surfaceOffset;
		indicator.SetTargetColor(ringColor);

	}

	internal void HideIndicator(long id) {

		if (m_activeIndicators.Remove(id, out AreaRingIndicator indicator))
			m_indicatorPool.Release(indicator);

	}

	internal void Clear() {

		foreach (AreaRingIndicator indicator in m_activeIndicators.Values)
			m_indicatorPool.Release(indicator);

		m_activeIndicators.Clear();

	}

	private AreaRingIndicator CreateIndicator() {

		AreaRingIndicator indicator = Instantiate(m_indicatorPrefab, transform);
		indicator.gameObject.SetActive(false);
		return indicator;

	}

	private static bool IsValidArea(Vector3 center, float radius) {

		if (!AreaRingIndicator.IsValidRadius(radius))
			return false;

		return IsFinite(center.x) && IsFinite(center.y) && IsFinite(center.z);

	}

	private static bool IsFinite(float value) {
		return !float.IsNaN(value) && !float.IsInfinity(value);
	}

	private void OnDisable() {
		Clear();
	}

	private void OnDestroy() {
		m_indicatorPool?.Clear();
	}

}
