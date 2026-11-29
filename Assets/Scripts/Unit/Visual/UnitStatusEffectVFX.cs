using System.Collections.Generic;
using System.Linq;
using Sisus.Init;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UnitStatusEffectVFX : MonoBehaviour<VFXRuntime> {

	[Header("References")]
	[SerializeField] private UnitStatusEffects m_statusEffects;
	[SerializeField] private StatusEffectVFXRepository m_repository;

	[Header("Settings")]
	[SerializeField] private Transform m_anchor;

	private readonly Dictionary<StatusEffectInstance, VFXHandle> m_handles = new();
	private readonly List<StatusEffectInstance> m_removedEffects = new();

	private VFXRuntime m_runtime;

	protected override void Init(VFXRuntime runtime) {
		m_runtime = runtime;
	}

	private void OnEnable() {

		if (m_statusEffects == null)
			return;

		m_statusEffects.OnEffectsChanged += SyncVFX;
		SyncVFX();

	}

	private void OnDisable() {

		if (!ReferenceEquals(m_statusEffects, null))
			m_statusEffects.OnEffectsChanged -= SyncVFX;

		foreach (VFXHandle handle in m_handles.Values)
			handle.Stop();

		m_handles.Clear();

	}

	internal void PlayOneShot(GameObject prefab) {

		if (!isActiveAndEnabled || m_runtime == null || prefab == null)
			return;

		Transform anchor = m_anchor != null ? m_anchor : transform;
		VFXSpawnRequest request = new(
			prefab,
			anchor.position,
			anchor.rotation,
			Vector3.one
		);
		
		m_runtime.Play(request);

	}

	private void SyncVFX() {

		if (!isActiveAndEnabled || m_statusEffects == null)
			return;

		if (m_runtime == null || m_repository == null)
			return;

		IReadOnlyList<StatusEffectInstance> activeEffects =
			m_statusEffects.ActiveEffects;

		foreach (StatusEffectInstance effect in m_handles.Keys) {
			if (!activeEffects.Contains(effect))
				m_removedEffects.Add(effect);
		}

		foreach (StatusEffectInstance effect in m_removedEffects) {
			if (m_handles.Remove(effect, out VFXHandle handle))
				handle.Stop();
		}

		m_removedEffects.Clear();

		Transform anchor = m_anchor != null ? m_anchor : transform;

		foreach (StatusEffectInstance effect in activeEffects) {
			
			if (m_handles.ContainsKey(effect))
				continue;

			if (!m_repository.TryGetPrefab(effect.Definition, out GameObject prefab))
				continue;

			VFXSpawnRequest request = new(
				prefab,
				anchor.position,
				anchor.rotation,
				Vector3.one,
				anchor
			);

			m_handles.Add(effect, m_runtime.Play(request));
		
		}

	}

}
