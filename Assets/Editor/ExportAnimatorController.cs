using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ExportAnimatorController
{
    private const string OutputDir = "AnimatorDocs";

    [MenuItem("Tools/Doc/导出当前选中 AnimatorController 结构")]
    public static void ExportSelected()
    {
        var selected = Selection.activeObject;
        if (selected == null)
        {
            Debug.LogWarning("未选中任何对象。请在 Project 中选中 .controller 文件。");
            return;
        }

        if (selected is not AnimatorController controller)
        {
            Debug.LogWarning("当前选中对象不是 AnimatorController。");
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(selected);
        Export(controller, assetPath);
    }

    [MenuItem("Tools/Doc/导出当前选中 AnimatorController 结构", true)]
    public static bool ValidateExportSelected()
    {
        return Selection.activeObject is AnimatorController;
    }

    private static void Export(AnimatorController controller, string assetPath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# AnimatorController Structure");
        sb.AppendLine($"# Name: {controller.name}");
        sb.AppendLine($"# Asset Path: {assetPath}");
        sb.AppendLine($"# Export Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();

        AppendParameters(sb, controller);
        sb.AppendLine();

        for (int i = 0; i < controller.layers.Length; i++)
        {
            var layer = controller.layers[i];
            AppendLayer(sb, layer, i);
            sb.AppendLine();
        }

        Directory.CreateDirectory(OutputDir);
        string fileName = Path.GetFileNameWithoutExtension(assetPath);
        string outputPath = Path.Combine(OutputDir, $"{fileName}_结构.txt");

        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        AssetDatabase.Refresh();

        Debug.Log($"AnimatorController 结构已导出: {outputPath}");
    }

    private static void AppendParameters(StringBuilder sb, AnimatorController controller)
    {
        sb.AppendLine("## Parameters");

        if (controller.parameters.Length == 0)
        {
            sb.AppendLine("  (none)");
            return;
        }

        int maxNameLen = controller.parameters.Max(p => p.name.Length);

        foreach (var param in controller.parameters)
        {
            string name = param.name.PadRight(maxNameLen);
            string typeName = param.type.ToString();

            string defaultVal = param.type switch
            {
                AnimatorControllerParameterType.Float => $"default={param.defaultFloat}",
                AnimatorControllerParameterType.Int => $"default={param.defaultInt}",
                AnimatorControllerParameterType.Bool => $"default={param.defaultBool}",
                AnimatorControllerParameterType.Trigger => "",
                _ => ""
            };

            sb.AppendLine(defaultVal.Length > 0
                ? $"  {name}  {typeName,-8} {defaultVal}"
                : $"  {name}  {typeName}");
        }
    }

    private static void AppendLayer(StringBuilder sb, AnimatorControllerLayer layer, int index)
    {
        sb.AppendLine($"## Layer {index}: {layer.name} (weight={layer.defaultWeight}, blending={layer.blendingMode})");
        sb.AppendLine();

        var sm = layer.stateMachine;

        AppendStateMachine(sb, sm, "");
    }

    private static void AppendStateMachine(StringBuilder sb, AnimatorStateMachine sm, string indent)
    {
        string defaultStateName = sm.defaultState != null ? sm.defaultState.name : "(none)";
        sb.AppendLine($"{indent}### States");
        sb.AppendLine($"{indent}  [Default] → {defaultStateName}");

        foreach (var childState in sm.states)
        {
            var state = childState.state;
            string motionName = state.motion != null ? state.motion.name : "(none)";
            string speed = state.speed != 1f ? $" speed={state.speed}" : "";
            string tag = !string.IsNullOrEmpty(state.tag) ? $" tag=\"{state.tag}\"" : "";
            sb.AppendLine($"{indent}  {state.name,-24} motion={motionName}{speed}{tag}");
        }

        sb.AppendLine();

        // Collect all transitions for display
        var allTransitions = new StringBuilder();

        foreach (var childState in sm.states)
        {
            var state = childState.state;
            foreach (var t in state.transitions)
            {
                string destName = t.destinationState != null
                    ? t.destinationState.name
                    : t.destinationStateMachine != null
                        ? $"[SubSM: {t.destinationStateMachine.name}]"
                        : t.isExit ? "[Exit]" : "(null)";

                allTransitions.AppendLine($"{indent}  {state.name} → {destName}");
                AppendTransitionDetails(allTransitions, t, indent + "    ");
                allTransitions.AppendLine();
            }
        }

        if (allTransitions.Length > 0)
        {
            sb.AppendLine($"{indent}### Transitions");
            sb.Append(allTransitions);
        }

        // Any State transitions
        if (sm.anyStateTransitions.Length > 0)
        {
            sb.AppendLine($"{indent}### Any State Transitions");
            foreach (var t in sm.anyStateTransitions)
            {
                string destName = t.destinationState != null
                    ? t.destinationState.name
                    : "(null)";
                sb.AppendLine($"{indent}  [Any] → {destName}");
                AppendTransitionDetails(sb, t, indent + "    ");
                sb.AppendLine();
            }
        }

        // Entry transitions
        if (sm.entryTransitions.Length > 0)
        {
            sb.AppendLine($"{indent}### Entry Transitions");
            foreach (var t in sm.entryTransitions)
            {
                string destName = t.destinationState != null
                    ? t.destinationState.name
                    : "(null)";
                sb.AppendLine($"{indent}  [Entry] → {destName}");
                AppendEntryConditions(sb, t, indent + "    ");
                sb.AppendLine();
            }
        }

        // Sub-state machines (recursive)
        foreach (var childSm in sm.stateMachines)
        {
            sb.AppendLine();
            sb.AppendLine($"{indent}### Sub-StateMachine: {childSm.stateMachine.name}");
            AppendStateMachine(sb, childSm.stateMachine, indent + "  ");
        }
    }

    private static void AppendTransitionDetails(StringBuilder sb, AnimatorStateTransition t, string indent)
    {
        if (t.conditions.Length > 0)
        {
            foreach (var c in t.conditions)
            {
                string condStr = c.mode switch
                {
                    AnimatorConditionMode.If => $"{c.parameter} = true",
                    AnimatorConditionMode.IfNot => $"{c.parameter} = false",
                    AnimatorConditionMode.Greater => $"{c.parameter} > {c.threshold}",
                    AnimatorConditionMode.Less => $"{c.parameter} < {c.threshold}",
                    AnimatorConditionMode.Equals => $"{c.parameter} == {c.threshold}",
                    AnimatorConditionMode.NotEqual => $"{c.parameter} != {c.threshold}",
                    _ => c.parameter
                };
                sb.AppendLine($"{indent}Condition: {condStr}");
            }
        }
        else
        {
            sb.AppendLine($"{indent}Conditions: (none)");
        }

        sb.AppendLine($"{indent}HasExitTime={t.hasExitTime}  ExitTime={t.exitTime}  Duration={t.duration}  Offset={t.offset}");
    }

    private static void AppendEntryConditions(StringBuilder sb, AnimatorTransition t, string indent)
    {
        if (t.conditions.Length > 0)
        {
            foreach (var c in t.conditions)
            {
                string condStr = c.mode switch
                {
                    AnimatorConditionMode.If => $"{c.parameter} = true",
                    AnimatorConditionMode.IfNot => $"{c.parameter} = false",
                    AnimatorConditionMode.Greater => $"{c.parameter} > {c.threshold}",
                    AnimatorConditionMode.Less => $"{c.parameter} < {c.threshold}",
                    AnimatorConditionMode.Equals => $"{c.parameter} == {c.threshold}",
                    AnimatorConditionMode.NotEqual => $"{c.parameter} != {c.threshold}",
                    _ => c.parameter
                };
                sb.AppendLine($"{indent}Condition: {condStr}");
            }
        }
        else
        {
            sb.AppendLine($"{indent}Conditions: (none)");
        }
    }
}
