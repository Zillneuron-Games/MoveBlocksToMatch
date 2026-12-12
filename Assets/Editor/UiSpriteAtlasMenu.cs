using System;
using System.IO;
using System.Linq;
using System.Text;
using Blockmates.Editor;
using UnityEditor;
using UnityEngine;

internal static class UiSpriteAtlasMenu
{
    private const string Root = "Tools/Blockmates/UI Atlases/";

    [MenuItem(Root + "Inspect All Atlases", false, 10)]
    private static void InspectAll()
    {
        LogScopeWarnings();
        foreach (var result in UiSpriteAtlasBuilder.Inspect(EditorUserBuildSettings.activeBuildTarget))
            Debug.Log(Describe(result, includeSprites: false));
    }

    [MenuItem(Root + "Validate All Atlases", false, 11)]
    private static void ValidateAll() => Pack();

    [MenuItem(Root + "Synchronize Atlas Settings", false, 12)]
    private static void SynchronizeAll() => Synchronize();

    [MenuItem(Root + "Pack All Atlases", false, 13)]
    private static void PackAll() => Pack();

    [MenuItem(Root + "Pack Selected Atlas", false, 14)]
    private static void PackSelected()
    {
        var selected = SelectedAtlas();
        if (selected != null) Pack(selected);
    }

    [MenuItem(Root + "Pack Selected Atlas", true)]
    [MenuItem(Root + "Synchronize Selected Atlas Settings", true)]
    private static bool CanOperateOnSelected() => SelectedAtlas() != null;

    [MenuItem(Root + "Synchronize Selected Atlas Settings", false, 15)]
    private static void SynchronizeSelected()
    {
        var selected = SelectedAtlas();
        if (selected != null) Synchronize(selected);
    }

    [MenuItem(Root + "Create Missing Atlas From Selected Folder", true)]
    private static bool CanCreate() => CreationGroup() != null;

    [MenuItem(Root + "Create Missing Atlas From Selected Folder", false, 16)]
    private static void Create()
    {
        var group = CreationGroup();
        if (group == null || !EditorUtility.DisplayDialog("Create managed UI atlas",
            $"Create {group.AtlasPath} from {group.Folder}?", "Create", "Cancel")) return;
        try
        {
            Debug.Log(UiSpriteAtlasBuilder.CreateMissingAtlas(group));
        }
        catch (Exception exception)
        {
            Debug.LogError(exception.Message);
        }
    }

    [MenuItem(Root + "Generate Validation Report", false, 17)]
    private static void GenerateReport()
    {
        var path = EditorUtility.SaveFilePanel("Save Blockmates UI atlas report", "",
            "Blockmates-UI-Atlas-Validation", "txt");
        if (string.IsNullOrEmpty(path)) return;
        if (!string.Equals(Path.GetExtension(path), ".txt", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("Choose a .txt report destination.");
            return;
        }
        var target = EditorUserBuildSettings.activeBuildTarget;
        var results = UiSpriteAtlasBuilder.PackAndValidate(target);
        var report = new StringBuilder($"Blockmates UI atlas validation | {Application.unityVersion} | {target}\n");
        foreach (var warning in UiSpriteAtlasBuilder.ManagedScopeWarnings())
            report.AppendLine(warning);
        foreach (var result in results)
            report.AppendLine().AppendLine(Describe(result, includeSprites: true));
        File.WriteAllText(path, report.ToString());
        LogResults(results);
        Debug.Log($"Saved UI atlas validation report to {path}");
    }

    private static string SelectedAtlas()
    {
        var path = AssetDatabase.GetAssetPath(Selection.activeObject);
        return UiSpriteAtlasBuilder.ManagedGroups.Any(g => g.AtlasPath == path) ? path : null;
    }

    private static UiAtlasGroup CreationGroup()
    {
        var path = AssetDatabase.GetAssetPath(Selection.activeObject);
        return UiSpriteAtlasBuilder.ManagedGroups.FirstOrDefault(g => g.Folder == path &&
            AssetDatabase.IsValidFolder(g.Folder) && !File.Exists(g.AtlasPath) && !File.Exists(g.AtlasPath + ".meta"));
    }

    private static void LogScopeWarnings()
    {
        foreach (var warning in UiSpriteAtlasBuilder.ManagedScopeWarnings())
            Debug.LogWarning(warning);
    }

    private static void Pack(string selected = null)
    {
        if (selected == null) LogScopeWarnings();
        LogResults(UiSpriteAtlasBuilder.PackAndValidate(EditorUserBuildSettings.activeBuildTarget, selected));
    }

    private static void Synchronize(string selected = null)
    {
        if (selected == null) LogScopeWarnings();
        var changes = UiSpriteAtlasBuilder.SynchronizeSettings(selected);
        Debug.Log(changes.Length == 0 ? "Managed UI atlas caps already match the policy." : string.Join("\n", changes));
        foreach (var result in UiSpriteAtlasBuilder.Inspect(EditorUserBuildSettings.activeBuildTarget, selected))
            foreach (var error in result.Errors)
                Debug.LogWarning($"{result.Inspection.Group.Name}Atlas | {error}");
    }

    private static void LogResults(UiAtlasResult[] results)
    {
        Debug.Log($"Blockmates UI atlases | {results.Count(r => r.Status == UiAtlasStatus.Pass)} pass, " +
            $"{results.Count(r => r.Status == UiAtlasStatus.Fail)} fail, " +
            $"{results.Count(r => r.Status == UiAtlasStatus.Unverified)} unverified.");
        foreach (var result in results)
        {
            var name = result.Inspection.Group.Name + "Atlas";
            foreach (var error in result.Errors)
                Debug.LogError($"{name} | {error}");
            foreach (var warning in result.Warnings)
                Debug.LogWarning($"{name} | {warning}");
        }
    }

    private static string Describe(UiAtlasResult result, bool includeSprites)
    {
        var atlas = result.Inspection;
        var report = new StringBuilder().AppendLine($"{atlas.Group.AtlasPath} | {atlas.Target} | {result.Status}")
            .AppendLine($"Source {atlas.Group.Folder} | type {atlas.AtlasType} | packables {string.Join(", ", atlas.Packables)}")
            .AppendLine($"Authorized cap {atlas.Group.MaximumSize} | {atlas.Group.SizeExceptionReason ?? "preferred size policy"}")
            .AppendLine($"Caps | Default {atlas.DefaultMax}, Android {atlas.AndroidConfiguredMax} configured / " +
                $"{atlas.AndroidEffectiveMax} effective (override {atlas.AndroidOverride}), iOS {atlas.IosConfiguredMax} " +
                $"configured / {atlas.IosEffectiveMax} effective (override {atlas.IosOverride})")
            .AppendLine($"{atlas.PackingSettings} | {atlas.PlatformFormats}")
            .AppendLine($"Configuration {result.Configuration} | membership {result.Membership} ({atlas.Sprites.Length} Sprites) | " +
                $"geometry {result.InputGeometry} (imports for {atlas.ImportedSpriteTarget}) | " +
                $"pages {result.PackedPages} ({result.Verification}, {result.EvidenceTarget})");
        foreach (var page in result.Pages)
        {
            string compliance = result.Verification == UiAtlasPageOrigin.FreshTargetPack && result.EvidenceTarget == atlas.Target
                ? page.Compliance(atlas.Group.MaximumSize).ToString() : "Unverified";
            report.AppendLine($"  {page.Kind} {page.Index} | {page.Width} × {page.Height} | {page.Format} | " +
                $"mips {page.MipCount} | {page.PayloadBytes?.ToString() ?? "unknown"} bytes | {compliance}");
            if (includeSprites && page.Members.Count > 0)
                report.AppendLine("    " + string.Join(" | ", page.Members));
        }
        if (includeSprites)
            foreach (var sprite in atlas.Sprites)
                report.AppendLine($"  {sprite.Path} | {sprite.Name} | {sprite.Guid}:{sprite.LocalId} | " +
                    $"{sprite.Width:g} × {sprite.Height:g} | {sprite.Geometry(atlas.Group.MaximumSize)}");
        foreach (var message in result.Warnings) report.AppendLine("  Warning | " + message);
        foreach (var message in result.Errors) report.AppendLine("  Error | " + message);
        return report.ToString();
    }
}
