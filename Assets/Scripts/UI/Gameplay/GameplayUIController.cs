using Sisus.Init;
using UnityEngine;
using UnityEngine.UIElements;

public class GameplayUIController : MonoBehaviour<
	UnitSelectionController, 
	PlayerInteractionController, 
	ActionExecutor, 
	CombatManager,
	GlobalState> {

	[Header("References")]
	[SerializeField] private PanelRenderer m_panelRenderer;
	[SerializeField] private WaveProgression m_waveProgression;

	private UnitSelectionController m_selectionController;
	private PlayerInteractionController m_interactionController;
	private ActionExecutor m_actionExecutor;
	private CombatManager m_combatManager;
	private GlobalState m_globalState;

	[Header("Visual Templates")]
	[SerializeField] private VisualTreeAsset m_actionPointIndicatorTemplate;
	[SerializeField] private VisualTreeAsset m_statusEffectRowTemplate;

	[Header("Turn Panel")]
	[SerializeField, Min(0f)] private float m_turnPanelHoldDuration = 0.3f;
	[SerializeField, Range(0.01f, 1.0f)] private float m_scaleInDurationRatio = 0.2f;
	[SerializeField, Min(0f)] private float m_turnPanelSlideDuration = 0.45f;

	private AbilityHotbarPresenter m_abilityHotbarPresenter;
	private TurnSystemPresenter m_turnSystemPresenter;
	private PlayerInfoPresenter m_playerInfoPresenter;
	private UnitStatusEffectPresenter m_statusEffectPresenter;
	private EnemySpawnCountdownPresenter m_enemySpawnCountdownPresenter;
	private UpgradePanelPresenter m_upgradePanelPresenter;

	protected override void Init(
		UnitSelectionController selectionController,
		PlayerInteractionController interactionController, 
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		GlobalState globalState) {

		m_selectionController = selectionController;
		m_interactionController = interactionController;
		m_actionExecutor = actionExecutor;
		m_combatManager = combatManager;
		m_globalState = globalState;

	}

	private void OnEnable() {

		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReaload);

	}

	private void OnDisable() {

		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReaload);

		DisposePresenters();

	}

	private void InitializeUpgradePanel(VisualElement root) {

		if (root == null || m_waveProgression == null)
			return;

		if (!UpgradePanelView.TryCreate(root, out UpgradePanelView view))
			return;

		m_upgradePanelPresenter = new UpgradePanelPresenter(
			m_waveProgression,
			view
		);

	}

	private void InitializeAbilityHotbar(VisualElement root) {

		if (root == null || m_selectionController == null || m_interactionController == null ||
			m_actionExecutor == null || m_combatManager == null)
			return;

		VisualElement abilityBarRoot = root.Q<VisualElement>(
			"AbilityBar"
		);

		VisualElement nextButtonRoot = root.Q<VisualElement>(
			"NextButton"
		);
		
		VisualElement previousButtonRoot = root.Q<VisualElement>(
			"PreviousButton"
		);

		VisualElement endTurnButtonRoot = root.Q<VisualElement>(
			"EndTurnButton"
		);

		Button nextButton = nextButtonRoot as Button ?? nextButtonRoot?.Q<Button>();
		Button prevButton = previousButtonRoot as Button ?? previousButtonRoot?.Q<Button>();
		Button endTurnButton = endTurnButtonRoot as Button ?? endTurnButtonRoot?.Q<Button>();

		if (abilityBarRoot == null || 
			nextButton == null || 
			prevButton == null ||
			endTurnButton == null) {
			
			Debug.LogError(
				"Ability hotbar missing one or more components", 
				this
			);
			
			return;

		}

		AbilityTooltipView.TryCreate(
			root.Q<VisualElement>("AbilityTooltip"),
			out AbilityTooltipView tooltipView
		);

		AbilityHotbarView abilityHotbarView = new AbilityHotbarView(
			abilityBarRoot,
			nextButton, 
			prevButton,
			endTurnButton,
			tooltipView
		);

		m_abilityHotbarPresenter = new AbilityHotbarPresenter(
			m_selectionController, 
			m_interactionController,
			m_actionExecutor,
			m_combatManager,
			abilityHotbarView
		);
		
		m_abilityHotbarPresenter.OnAbilitySelected += OnAbilitySelected;
		m_abilityHotbarPresenter.SetSelectedAbility(m_interactionController.ActiveAbility);

	}

	private void InitializeTurnSystem(VisualElement root) {

		if (root == null || m_combatManager == null)
			return;

		VisualElement turnStatusPanel = root.Q<VisualElement>(
			"TurnStatusPanel"
		);

		if (turnStatusPanel == null) {
			
			Debug.LogError(
				"Turn System Indicator missing one or more components", 
				this
			);
			
			return;

		}

		TurnSystemView turnSystemView = new TurnSystemView(
			turnStatusPanel,
			m_turnPanelHoldDuration,
			m_turnPanelSlideDuration,
			m_scaleInDurationRatio
		);

		m_turnSystemPresenter = new TurnSystemPresenter(
			m_combatManager,
			turnSystemView
		);

	}

	private void InitializePlayerInfo(VisualElement root) {

		if (root == null || m_selectionController == null || m_interactionController == null)
			return;

		VisualElement container = root.Q<VisualElement>(
			"ActionPointsContainer"
		);

		ProgressBar healthBar = root.Q<ProgressBar>(
			"HealthBar"
		);

		if (container == null || m_actionPointIndicatorTemplate == null || healthBar == null) {
			
			Debug.LogError(
				"Player Info Panel missing one or more components",
				this
			);

			return;

		}

		ActionPointIndicatorsView APIndicatorView = new(
			m_actionPointIndicatorTemplate,
			container
		);

		UnitHealthView playerUnitHealthView = new(healthBar);

		m_playerInfoPresenter = new PlayerInfoPresenter(
			m_selectionController,
			m_interactionController,
			APIndicatorView,
			playerUnitHealthView
		);

	}

	private void InitializeUnitStatusEffect(VisualElement root) {

		if (root == null || m_interactionController == null)
			return;

		TemplateContainer statusEffectPanel = root.Q<TemplateContainer>("StatusEffectPanel");
		
		if (statusEffectPanel == null || m_statusEffectRowTemplate == null) {
			Debug.LogError("Status Effect Panel or row template is missing.", this);
			return;
		}

		ScrollView statusEffectScroll = statusEffectPanel.Q<ScrollView>(
			"StatusEffectScroll"
		);

		VisualElement emptyPanel = statusEffectPanel.Q<VisualElement>(
			"NoStatusPanel"
		);
		
		VisualElement closeButtonRoot = statusEffectPanel.Q<VisualElement>(
			"CloseButton"
		);
		
		Button closeButton = closeButtonRoot as Button ?? closeButtonRoot?.Q<Button>();
		
		if (statusEffectScroll == null || emptyPanel == null || closeButton == null) {
			
			Debug.LogError(
				"Status Effect Panel is missing its scroll view, empty state, or Close button.", 
				this
			);
			
			return;

		}

		UnitStatusEffectView statusEffectView = new(
			statusEffectPanel,
			statusEffectScroll,
			emptyPanel,
			closeButton,
			m_statusEffectRowTemplate
		);
		
		m_statusEffectPresenter = new UnitStatusEffectPresenter(
			m_interactionController,
			statusEffectView
		);

	}

	private void InitializeEnemySpawnCountdown(VisualElement root) {
		
		if (root == null)
			return;

		TemplateContainer panel = root.Q<TemplateContainer>("EnemySpawnCountdownSlot");
		Label timeLabel = panel?.Q<Label>("EnemySpawnCountdownTime");
		
		if (panel == null || timeLabel == null) {
			
			Debug.LogWarning(
				"Enemy spawn countdown panel or time label is missing.", 
				this
			);
			
			return;

		}

		m_enemySpawnCountdownPresenter = new EnemySpawnCountdownPresenter(
			m_globalState,
			panel,
			timeLabel
		);

	}

	private void DisposePresenters() {
		
		if (m_abilityHotbarPresenter != null)
			m_abilityHotbarPresenter.OnAbilitySelected -= OnAbilitySelected;

		m_abilityHotbarPresenter?.Dispose();
		m_abilityHotbarPresenter = null;

		m_turnSystemPresenter?.Dispose();
		m_turnSystemPresenter = null;

		m_playerInfoPresenter?.Dispose();
		m_playerInfoPresenter = null;

		m_statusEffectPresenter?.Dispose();
		m_statusEffectPresenter = null;

		m_enemySpawnCountdownPresenter?.Dispose();
		m_enemySpawnCountdownPresenter = null;

		m_upgradePanelPresenter?.Dispose();
		m_upgradePanelPresenter = null;

	}

	private void OnAbilitySelected(AbilityInstance abilityInstance) {
		
		if (m_interactionController != null && m_interactionController.isActiveAndEnabled)
			m_interactionController.SetActiveAbility(abilityInstance);

	}

	private void OnUIReaload(
		PanelRenderer renderer,
		VisualElement root,
		int version) {

		DisposePresenters();
		
		if (!isActiveAndEnabled)
			return;

		if (root != null) {
			
			root.pickingMode = PickingMode.Ignore;
			
			InitializeAbilityHotbar(root);
			InitializeTurnSystem(root);
			InitializePlayerInfo(root);
			InitializeUnitStatusEffect(root);
			InitializeEnemySpawnCountdown(root);
			InitializeUpgradePanel(root);

		}

	}

}
