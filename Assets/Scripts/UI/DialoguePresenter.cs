using System;
using UnityEngine;
using UnityEngine.UIElements;
using Sisus.Init;

public sealed class DialoguePresenter : MonoBehaviour<AudioManager> {

	[SerializeField] private PanelRenderer m_panelRenderer;

	private VisualElement m_root;
	private Label m_dialogueText;
	private Button m_continueButton;
	private DialogueSequence m_sequence;
	private Action m_onCompleted;
	private int m_lineIndex;

	private const string m_dialogueContinueSFX = "UI.Dialogue.Continue";

	public bool IsReady => (
		isActiveAndEnabled && 
		m_root != null &&
		m_dialogueText != null && 
		m_continueButton != null
	);

	public bool IsPlaying => m_sequence != null;

	private AudioManager m_audioManager;

	protected override void Init(AudioManager audioManager) {
		m_audioManager = audioManager;
	}

	private void OnEnable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.RegisterUIReloadCallback(OnUIReload);

	}

	private void OnDisable() {
		
		if (m_panelRenderer != null)
			m_panelRenderer.UnregisterUIReloadCallback(OnUIReload);

		Cancel();
		UnbindView();

	}

	public bool TryPlay(DialogueSequence sequence, Action onCompleted) {
		
		if (!IsReady || IsPlaying)
			return false;

		if (sequence == null || sequence.Count == 0)
			return false;

		m_sequence = sequence;
		m_onCompleted = onCompleted;
		m_lineIndex = 0;
		
		ShowCurrentLine();
		
		return true;

	}

	public void Cancel() {
		
		m_sequence = null;
		m_onCompleted = null;
		m_lineIndex = 0;

		if (m_root != null)
			m_root.style.display = DisplayStyle.None;

	}

	private void OnUIReload(PanelRenderer renderer, VisualElement root, int version) {
		
		UnbindView();

		if (root == null)
			return;

		root.pickingMode = PickingMode.Ignore;
		
		m_root = root.Q<VisualElement>("DialogueRoot");
		m_dialogueText = m_root?.Q<Label>("DialogueText");
		m_continueButton = m_root?
			.Q<VisualElement>("ContinueButton")?
			.Q<Button>("RetroButton");

		if (!IsReady) {
			Cancel();
			return;
		}

		m_continueButton.clicked += Advance;
		
		if (IsPlaying)
			ShowCurrentLine();
		else
			m_root.style.display = DisplayStyle.None;

	}

	private void UnbindView() {
		
		if (m_continueButton != null)
			m_continueButton.clicked -= Advance;

		m_root = null;
		m_dialogueText = null;
		m_continueButton = null;

	}

	private void ShowCurrentLine() {
		DialogueSequence.Line line = m_sequence.GetLine(m_lineIndex);
		m_dialogueText.text = string.IsNullOrWhiteSpace(line.Speaker)
			? line.Text
			: $"{line.Speaker}: {line.Text}";
		m_root.style.display = DisplayStyle.Flex;
	}

	private void Advance() {
		
		if (!IsPlaying)
			return;

		m_audioManager.Play(m_dialogueContinueSFX);

		m_lineIndex++;
		
		if (m_lineIndex < m_sequence.Count) {
			ShowCurrentLine();
			return;
		}

		Action onCompleted = m_onCompleted;
		
		Cancel();
		
		onCompleted?.Invoke();

	}

}
