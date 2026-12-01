using UnityEngine;

[CreateAssetMenu(
	fileName = "DarkReaverAbilityDefinition",
	menuName = "Abilities/Definition/Dark Reaver")]
public class DarkReaverAbilityDefinition : AbilityDefinition {

	[Header("Melee Properties")]
	[SerializeField, Min(1)] private int m_baseDamage = 10;

	[Header("Projectile Properties")]
	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;

	[Header("Chain Properties")]
	[SerializeField, Min(0)] private int m_maxJumps = 3;
	[SerializeField, Min(0f)] private float m_nearDistance = 6f;

	public int MaxJumps => m_maxJumps;
	public float NearDistance => m_nearDistance;
	internal int BaseDamage => m_baseDamage;

	internal bool HasValidConfiguration {
		
		get {
		
			if (TargetRules?.Selection != AbilityTargetSelection.SingleUnit)
				return false;

			if (BaseDamage <= 0 || MaxJumps < 0)
				return false;

			if (MaxJumps == 0)
				return true;

			if (!(NearDistance > 0f) || float.IsInfinity(NearDistance))
				return false;

			if (m_projectilePrefab == null || !m_projectilePrefab.enabled)
				return false;

			return m_projectilePrefab.gameObject.activeSelf &&
				m_projectilePrefab.IsConfigurationValid(m_projectileConfiguration);

		}

	}

	public override IUnitAction CreateAction(
		Unit caster,
		AbilityTarget target,
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {

		IUnitAction action = new DarkReaverAction(
			caster,
			this,
			target,
			m_projectilePrefab,
			m_projectileConfiguration,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);

		return new CastAction(
			action,
			AnimationData,
			abilityVFXController,
			this,
			facingTarget: target,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {
		
		abilityEffects = default;

		if (!HasValidConfiguration)
			return false;

		abilityEffects = new AbilityEffects(
			BaseDamage, 
			0, 
			DamageType.None, 
			null
		);
		
		return true;

	}

}
