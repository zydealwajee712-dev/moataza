using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YemenTactical.Core
{
    /// <summary>
    /// Handles asynchronous scene loading and explicit RAM cleanup (UnloadUnusedAssets + GC)
    /// between Yemeni city maps to stay safely within 3GB Android 8.0 memory budgets.
    /// </summary>
    public class AdditiveSceneLoader : MonoBehaviour
    {
        public static AdditiveSceneLoader Instance { get; private set; }

        public event Action<float> OnLoadProgress;
        public event Action<string> OnSceneLoadCompleted;

        private bool _isLoading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void LoadConfiguredMatch()
        {
            if (_isLoading) return;
            string sceneName = MatchSessionConfig.GetCitySceneName(MatchSessionConfig.City);
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        public void LoadSceneByName(string sceneName)
        {
            if (_isLoading || string.IsNullOrEmpty(sceneName)) return;
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string targetScene)
        {
            _isLoading = true;
            OnLoadProgress?.Invoke(0.05f);

            AsyncOperation op = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[AdditiveSceneLoader] Scene '{targetScene}' is not in Build Settings.");
                _isLoading = false;
                yield break;
            }

            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                OnLoadProgress?.Invoke(Mathf.Lerp(0.1f, 0.85f, op.progress / 0.9f));
                yield return null;
            }

            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            // Free previous city's textures/meshes immediately for low-RAM Android phones
            AsyncOperation unload = Resources.UnloadUnusedAssets();
            while (!unload.isDone) yield return null;
            GC.Collect();

            OnLoadProgress?.Invoke(1f);
            _isLoading = false;
            OnSceneLoadCompleted?.Invoke(targetScene);
        }
    }
}
