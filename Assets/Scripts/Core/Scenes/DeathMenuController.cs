using System.Collections;
using Sisus.Init;
using Unity.Cinemachine;
using UnityEngine;

public sealed class DeathMenuController : MonoBehaviour<SceneLoader> {

	[Header("References")]
	[SerializeField] private CutsceneDialogue m_introCutscene;
	[SerializeField] private DeathMenuPresenter m_deathMenuPresenter;
	[SerializeField] private CinemachineCamera m_mainCamera;

	private SceneLoader m_sceneLoader;
	private Coroutine m_sceneWaitRoutine;
	private bool m_introCompleted;

	protected override void Init(SceneLoader sceneLoader) {
		m_sceneLoader = sceneLoader;
	}

	private void OnEnable() {

		if (m_introCutscene == null || m_deathMenuPresenter == null) {

			Debug.LogError(
				"Assign the death intro cutscene and death menu presenter.",
				this
			);

			return;

		}

		if (m_mainCamera != null)
			m_mainCamera.Priority = 0;

		m_sceneWaitRoutine = StartCoroutine(PlayIntroWhenSceneOpens());

	}

	private void OnDisable() {

		if (m_sceneWaitRoutine != null) {
			StopCoroutine(m_sceneWaitRoutine);
			m_sceneWaitRoutine = null;
		}

		if (m_introCutscene != null)
			m_introCutscene.Cancel();

	}

	private IEnumerator PlayIntroWhenSceneOpens() {

		var waitUntilOpen = new WaitUntil(IsSceneReady);

		do {

			yield return waitUntilOpen;
			yield return null;

		} while (!IsSceneReady());

		m_sceneWaitRoutine = null;

		if (m_introCompleted) {
			HandleIntroCompleted();
		
		} else if (m_introCutscene != null) {
		
			m_introCutscene.TryPlay(
				HandleIntroCompleted,
				onCancelled: null,
				stopDirectorOnCompletion: true
			);
		
		}

		if (m_mainCamera != null)
			m_mainCamera.Priority = 99;

	}

	private bool IsSceneReady() {

		if (m_sceneLoader == null || m_sceneLoader.IsLoading)
			return false;

		return m_sceneLoader.IsSceneOpen;

	}

	private void HandleIntroCompleted() {

		m_introCompleted = true;

		if (!isActiveAndEnabled || !IsSceneReady())
			return;

		if (m_deathMenuPresenter != null)
			m_deathMenuPresenter.FadeIn();

	}

}
