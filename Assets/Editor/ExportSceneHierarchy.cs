using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ExportSceneHierarchy
{
    private const string OutputDir = "SceneDocs";
    private const bool EXPAND_PREFAB_INSTANCE_IN_SCENE = false; // Scene里是否展开Prefab实例
    private const bool MARK_COMPONENTS_WITH_PREFIX = true;      // 组件前加 @
    private const bool SHOW_PREFAB_ASSET_PATH = true;           // Prefab实例显示资源路径

    [MenuItem("Tools/Doc/导出当前打开场景结构")]
    public static void ExportActiveScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogWarning("当前没有有效的已保存场景。请先打开并保存场景。");
            return;
        }

        ExportSceneAtPath(scene.path);
    }

    [MenuItem("Tools/Doc/导出当前选中 Scene 结构")]
    public static void ExportSelectedScene()
    {
        var selected = Selection.activeObject;
        if (selected == null)
        {
            Debug.LogWarning("请先在 Project 面板中选中一个 .unity 场景文件。");
            return;
        }

        string path = AssetDatabase.GetAssetPath(selected);
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning("当前选中对象不是 .unity 场景文件。");
            return;
        }

        ExportSceneAtPath(path);
    }

    [MenuItem("Tools/Doc/批量导出 Assets/Scenes 下全部场景结构")]
    public static void ExportAllScenes()
    {
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning("Assets/Scenes 下未找到场景。");
            return;
        }

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                ExportSceneAtPath(path);
            }
        }

        Debug.Log("全部场景结构导出完成。");
    }

    private static void ExportSceneAtPath(string scenePath)
    {
        var currentScene = SceneManager.GetActiveScene();
        string currentScenePath = currentScene.IsValid() ? currentScene.path : null;

        try
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var sb = new StringBuilder();
            sb.AppendLine("# Scene Structure");
            sb.AppendLine($"# Scene Path: {scenePath}");
            sb.AppendLine($"# Scene Name: {scene.name}");
            sb.AppendLine($"# Export Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            var roots = scene.GetRootGameObjects()
                .OrderBy(go => go.name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            sb.AppendLine($"[Root Count] {roots.Length}");
            sb.AppendLine();

            for (int i = 0; i < roots.Length; i++)
            {
                bool isLast = i == roots.Length - 1;
                AppendGameObject(roots[i].transform, sb, "", isLast, isRoot: true);
            }

            Directory.CreateDirectory(OutputDir);
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            string outputPath = Path.Combine(OutputDir, $"{sceneName}_结构.txt");

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
            AssetDatabase.Refresh();

            Debug.Log($"Scene 结构已导出: {outputPath}");
        }
        finally
        {
            // 导出完尽量回到原场景，避免打断当前工作流
            if (!string.IsNullOrEmpty(currentScenePath) &&
                currentScenePath != scenePath &&
                File.Exists(currentScenePath))
            {
                EditorSceneManager.OpenScene(currentScenePath, OpenSceneMode.Single);
            }
        }
    }

    private static void AppendGameObject(Transform current, StringBuilder sb, string prefix, bool isLast, bool isRoot = false)
    {
        // 根节点自身不显示 ├─ / └─，但它的子节点必须继承出正确前缀
        string branch = isRoot ? "" : (isLast ? "└─ " : "├─ ");
        string childPrefix = isRoot
            ? (isLast ? "   " : "│  ")
            : prefix + (isLast ? "   " : "│  ");

        bool isPrefabInstanceRoot = PrefabUtility.IsAnyPrefabInstanceRoot(current.gameObject);
        string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(current.gameObject);

        // 1) 输出对象节点
        sb.Append(prefix);
        sb.Append(branch);
        sb.Append(current.name);

        if (!current.gameObject.activeSelf)
            sb.Append(" [Inactive]");

        if (isPrefabInstanceRoot && !string.IsNullOrEmpty(prefabPath))
        {
            string prefabName = Path.GetFileNameWithoutExtension(prefabPath);
            sb.Append($" [PrefabInstance -> {prefabName}]");

            if (SHOW_PREFAB_ASSET_PATH)
            {
                sb.Append($" [Path: {prefabPath}]");
            }

            if (!EXPAND_PREFAB_INSTANCE_IN_SCENE)
            {
                sb.Append(" [Not Expanded]");
                sb.AppendLine();
                return;
            }
        }

        sb.AppendLine();

        // 2) 输出组件
        var components = current.GetComponents<Component>()
            .Where(c => c != null)
            .ToArray();

        for (int i = 0; i < components.Length; i++)
        {
            bool isLastComponent = (i == components.Length - 1) && current.childCount == 0;
            string compBranch = isLastComponent ? "└─ " : "├─ ";

            sb.Append(childPrefix);
            sb.Append(compBranch);

            string desc = GetComponentDescription(components[i]);
            if (MARK_COMPONENTS_WITH_PREFIX)
                sb.AppendLine($"@{desc}");
            else
                sb.AppendLine($"[{desc}]");
        }

        // 3) 递归子节点
        for (int i = 0; i < current.childCount; i++)
        {
            bool childIsLast = i == current.childCount - 1;
            AppendGameObject(current.GetChild(i), sb, childPrefix, childIsLast, isRoot: false);
        }
    }

    private static string GetComponentDescription(Component comp)
    {
        Type t = comp.GetType();
        string typeName = t.Name;

        if (comp is Transform)
            return "Transform";

        if (comp is Camera cam)
            return $"{typeName} orthographic={cam.orthographic} size={cam.orthographicSize}";

        if (comp is Canvas canvas)
            return $"{typeName} renderMode={canvas.renderMode}";

        if (comp is Animator animator)
        {
            string controllerName = animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.name
                : "null";
            return $"{typeName} controller={controllerName}";
        }

        if (comp is SpriteRenderer sr)
        {
            string spriteName = sr.sprite != null ? sr.sprite.name : "null";
            return $"{typeName} sprite={spriteName} sortingLayer={sr.sortingLayerName} order={sr.sortingOrder}";
        }

        // 常见组件补一点信息
        if (typeName == "CinemachineCamera" || typeName == "CinemachineVirtualCamera")
            return typeName;

        if (typeName == "Light2D")
            return typeName;

        if (typeName == "SpriteSkin")
            return typeName;

        if (typeName == "CanvasScaler")
            return typeName;

        if (typeName == "GraphicRaycaster")
            return typeName;

        if (typeName == "AudioListener")
            return typeName;

        return typeName;
    }
}