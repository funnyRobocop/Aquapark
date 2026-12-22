using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ClearChildMonoBehaviours : MonoBehaviour
{
#if UNITY_EDITOR
    // Можно вызвать вручную через три точки справа от названия компонента -> "Clear Child Scripts Now"
    [ContextMenu("Clear Child Scripts Now")]
    public void ClearNow()
    {
        RemoveChildScripts();
    }

    private void OnValidate()
    {
        if (Application.isPlaying) return;
        EditorApplication.delayCall += RemoveChildScripts;
    }

    private void RemoveChildScripts()
    {
        EditorApplication.delayCall -= RemoveChildScripts;
        if (this == null) return;

        // 1. Удаляем обычные рабочие MonoBehaviour на дочерних объектах
        MonoBehaviour[] scripts = GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour script in scripts)
        {
            if (script == null || script == this) continue;

            if (script.gameObject != this.gameObject)
            {
                Undo.DestroyObjectImmediate(script);
            }
        }

        // 2. Удаляем сломанные (Missing) скрипты на всех дочерних объектах
        Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in allTransforms)
        {
            if (t == this.transform) continue;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
    }
#endif
}
