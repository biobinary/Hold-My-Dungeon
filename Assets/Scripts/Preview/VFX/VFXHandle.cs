
using System.Collections.Generic;
using UnityEngine;

public sealed class VFXHandle {
	
	private readonly List<GameObject> instances = new();
	
	private bool stopped;

	internal void Add(GameObject instance) {
		
		if (instance == null)
			return;

		if (stopped) {
			StopInstance(instance);
			return;
		}

		instances.Add(instance);

	}

	public void Stop() {
		
		if (stopped)
			return;

		stopped = true;

		foreach (var instance in instances)
			StopInstance(instance);

		instances.Clear();
	
	}

	private static void StopInstance(GameObject instance) {
	
		if (instance == null)
			return;

		if (instance.TryGetComponent<VFXLifetime>(out var lifetime)) {
			lifetime.Stop();

		} else {
			Object.Destroy(instance);
		
		}

	}

}
