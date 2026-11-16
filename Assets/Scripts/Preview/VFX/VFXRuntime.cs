using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

[Service]
public sealed class VFXRuntime {

	public VFXHandle Play(VFXSpawnRequest request) {

		VFXHandle handle = new();

		GameObject instance = Spawn(request);

		if (instance != null)
			handle.Add(instance);

		return handle;

	}

	public VFXHandle PlayBatch(
		IReadOnlyList<VFXSpawnRequest> requests) {

		VFXHandle handle = new();

		if (requests == null)
			return handle;

		foreach (VFXSpawnRequest request in requests) {

			GameObject instance = Spawn(request);

			if (instance != null)
				handle.Add(instance);

		}

		return handle;

	}

	private GameObject Spawn(VFXSpawnRequest request) {

		if (request.Prefab == null)
			return null;

		GameObject instance = Object.Instantiate(
			request.Prefab,
			request.Position,
			request.Rotation
		);

		instance.transform.localScale = Vector3.Scale(
			instance.transform.localScale,
			request.Scale
		);

		if (request.Parent != null)
			instance.transform.SetParent(request.Parent, true);

		return instance;

	}

}
