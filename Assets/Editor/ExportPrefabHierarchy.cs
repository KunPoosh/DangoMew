using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ExportPrefabHierarchy
{
    private const string OutputDir = "PrefabDocs";
    private const bool MARK_COMPONENTS_WITH_PREFIX = true; // 组件前加 @

    [MenuItem("Tools/Doc/导出当前选中 Prefab 结构")]
    public static void ExportSelectedPrefab()
    {
        var selected = Selection.activeObject;

        if (selected == null)
        {
            Debug.LogWarning("未选中任何对象。请在 Project 中选中 Prefab，或在 Hierarchy 中选中 Prefab 实例。");
            return;
        }

        string assetPath = TryGetPrefabAssetPath(selected);

        if (string.IsNullOrEmpty(assetPath))
        {
            Debug.LogWarning("当前选中对象不是 Prefab 资产，也不是 Prefab 实例。");
            return;
        }

        ExportPrefabAtPath(assetPath);
    }

    [MenuItem("Tools/Doc/导出当前选中 Prefab 结构", true)]
    public static bool ValidateExportSelectedPrefab()
    {
        return Selection.activeObject != null;
    }

    [MenuItem("Tools/Doc/批量导出 Assets/Prefabs 下全部 Prefab 结构")]
    public static void ExportAllPrefabs()
    {
        const string searchDir = "Assets/Prefabs";

        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { searchDir });
        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning($"{searchDir} 下未找到 Prefab。");
            return;
        }

        int count = 0;
        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                ExportPrefabAtPath(path, preserveSubDir: true, rootAssetDir: searchDir);
                count++;
            }
        }

        Debug.Log($"全部 Prefab 结构导出完成，共 {count} 个。");
    }

    private static string TryGetPrefabAssetPath(UnityEngine.Object selected)
    {
        // 1) Project 面板里直接选中 prefab 资产
        string path = AssetDatabase.GetAssetPath(selected);
        if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            return path;

        // 2) Hierarchy 里选中 prefab 实例
        if (selected is GameObject go)
        {
            string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            if (!string.IsNullOrEmpty(prefabPath) && prefabPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                return prefabPath;
        }

        return null;
    }

    private static void ExportPrefabAtPath(string assetPath, bool preserveSubDir = false, string rootAssetDir = null)
    {
        GameObject root = null;
        bool usedLoadContents = false;

        try
        {
            root = PrefabUtility.LoadPrefabContents(assetPath);
            usedLoadContents = true;
        }
        catch (ArgumentException)
        {
            root = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }

        if (root == null)
        {
            Debug.LogWarning($"无法加载 Prefab: {assetPath}");
            return;
        }

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Prefab Structure");
            sb.AppendLine($"# Prefab Name: {root.name}");
            sb.AppendLine($"# Asset Path: {assetPath}");
            sb.AppendLine($"# Export Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            AppendGameObject(root.transform, sb, "", true, isRoot: true);

            string subDir = "";
            if (preserveSubDir && !string.IsNullOrEmpty(rootAssetDir))
            {
                string assetDir = Path.GetDirectoryName(assetPath);
                if (assetDir != null && assetDir.StartsWith(rootAssetDir))
                {
                    subDir = assetDir.Length > rootAssetDir.Length
                        ? assetDir.Substring(rootAssetDir.Length + 1)
                        : "";
                }
            }

            string outputDir = string.IsNullOrEmpty(subDir)
                ? OutputDir
                : Path.Combine(OutputDir, subDir);
            Directory.CreateDirectory(outputDir);

            string prefabName = Path.GetFileNameWithoutExtension(assetPath);
            string outputPath = Path.Combine(outputDir, $"{prefabName}_结构.txt");

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
            AssetDatabase.Refresh();

            Debug.Log($"Prefab 结构已导出: {outputPath}");
        }
        finally
        {
            if (usedLoadContents && root != null)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void AppendGameObject(Transform current, StringBuilder sb, string prefix, bool isLast, bool isRoot = false)
    {
        // 根节点不显示 ├─ / └─，但子节点必须继承正确前缀
        string branch = isRoot ? "" : (isLast ? "└─ " : "├─ ");
        string childPrefix = isRoot
            ? (isLast ? "   " : "│  ")
            : prefix + (isLast ? "   " : "│  ");

        bool isPrefabInstanceRoot = PrefabUtility.IsAnyPrefabInstanceRoot(current.gameObject);
        string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(current.gameObject);

        // 判断是否为嵌套 Prefab
        bool isNestedPrefab = isPrefabInstanceRoot && !isRoot;

        // 1) 输出对象节点
        sb.Append(prefix);
        sb.Append(branch);
        sb.Append(current.name);

        if (!current.gameObject.activeSelf)
            sb.Append(" [Inactive]");

        if (isNestedPrefab && !string.IsNullOrEmpty(prefabPath))
        {
            string prefabName = Path.GetFileNameWithoutExtension(prefabPath);

            sb.Append($" [NestedPrefab -> {prefabName}]");

            sb.AppendLine();

            // 不再递归展开
            return;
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

        if (comp is Canvas canvas)
        {
            return $"{typeName} renderMode={canvas.renderMode}";
        }

        if (comp is Rigidbody2D rb2d)
        {
            return $"{typeName} bodyType={rb2d.bodyType} simulated={rb2d.simulated}";
        }

        if (comp is Collider2D col2d)
        {
            return $"{typeName} isTrigger={col2d.isTrigger}";
        }

        // 避免强依赖具体命名空间
        if (typeName == "SpriteSkin")
            return typeName;

        if (typeName == "SortingGroup")
            return typeName;

        if (typeName == "AudioSource")
            return typeName;

        if (typeName == "Image")
            return typeName;

        if (typeName == "Slider")
            return typeName;

        return typeName;
    }
}