using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;
using Sisus.Init;

[DisallowMultipleComponent]
[Service(LoadScene = "PreloadScene")]
public sealed class FloatingHealthNumbersProvider : MonoBehaviour {

	[SerializeField] private FloatingHealthNumbersPresenter m_numberPrefab;
	[SerializeField, Min(0f)] private float m_spawnHeight = 1f;
	[SerializeField, Min(0f)] private float m_spawnSpread = 0.15f;
	[SerializeField, Min(0f)] private float m_riseDistance = 0.8f;
	[FormerlySerializedAs("m_duration")]
	[SerializeField, Min(0.01f)] private float m_moveDuration = 0.6f;
	[SerializeField, Min(0f)] private float m_holdDuration = 0.3f;

	private readonly System.Random m_spawnRandom = new();
	private readonly List<(Vector3 Position, int HealthDelta)> m_pendingNumbers = new();
	private readonly List<ActiveNumber> m_activeNumbers = new();
	private ObjectPool<FloatingHealthNumbersPresenter> m_pool;

	private struct ActiveNumber {
		
		public readonly FloatingHealthNumbersPresenter Presenter;
		public readonly Vector3 SpawnPosition;
		public float Elapsed;

		public ActiveNumber(FloatingHealthNumbersPresenter presenter, Vector3 spawnPosition) {
			Presenter = presenter;
			SpawnPosition = spawnPosition;
			Elapsed = 0f;
		}

	}

	private void Awake() {
		
		if (m_numberPrefab == null) {
			
			Debug.LogError(
				"Assign the floating health number prefab.", 
				this
			);

			enabled = false;
			return;

		}

		m_pool = new ObjectPool<FloatingHealthNumbersPresenter>(
			createFunc: CreateNumber,
			actionOnRelease: number => number.gameObject.SetActive(false),
			actionOnDestroy: number => Destroy(number.gameObject),
			defaultCapacity: 8,
			maxSize: 32
		);

	}

	internal void Show(Unit unit, int healthDelta) {
		
		if (!isActiveAndEnabled || unit == null || healthDelta == 0)
			return;

		Transform anchor = unit.TargetPoint != null ? unit.TargetPoint : unit.transform;
		Vector3 spawnPosition = anchor.position + Vector3.up * m_spawnHeight;
		if (m_spawnSpread > 0f) {
			float offsetX = Mathf.Lerp(-m_spawnSpread, m_spawnSpread, (float)m_spawnRandom.NextDouble());
			float offsetZ = Mathf.Lerp(-m_spawnSpread, m_spawnSpread, (float)m_spawnRandom.NextDouble());
			spawnPosition += new Vector3(offsetX, 0f, offsetZ);
		}

		m_pendingNumbers.Add((spawnPosition, healthDelta));

	}

	private void LateUpdate() {
		
		if (m_activeNumbers.Count == 0 && m_pendingNumbers.Count == 0)
			return;

		AnimateNumbers(Time.deltaTime);

		foreach (var request in m_pendingNumbers)
			SpawnNumber(request.Position, request.HealthDelta);

		m_pendingNumbers.Clear();

	}

	private FloatingHealthNumbersPresenter CreateNumber() {
		FloatingHealthNumbersPresenter number = Instantiate(m_numberPrefab, transform);
		number.gameObject.SetActive(false);
		return number;
	}

	private void SpawnNumber(Vector3 position, int healthDelta) {
		
		FloatingHealthNumbersPresenter number = m_pool.Get();
		bool isHealing = healthDelta > 0;
		string prefix = isHealing ? "+" : "-";

		number.transform.position = position;
		number.Bind(prefix + Mathf.Abs(healthDelta), isHealing);
		number.gameObject.SetActive(true);
		
		m_activeNumbers.Add(new ActiveNumber(number, position));

	}

	private void AnimateNumbers(float deltaTime) {
		
		float moveDuration = Mathf.Max(0.01f, m_moveDuration);
		float lifetime = moveDuration + Mathf.Max(0f, m_holdDuration);
		
		for (int i = m_activeNumbers.Count - 1; i >= 0; i--) {
		
			ActiveNumber number = m_activeNumbers[i];
			bool isMoving = number.Elapsed < moveDuration;
			number.Elapsed += deltaTime;

			if (isMoving) {
				number.Elapsed = Mathf.Min(number.Elapsed, moveDuration);
				float remaining = 1f - number.Elapsed / moveDuration;
				float rise = m_riseDistance * (1f - remaining * remaining);
				number.Presenter.transform.position = number.SpawnPosition + Vector3.up * rise;
			}
			
			if (number.Elapsed >= lifetime) {
				m_pool.Release(number.Presenter);
				m_activeNumbers.RemoveAt(i);
				continue;
			}

			m_activeNumbers[i] = number;

		}

	}

	private void OnDisable() {
		
		m_pendingNumbers.Clear();
		
		foreach (ActiveNumber number in m_activeNumbers)
			m_pool.Release(number.Presenter);

		m_activeNumbers.Clear();

	}

	private void OnDestroy() {
		m_pool?.Clear();
	}
}
