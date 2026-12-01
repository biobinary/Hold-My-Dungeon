public sealed class PhaseBoltAction : ProjectileAction {

	public PhaseBoltAction(
		Unit actor,
		PhaseBoltAbilityDefinition definition,
		AbilityTarget abilityTarget,
		Projectile projectilePrefab,
		ProjectileConfiguration projectileConfiguration,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null)
		: base(actor, definition, abilityTarget, projectilePrefab, projectileConfiguration, abilityVFXController,
			abilitySFXController) {
	}

	protected override void OnUnitHit(Unit source, Unit target) {

		if (!source.IsOnGrid || !target.IsOnGrid)
			return;

		GridSystem grid = source.GridSystem;
		if (!ReferenceEquals(grid, target.GridSystem))
			return;

		UnitHealth health = target.UnitHealth;
		int healthBefore = health.Current;

		base.OnUnitHit(source, target);

		if (health == null || health.Current >= healthBefore)
			return;

		grid.TrySwapUnitPositions(source, target);

	}

}
