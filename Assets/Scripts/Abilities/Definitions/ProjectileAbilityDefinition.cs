using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileAbilityDefinition", menuName = "Abilities/Definition/Projectile")]
public class ProjectileAbilityDefinition : AbilityDefinition {

	[Header("Projectile Properties")]
	[SerializeField] private Projectile m_projectilePrefab;
	[SerializeField] private ProjectileConfiguration m_projectileConfiguration;

	internal int BaseDamage => m_projectileConfiguration.BaseDamage;
	internal DamageType BaseDamageType => m_projectileConfiguration.DamageType;
	internal IReadOnlyList<StatusEffectDefinition> StatusEffects => m_projectileConfiguration.StatusEffects;

	internal bool HasValidProjectileConfiguration {
		
		get {
			
			if (m_projectilePrefab == null || !m_projectilePrefab.enabled)
				return false;

			if (!m_projectilePrefab.gameObject.activeSelf || StatusEffects == null)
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
		AbilityVFXController abilityVFXController = null) {
		
		IUnitAction projectileAction = new ProjectileAction(
			caster,
			this,
			target,
			m_projectilePrefab,
			m_projectileConfiguration,
			abilityVFXController
		);
		
		return new CastAction(
			projectileAction, 
			AnimationData, 
			abilityVFXController, 
			this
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
