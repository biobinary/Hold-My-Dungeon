using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class VFXLifetime : MonoBehaviour {
	
	[Header("Lifetime")]
	[SerializeField] private bool autoDestroyOnFinish = true;

	private ParticleSystem[] particles;
	private Coroutine cleanupRoutine;

	private bool stopRequested;

	private void Awake() {
		particles = GetComponentsInChildren<ParticleSystem>(true);
	}

	private void Start() {
		
		if (autoDestroyOnFinish)
			StartCleanup();

	}

	public void Stop() {
		
		if (stopRequested)
			return;

		stopRequested = true;
		transform.SetParent(null, true);

		if (particles.Length == 0) {
			Destroy(gameObject);
			return;
		}

		foreach (var particle in particles) {
	
			if (particle == null)
				continue;

			var stopBehavior = particle.main.ringBufferMode == ParticleSystemRingBufferMode.Disabled
				? ParticleSystemStopBehavior.StopEmitting
				: ParticleSystemStopBehavior.StopEmittingAndClear;

			particle.Stop(
				withChildren: false, 
				stopBehavior: stopBehavior
			);

		}

		StartCleanup();
	
	}

	private void StartCleanup() {
	
		if (cleanupRoutine != null)
			return;

		cleanupRoutine = StartCoroutine(
			WaitUntilFinished()
		);

	}

	private IEnumerator WaitUntilFinished() {
		
		yield return null;

		while (HasAliveParticles()) {
			yield return null;
		}

		Destroy(gameObject);

	}

	private bool HasAliveParticles() {
		
		foreach (var particle in particles) {
		
			if (particle == null)
				continue;

			if (particle.IsAlive(true))
				return true;
		
		}

		return false;

	}

}
