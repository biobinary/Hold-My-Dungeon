using Sisus.Init;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[Service(LoadScene = "PreloadScene")]
public class SceneLoader : MonoBehaviour {

	public enum SceneLoadTransitionType {
		Open,
		Close
	}

	[Header("References")]
	[SerializeField] private SceneTransitionController m_transitionController;

	[Header("Settings")]
	[SerializeField] private float m_delayBetweenTransitions = 0.1f;

	public event Action<SceneLoadTransitionType> OnTransitionCompleted;
	public event Action<string> OnSceneLoadStarted;
	public event Action<string> OnSceneLoadCompleted;

	public bool IsSceneOpen { get; private set; }

	public bool IsLoading => m_isLoading;

	public string CurrentSceneName {
		get {
			Scene activeScene = SceneManager.GetActiveScene();

			if (activeScene.IsValid() && !string.IsNullOrWhiteSpace(activeScene.name)) {
				return activeScene.name;
			}

			return m_currentSceneName;
		}
	}

	private bool m_isLoading;
	private string m_currentSceneName;

	private void OnEnable() {

		if (m_transitionController != null)
			m_transitionController.OnTransitionCompleted += HandleTransitionCompleted;

	}

	private void OnDisable() {

		if (m_transitionController != null)
			m_transitionController.OnTransitionCompleted -= HandleTransitionCompleted;

	}

	private void Start() {
		m_currentSceneName = SceneManager.GetActiveScene().name;
	}

	public void LoadScene(string sceneName) {

		if (m_isLoading)
			return;

		if (string.IsNullOrWhiteSpace(sceneName)) {
			
			Debug.LogWarning(
				"Cannot load scene because the scene name is invalid."
			);

			return;

		}

		StartCoroutine(LoadSceneRoutine(sceneName));

	}

	public void LoadScene(int sceneIndex) {

		string scenePath = SceneUtility.GetScenePathByBuildIndex(sceneIndex);

		if (string.IsNullOrEmpty(scenePath)) {
			
			Debug.LogWarning(
				$"Cannot load scene. No scene found at build index {sceneIndex}."
			);
			
			return;

		}

		string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
		LoadScene(sceneName);

	}

	public void ReloadCurrentScene() {

		if (m_isLoading)
			return;

		string currentSceneName = CurrentSceneName;

		if (string.IsNullOrWhiteSpace(currentSceneName)) {
			
			Debug.LogWarning(
				"Cannot reload current scene because current scene name is invalid."
			);
			
			return;

		}

		StartCoroutine(LoadSceneRoutine(currentSceneName));

	}

	public void ReloadScene() {
		ReloadCurrentScene();
	}

	public bool TryReloadCurrentScene() {

		if (m_isLoading)
			return false;

		string currentSceneName = CurrentSceneName;

		if (string.IsNullOrWhiteSpace(currentSceneName)) {
			
			Debug.LogWarning(
				"Cannot reload current scene because current scene name is invalid."
			);
			
			return false;

		}

		StartCoroutine(LoadSceneRoutine(currentSceneName));
		return true;

	}

	private IEnumerator LoadSceneRoutine(string targetSceneName) {

		if (string.IsNullOrWhiteSpace(targetSceneName))
			yield break;

		m_isLoading = true;
		IsSceneOpen = false;

		OnSceneLoadStarted?.Invoke(targetSceneName);

		if (m_transitionController != null)
			yield return m_transitionController.CloseTransition();

		if (m_delayBetweenTransitions > 0f)
			yield return new WaitForSeconds(m_delayBetweenTransitions);

		AsyncOperation loadOp;
		Exception loadException = null;

		try {
		
			loadOp = SceneManager.LoadSceneAsync(
				targetSceneName,
				LoadSceneMode.Single
			);

		} catch (Exception exception) {
			
			loadOp = null;
			loadException = exception;
		
		}

		if (loadException != null) {
			
			Debug.LogWarning(
				$"Failed to load scene '{targetSceneName}'. {loadException.Message}",
				this
			);

			m_isLoading = false;
			yield break;

		}

		if (loadOp == null) {
			
			Debug.LogWarning(
				$"Failed to load scene '{targetSceneName}'. Make sure it exists in Build Settings."
			);

			m_isLoading = false;
			yield break;

		}

		yield return loadOp;

		m_currentSceneName = targetSceneName;

		if (m_transitionController != null)
			yield return m_transitionController.OpenTransition();

		OnSceneLoadCompleted?.Invoke(targetSceneName);
		m_isLoading = false;

	}

	private void HandleTransitionCompleted(SceneTransitionController.TransitionType transitionType) {

		SceneLoadTransitionType sceneLoadTransitionType =
			transitionType == SceneTransitionController.TransitionType.Open
				? SceneLoadTransitionType.Open
				: SceneLoadTransitionType.Close;

		IsSceneOpen = sceneLoadTransitionType == SceneLoadTransitionType.Open;
		OnTransitionCompleted?.Invoke(sceneLoadTransitionType);

	}

}
