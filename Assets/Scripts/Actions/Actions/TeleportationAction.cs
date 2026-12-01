using System.Collections;
using UnityEngine;

public class TeleportationAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly UnitVFXAnchors m_vfxAnchors;
	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public TeleportationAction(
		Unit actor, 
		AbilityDefinition definition, 
		AbilityTarget target, 
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;
		m_vfxAnchors = m_actor.GetComponent<UnitVFXAnchors>();

	}

	private void PlayReleaseVFX() {
		
		if (m_vfxAnchors == null || m_abilityVFXController == null)
			return;

		AbilityVFXContext context = m_vfxAnchors
			.CreateContext();

		m_abilityVFXController.PlayRelease(
			m_definition.VFXProfile, 
			context
		);

	}

	private void PlayImpactVFX() {

		if (m_vfxAnchors == null || m_abilityVFXController == null)
			return;

		AbilityVFXContext context = m_vfxAnchors
			.CreateContext();

		m_abilityVFXController.PlayImpact(
			m_definition.VFXProfile,
			context
		);

	}

	public bool TryPrepare() =>
		AbilityTargetValidator.IsSelectionValid(
			m_definition, 
			m_actor, 
			m_target
		);

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		Vector2Int targetGridPos = m_target.GridCell.gridPosition;
		GridSystem grid = m_actor.GridSystem;
		
		if(!grid.TryGetWorldPosition(targetGridPos, out Vector3 worldPosition))
			yield break;

		PlayReleaseVFX();

		UnitMotor unitMotor = m_actor.UnitMotor;
		if (unitMotor != null)
			unitMotor.Teleport(worldPosition);
		else
			m_actor.transform.position = worldPosition;

		PlayImpactVFX();

		Transform impactAnchor = m_actor != null ? m_actor.transform : null;
		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, worldPosition, impactAnchor);
		yield break;

	}

}
