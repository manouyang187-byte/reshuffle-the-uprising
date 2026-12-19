using UnityEngine;
using UnityEngine.UI;

namespace PokerKing.UI
{
    /// <summary>
    /// Helpers for locating and binding UI components.
    /// Resolve a nested button by its relative path, such as Btns/MatchButton.
    /// </summary>
    public static class UIBinder
    {
        public static T Find<T>(this Transform root, string path) where T : Component
        {
            if (root == null) return null;
            var t = root.Find(path);
            if (t == null)
            {
                Debug.LogWarning($"[UIBinder] 未找到 {path} (root={root.name})");
                return null;
            }
            var c = t.GetComponent<T>();
            if (c == null) Debug.LogWarning($"[UIBinder] {path} 上未挂载 {typeof(T).Name}");
            return c;
        }

        public static GameObject FindGo(this Transform root, string path)
        {
            var t = root != null ? root.Find(path) : null;
            return t != null ? t.gameObject : null;
        }

        public static void SafeBind(this Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }
    }
}
