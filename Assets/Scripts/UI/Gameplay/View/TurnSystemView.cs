using DG.Tweening;
using System;
using UnityEngine;
using UnityEngine.UIElements;

public class TurnSystemView {

    private const string PlayerTitleClass = "turn-status-title--player";
    private const string EnemyTitleClass = "turn-status-title--enemy";
    private const string OtherTitleClass = "turn-status-title--other";
    private const float IntroStartScale = 0.8f;

    private readonly VisualElement m_turnStatusPanel;
    private readonly Label m_turnStatusTitle;
    private readonly float m_holdDuration;
    private readonly float m_slideDuration;
    private readonly float m_scaleInDuration;

    private Tween m_transitionTween;

    public TurnSystemView(
        VisualElement turnStatusPanel,
        float holdDuration,
        float slideDuration,
        float scaleDurationRatio) {

        if (turnStatusPanel == null)
			throw new ArgumentNullException(nameof(turnStatusPanel));

        m_turnStatusPanel = turnStatusPanel;
        m_turnStatusTitle = m_turnStatusPanel.Q<Label>() ??
            throw new ArgumentException(
                "Turn status panel must contain a title label.", nameof(turnStatusPanel));

        m_holdDuration = Mathf.Max(0f, holdDuration);
        m_slideDuration = Mathf.Max(0f, slideDuration);

        float cappedScaleRatio = Mathf.Clamp(scaleDurationRatio, 0.01f, 1.0f);
        m_scaleInDuration = m_holdDuration * cappedScaleRatio;

	}

    public void SetTitle(string title) {
        m_turnStatusTitle.text = title;
    }

    public void SetTitleVariant(UnitFaction faction) {
        m_turnStatusTitle.EnableInClassList(PlayerTitleClass, faction == UnitFaction.Player);
        m_turnStatusTitle.EnableInClassList(EnemyTitleClass, faction == UnitFaction.Enemy);
        m_turnStatusTitle.EnableInClassList(OtherTitleClass, faction == UnitFaction.Environment);
    }

    public void SetVisibility(bool isVisible) {

        StopTransition();
		m_turnStatusPanel.style.visibility = isVisible ? Visibility.Visible : Visibility.Hidden;
        SetPickingMode(isVisible ? PickingMode.Position : PickingMode.Ignore);

	}

    public void PlayTransition() {

        if (m_holdDuration <= 0f && m_slideDuration <= 0f) {
            SetVisibility(true);
            return;
        }

        StopTransition();
        SetPickingMode(PickingMode.Ignore);

        if (TryStartTransition())
            return;

        m_turnStatusPanel.style.visibility = Visibility.Hidden;
        m_turnStatusPanel.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

    }

    private void OnGeometryChanged(GeometryChangedEvent evt) {
        if (TryStartTransition())
            m_turnStatusPanel.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
    }

    private bool TryStartTransition() {

        IPanel panel = m_turnStatusPanel.panel;
        VisualElement parent = m_turnStatusPanel.parent;
        if (panel == null || parent == null)
            return false;

        Rect layout = m_turnStatusPanel.layout;
        Rect viewport = panel.visualTree.worldBound;
        if (!(layout.width > 0f && layout.height > 0f))
            return false;

        if (!(viewport.width > 0f && viewport.height > 0f))
            return false;

        Vector2 startOffset = parent.WorldToLocal(viewport.center) - layout.center;
        SetTranslation(startOffset);
        SetScale(IntroStartScale);
        m_turnStatusPanel.style.visibility = Visibility.Visible;

        float scaleWindow = m_holdDuration > 0f ? m_holdDuration : m_slideDuration;
        Tween scaleTween = DOTween.To(
            SetScale,
            IntroStartScale,
            1f,
            Mathf.Min(m_scaleInDuration, scaleWindow)
        ).SetEase(Ease.OutSine);

        Tween slideTween = DOTween.To(
            progress => SetTranslation(startOffset * (1f - progress)),
            0f,
            1f,
            m_slideDuration
        ).SetEase(Ease.InOutSine);

        m_transitionTween = DOTween.Sequence()
            .Append(scaleTween)
            .Insert(m_holdDuration, slideTween)
            .SetUpdate(true)
            .SetAutoKill(true)
            .OnKill(ResetTransition);

        return true;

    }

    private void StopTransition() {
        m_turnStatusPanel.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        m_transitionTween?.Kill();
    }

    private void ResetTransition() {
        m_transitionTween = null;
        m_turnStatusPanel.style.scale = StyleKeyword.Null;
        m_turnStatusPanel.style.translate = StyleKeyword.Null;
        SetPickingMode(PickingMode.Position);
    }

    private void SetScale(float scale) {
        m_turnStatusPanel.style.scale = new Scale(new Vector2(scale, scale));
    }

    private void SetTranslation(Vector2 offset) {
        m_turnStatusPanel.style.translate = new Translate(
            new Length(offset.x, LengthUnit.Pixel),
            new Length(offset.y, LengthUnit.Pixel)
        );
    }

    private void SetPickingMode(PickingMode pickingMode) {
        m_turnStatusPanel.pickingMode = pickingMode;
        foreach (VisualElement element in m_turnStatusPanel.Children())
            element.pickingMode = pickingMode;
    }

}
