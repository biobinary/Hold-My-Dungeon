using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileAbilityDefinition", menuName = "Abilities/Definition/Projectile")]
public class ProjectileAbilityDefinition : AbilityDefinition {

	[Header("Projectile Properties")]
	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;

	[Header("Damage")]
	[SerializeField, Min(1)] private int m_baseDamage;
	[SerializeField] private DamageType m_damageType = DamageType.None;

	[Header("Status Effects")]
	[SerializeField] private List<StatusEffectDefinition> m_statusEffects = new();

	internal int BaseDamage => m_baseDamage;
	internal DamageType BaseDamageType => m_damageType;
	internal IReadOnlyList<StatusEffectDefinition> StatusEffects => m_statusEffects;
	protected Projectile ProjectilePrefab => m_projectilePrefab;
	protected ProjectileConfiguration FlightConfiguration => m_projectileConfiguration;

	internal bool HasValidProjectileConfiguration {
		
		get {
			
			if (m_projectilePrefab == null || !m_projectilePrefab.enabled)
				return false;

			if (!m_projectilePrefab.gameObject.activeSelf || StatusEffects == null)
				return false;

			if (BaseDamage <= 0)
				return false;

			return m_projectilePrefab.IsConfigurationValid(
				m_projectileConfiguration
			);

		}

	}

	public override IUnitAction CreateAction(
		Unit caster, 
		AbilityTarget target, 
		CombatManager combatManager,
		AbilityVFXController abilityVFXController = null,
		AbilitySFXController abilitySFXController = null) {
		
		IUnitAction projectileAction = new ProjectileAction(
			caster,
			this,
			target,
			m_projectilePrefab,
			m_projectileConfiguration,
			abilityVFXController,
			abilitySFXController: abilitySFXController
		);
		
		return new CastAction(
			projectileAction, 
			AnimationData, 
			abilityVFXController, 
			this,
			facingTarget: target,
			abilitySFXController: abilitySFXController
		);

	}

	public override bool TryGetEffect(out AbilityEffects abilityEffects) {

		abilityEffects = default;

		if (TargetRules.Selection != AbilityTargetSelection.SingleWorldTarget &&
			TargetRules.Selection != AbilityTargetSelection.MultiWorldTarget)
			return false;

		if (!HasValidProjectileConfiguration)
			return false;

		abilityEffects = new AbilityEffects(
			BaseDamage,
			0,
			BaseDamageType,
			StatusEffects
		);

		return true;

	}

}
