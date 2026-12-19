using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PokerKing.Core
{
    /// <summary>
    /// Loads scenes asynchronously from the persistent GameManager.
    /// Loading indicators and transitions can be added here.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public event Action<string> OnSceneLoadStarted;
        public event Action<float> OnSceneLoadProgress;
        public event Action<string> OnSceneLoadCompleted;

        public bool IsLoading { get; private set; }

        public void LoadScene(string sceneName, Action onComplete = null)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoader] 当前正在加载中，忽略 {sceneName}");
                return;
            }
            StartCoroutine(LoadSceneRoutine(sceneName, onComplete));
        }

        private IEnumerator LoadSceneRoutine(string sceneName, Action onComplete)
        {
            IsLoading = true;
            OnSceneLoadStarted?.Invoke(sceneName);

            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] 无法加载场景 {sceneName}，请确认 Build Settings 中已添加。");
                IsLoading = false;
                yield break;
            }
            op.allowSceneActivation = true;

            while (!op.isDone)
            {
                OnSceneLoadProgress?.Invoke(op.progress);
                yield return null;
            }

            IsLoading = false;
            OnSceneLoadCompleted?.Invoke(sceneName);
            onComplete?.Invoke();
        }
    }
}
