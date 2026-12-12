// [UNITY-SKILL:SPRITEATLAS]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blockmates.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

public sealed class UiSpriteAtlasBuilder : IPreprocessBuildWithReport
{
    private const string SourceRoot = "Assets/Art/UI";
    private const string AtlasRoot = "Assets/Art/Atlases";
    private const string DefaultPlatform = "DefaultTexturePlatform";
    private const string AndroidPlatform = "Android";
    private const string IosPlatform = "iPhone";

    public static IReadOnlyList<UiAtlasGroup> ManagedGroups { get; } = Array.AsReadOnly(new[]
    {
        new UiAtlasGroup("Dialogs", new[]
        {
            "AboutUsIcon", "Button1", "ButtonGreen", "BuyButton", "CapsuleShadow", "CloseButton",
            "ContactUsIcon", "DialogPanelShadow", "Flag_EN", "Flag_ES", "Flag_FR",
            "HelpIcon", "Hint1Icon", "Hint2Icon", "Hint3Icon", "Hint4Icon", "LanguageIcon",
            "MenuIcon", "MusicIcon", "NotificationIcon", "PlayIcon", "PrivacyPolicyIcon", "RemoveAdsIcon",
            "RestartIcon", "RestorePurchaseIcon", "Shadow", "SignInIcon", "SignOutIcon", "SoundIcon",
            "TermsAndConditionsIcon", "Toggle", "ToggleOff", "ToggleOn", "WindowBackground1"
        }, UiAtlasPolicy.ExceptionPageSize, "The one-page 1024 trial softened visible panel grain and outlines; the 2048 cap preserves the rectangular 1024 x 2048 pack."),
        new UiAtlasGroup("Gameplay", new[]
        {
            "ArrowIcon", "Block1", "Block2", "Block3", "Block4", "Block5",
            "BlockShadow", "Blue", "BlueTarget", "Button1", "Green",
            "GreenTarget", "Grid", "HUDShadow", "HintCounterBadgeGreen", "HintCounterBadgeRed", "HintIcon",
            "MenuIcon", "Red", "RedTarget", "SettingsIcon", "Shadow",
            "Text1", "UndoIcon", "Yellow", "YellowTarget"
        }, UiAtlasPolicy.ExceptionPageSize, "The 1024 trial still required two pages after reducing blocks, buttons and icons."),
        new UiAtlasGroup("Levels", new[]
        {
            "BackIcon", "Button1", "ButtonLevel", "ButtonLevelGray", "ButtonLevelGreen", "GrayStarIcon",
            "Line", "LockIcon", "Shadow", "StarIcon"
        }, 512),
        new UiAtlasGroup("Loading", new[]
        {
            "Icon", "Label", "LoadingBar", "LoadingBarBackground"
        }),
        new UiAtlasGroup("MainMenu", new[]
        {
            "Button1", "ButtonGreen", "Icon", "Label", "LevelsIcon", "PlayIcon",
            "SettingsIcon", "Shadow", "ShopIcon"
        }),
        new UiAtlasGroup("Welcome", new[]
        {
            "Button1", "ButtonGreen", "Icon", "Label", "Shadow"
        })
    });

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        var target = report.summary.platform;
        if (target == BuildTarget.Android || target == BuildTarget.iOS)
            ValidateForBuild(target);
    }

    public static UiAtlasResult[] ValidateForBuild(BuildTarget target)
    {
        var results = PackAndValidate(target);
        EnsureBuildPasses(results);
        Debug.Log($"Blockmates UI atlases: {results.Length} verified for {target}, " +
                  $"{results.Sum(result => result.Pages.Length)} single-page primary textures.");
        foreach (var result in results)
            foreach (var warning in result.Warnings)
                Debug.LogWarning($"{result.Inspection.Group.Name}Atlas: {warning}");
        return results;
    }

    internal static void EnsureBuildPasses(IReadOnlyCollection<UiAtlasResult> results)
    {
        if (results.Count == ManagedGroups.Count && results.All(x => x.Status == UiAtlasStatus.Pass) &&
            ManagedGroups.All(group => results.Count(x => x.Inspection.Group.AtlasPath == group.AtlasPath) == 1))
            return;

        var details = results.Where(x => x.Status != UiAtlasStatus.Pass).Select(x =>
            $"{x.Inspection.Group.AtlasPath} [{x.Inspection.Target}] {x.Status.ToString().ToUpperInvariant()}\n" +
            string.Join("\n", x.Errors.Concat(x.Warnings)));
        throw new BuildFailedException("Blockmates UI atlas validation failed. A fresh, compliant pack is required " +
            $"for all {ManagedGroups.Count} managed atlases. Run Tools/Blockmates/UI Atlases/Validate All Atlases.\n" +
            string.Join("\n", details));
    }

    public static UiAtlasResult[] Inspect(BuildTarget target, string atlasPath = null) =>
        Scope(atlasPath).Select(group =>
        {
            var atlas = InspectGroup(group, target);
            var evidence = new UiAtlasEvidence();
            if (atlas.Asset != null)
            {
                if (UiSpriteAtlasPreview.TryRead(atlas.Asset, out var pages, out var problem))
                {
                    evidence.Origin = UiAtlasPageOrigin.Cached;
                    evidence.Pages = SortedPages(pages.Values);
                }
                else evidence.Problem = problem;
            }
            return UiAtlasPolicy.Evaluate(atlas, evidence);
        }).ToArray();

    public static UiAtlasResult[] PackAndValidate(BuildTarget target, string atlasPath = null) =>
        Scope(atlasPath).Select(group => PackGroup(InspectGroup(group, target))).ToArray();

    public static string[] SynchronizeSettings(string atlasPath = null)
    {
        var messages = new List<string>();
        foreach (var group in Scope(atlasPath))
        {
            if (!(AssetImporter.GetAtPath(group.AtlasPath) is SpriteAtlasImporter importer))
            {
                messages.Add($"{group.AtlasPath}: missing V2 importer. Check the asset or create the missing atlas explicitly.");
                continue;
            }

            var atlas = InspectGroup(group, EditorUserBuildSettings.activeBuildTarget);
            foreach (var issue in atlas.MembershipErrors)
                messages.Add($"{group.AtlasPath}: {issue}");
            if (atlas.AtlasType != "V2 Master")
            {
                messages.Add($"{group.AtlasPath}: expected a V2 Master. Repair its structure in Unity before synchronizing.");
                continue;
            }
            SetCaps(importer, group, messages);
        }
        return messages.ToArray();
    }

    internal static string[] ManagedScopeWarnings()
    {
        var unexpectedFolders = AssetDatabase.IsValidFolder(SourceRoot)
            ? AssetDatabase.GetSubFolders(SourceRoot).Where(path => !ManagedGroups.Any(g => g.Folder == path))
                .Select(path => $"Unmanaged UI folder {path}. Choose an existing managed folder for new UI Sprites, " +
                    "or review the managed scope explicitly.")
            : Enumerable.Empty<string>();
        var unexpectedAtlases = Directory.Exists(AtlasRoot)
            ? Directory.EnumerateFiles(AtlasRoot, "*", SearchOption.AllDirectories)
                .Where(path => Path.GetExtension(path) == ".spriteatlas" || Path.GetExtension(path) == ".spriteatlasv2")
                .Select(path => path.Replace('\\', '/')).Where(path => !ManagedGroups.Any(g => g.AtlasPath == path))
                .Select(path => $"Unmanaged atlas {path}. Inspect its intended ownership in Unity.")
            : Enumerable.Empty<string>();
        return unexpectedFolders.Concat(unexpectedAtlases).OrderBy(x => x, StringComparer.Ordinal).ToArray();
    }

    internal static string CreateMissingAtlas(UiAtlasGroup group)
    {
        if (!ManagedGroups.Contains(group) || EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            throw new InvalidOperationException("Select a managed source folder and use Sprite Atlas V2.");
        if (File.Exists(group.AtlasPath) || File.Exists(group.AtlasPath + ".meta") ||
            AssetImporter.GetAtPath(group.AtlasPath) != null)
            throw new InvalidOperationException($"An atlas or metadata already exists at {group.AtlasPath}. Inspect it first.");
        var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(group.Folder);
        if (folder == null || !AssetDatabase.IsValidFolder(group.Folder) || !FindFolderSprites(group.Folder).Any())
            throw new InvalidOperationException($"{group.Folder} must contain at least one imported Sprite.");

        if (!AssetDatabase.IsValidFolder(AtlasRoot))
            AssetDatabase.CreateFolder("Assets/Art", "Atlases");

        var source = new SpriteAtlasAsset();
        try
        {
            source.Add(new Object[] { folder });
            SpriteAtlasAsset.Save(source, group.AtlasPath);
        }
        finally
        {
            if (!EditorUtility.IsPersistent(source)) Object.DestroyImmediate(source);
        }

        AssetDatabase.ImportAsset(group.AtlasPath, ImportAssetOptions.ForceSynchronousImport);
        if (!(AssetImporter.GetAtPath(group.AtlasPath) is SpriteAtlasImporter importer))
            throw new InvalidOperationException($"Unity could not import the new V2 atlas at {group.AtlasPath}.");

        // Preserve the previous builder's defaults for new atlases, except for the cap.
        importer.includeInBuild = true;
        var packing = importer.packingSettings;
        packing.enableRotation = false;
        packing.enableTightPacking = false;
        packing.padding = 4;
        importer.packingSettings = packing;
        var texture = importer.textureSettings;
        texture.readable = false;
        texture.generateMipMaps = false;
        texture.sRGB = true;
        texture.filterMode = FilterMode.Bilinear;
        importer.textureSettings = texture;
        SetNewPlatform(DefaultPlatform, false, TextureImporterFormat.Automatic);
        SetNewPlatform(AndroidPlatform, true, TextureImporterFormat.Automatic);
        SetNewPlatform(IosPlatform, true, group.Name == "Levels"
            ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6);
        importer.SaveAndReimport();
        return group.AtlasPath;

        void SetNewPlatform(string platform, bool overridden, TextureImporterFormat format)
        {
            var settings = importer.GetPlatformSettings(platform);
            UiAtlasPolicy.NormalizeMax(settings, group);
            settings.overridden = overridden;
            settings.format = format;
            settings.textureCompression = TextureImporterCompression.Compressed;
            settings.compressionQuality = 100;
            settings.crunchedCompression = false;
            importer.SetPlatformSettings(settings);
        }
    }

    private static IEnumerable<UiAtlasGroup> Scope(string atlasPath)
    {
        if (atlasPath == null) return ManagedGroups;
        var group = ManagedGroups.FirstOrDefault(x => x.AtlasPath == atlasPath);
        if (group == null) throw new ArgumentException($"Not a managed UI atlas path: {atlasPath}", nameof(atlasPath));
        return new[] { group };
    }

    private static void SetCaps(SpriteAtlasImporter importer, UiAtlasGroup group, List<string> messages)
    {
        bool changed = false;
        foreach (var platform in new[] { DefaultPlatform, AndroidPlatform, IosPlatform })
        {
            var settings = importer.GetPlatformSettings(platform);
            int previous = settings.maxTextureSize;
            if (!UiAtlasPolicy.NormalizeMax(settings, group)) continue;
            importer.SetPlatformSettings(settings);
            messages.Add($"{importer.assetPath} / {settings.name}: {previous} → {settings.maxTextureSize}");
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    private static UiAtlasInspection InspectGroup(UiAtlasGroup group, BuildTarget target)
    {
        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(group.AtlasPath);
        var importer = AssetImporter.GetAtPath(group.AtlasPath) as SpriteAtlasImporter;
        var result = new UiAtlasInspection
        {
            Group = group, Target = target, ImportedSpriteTarget = EditorUserBuildSettings.activeBuildTarget,
            Asset = atlas, AtlasType = "Missing or unreadable"
        };
        var expected = DescribeSprites(FindFolderSprites(group.Folder), result.MembershipErrors);
        if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            result.ConfigurationErrors.Add("Sprite Atlas V2 is required. Check Editor > Sprite Packer settings.");

        if (atlas == null || importer == null)
        {
            UiAtlasPolicy.CheckStructure(result, false, expected.Select(x => x.Identity));
            return result;
        }

        result.AtlasType = atlas.isVariant ? "V2 Variant" : "V2 Master";
        if (atlas.isVariant)
            result.ConfigurationErrors.Add("Expected a Sprite Atlas V2 Master. Review the atlas type in Unity.");
        if (!importer.includeInBuild)
            result.ConfigurationErrors.Add("Include in Build is disabled. Review the atlas's runtime binding configuration.");

        var packables = atlas.GetPackables();
        result.Packables = packables.Select(asset => asset == null ? "<missing>" : AssetDatabase.GetAssetPath(asset)).ToArray();
        // The normal folder case can reuse the resolved identities from this inspection.
        result.Sprites = result.Packables.Length == 1 && result.Packables[0] == group.Folder
            ? expected : DescribeSprites(packables.SelectMany(FindPackableSprites), result.MembershipErrors);
        UiAtlasPolicy.CheckStructure(result, true, expected.Select(x => x.Identity));
        UiAtlasPolicy.CheckRequiredSprites(result);

        var standard = importer.GetPlatformSettings(DefaultPlatform);
        var android = importer.GetPlatformSettings(AndroidPlatform);
        var ios = importer.GetPlatformSettings(IosPlatform);
        result.DefaultMax = standard.maxTextureSize;
        result.AndroidConfiguredMax = android.maxTextureSize;
        result.IosConfiguredMax = ios.maxTextureSize;
        result.AndroidOverride = android.overridden;
        result.IosOverride = ios.overridden;
        result.AndroidEffectiveMax = UiAtlasPolicy.EffectiveMax(result.DefaultMax, android.overridden, android.maxTextureSize);
        result.IosEffectiveMax = UiAtlasPolicy.EffectiveMax(result.DefaultMax, ios.overridden, ios.maxTextureSize);
        result.PlatformFormats = $"Default {standard.format}/{standard.textureCompression}/{standard.compressionQuality}, " +
             $"Android {android.format}/{android.textureCompression}/{android.compressionQuality}, " +
             $"iOS {ios.format}/{ios.textureCompression}/{ios.compressionQuality}";
        UiAtlasPolicy.CheckPlatformCaps(result);

        var packing = importer.packingSettings;
        var texture = importer.textureSettings;
        result.PackingSettings = $"padding {packing.padding}, rotation {packing.enableRotation}, tight {packing.enableTightPacking}, " +
            $"alpha dilation {packing.enableAlphaDilation}, {texture.filterMode}, sRGB {texture.sRGB}, " +
            $"mipmaps {texture.generateMipMaps}, read/write {texture.readable}, Include in Build {importer.includeInBuild}";
        if (packing.enableRotation || packing.enableTightPacking)
            result.Warnings.Add("Rotation or tight packing is enabled. Check whether this preserves the authored UI.");
        return result;
    }

    private static IEnumerable<Sprite> FindFolderSprites(string folder) =>
        AssetDatabase.IsValidFolder(folder)
            ? AssetDatabase.FindAssets("t:Sprite", new[] { folder }).Distinct()
                .SelectMany(guid => FindSpritesAt(AssetDatabase.GUIDToAssetPath(guid)))
            : Enumerable.Empty<Sprite>();

    private static IEnumerable<Sprite> FindPackableSprites(Object asset)
    {
        if (asset is Sprite sprite) return new[] { sprite };
        if (asset is Texture2D) return FindSpritesAt(AssetDatabase.GetAssetPath(asset));
        if (asset is DefaultAsset) return FindFolderSprites(AssetDatabase.GetAssetPath(asset));
        return Enumerable.Empty<Sprite>();
    }

    private static IEnumerable<Sprite> FindSpritesAt(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>();

    private static UiAtlasSprite[] DescribeSprites(IEnumerable<Sprite> sprites, List<string> errors)
    {
        var result = new List<UiAtlasSprite>();
        foreach (var sprite in sprites.Distinct())
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId))
            {
                errors.Add($"Could not resolve the persistent Sprite identity: {path} [{sprite.name}].");
                continue;
            }
            var rect = sprite.rect;
            result.Add(new UiAtlasSprite { Asset = sprite, Path = path, Name = sprite.name,
                Guid = guid, LocalId = localId, Width = rect.width, Height = rect.height });
        }
        return result.OrderBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.LocalId).ToArray();
    }

    private static UiAtlasResult PackGroup(UiAtlasInspection atlas)
    {
        var evidence = new UiAtlasEvidence();
        if (atlas.ConfigurationErrors.Count != 0 || atlas.MembershipErrors.Count != 0)
        {
            evidence.Problem = "Resolve the configuration or membership errors before packing.";
            return UiAtlasPolicy.Evaluate(atlas, evidence);
        }

        var group = BuildPipeline.GetBuildTargetGroup(atlas.Target);
        evidence.Problem = UiAtlasPolicy.PackingUnavailable(atlas.Target, EditorUserBuildSettings.activeBuildTarget,
            BuildPipeline.IsBuildTargetSupported(group, atlas.Target)) ?? UiSpriteAtlasPreview.AvailabilityProblem;
        if (evidence.Problem == null && (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating))
            evidence.Problem = "Use the idle Editor before verifying packed previews.";
        if (evidence.Problem != null) return UiAtlasPolicy.Evaluate(atlas, evidence);

        var packErrors = new List<string>();
        void CaptureError(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) packErrors.Add(message);
        }

        try
        {
            string before = InputFingerprint(atlas);
            Application.logMessageReceived += CaptureError;
            try
            {
                SpriteAtlasUtility.PackAtlases(new[] { atlas.Asset }, atlas.Target, canCancel: false);
            }
            finally { Application.logMessageReceived -= CaptureError; }

            if (packErrors.Count != 0)
                throw new InvalidOperationException(string.Join("\n", packErrors));
            if (EditorUserBuildSettings.activeBuildTarget != atlas.Target || before != InputFingerprint(atlas))
                throw new InvalidOperationException("The target or atlas dependencies changed during packing. Validate again.");

            var packed = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlas.Group.AtlasPath);
            if (packed == null)
                throw new InvalidOperationException("The atlas is unavailable after the targeted pack.");
            if (!UiSpriteAtlasPreview.TryRead(packed, out var pages, out var problem))
                throw new InvalidOperationException(problem);

            evidence.Pages = SortedPages(pages.Values);
            evidence.Target = atlas.Target;
            evidence.Origin = UiAtlasPageOrigin.FreshTargetPack;
            // Bindings and page association are checked independently of the dimension policy.
            evidence.InputStateVerified = true;
            evidence.PackedBindingsVerified = CheckPackedMembership(atlas, packed, pages);
            if (!evidence.PackedBindingsVerified)
                evidence.Problem = "Packed Sprites could not be associated with the imported inputs and primary pages.";
        }
        catch (Exception exception)
        {
            evidence.Problem = $"Targeted {atlas.Target} packing or enumeration failed: {exception.GetBaseException().Message}";
        }
        return UiAtlasPolicy.Evaluate(atlas, evidence);
    }

    private static string InputFingerprint(UiAtlasInspection atlas) =>
        string.Join("|", atlas.Sprites.Select(sprite => sprite.Path).Append(atlas.Group.AtlasPath).Distinct()
            .Select(path => AssetDatabase.GetAssetDependencyHash(path).ToString()));

    private static bool CheckPackedMembership(UiAtlasInspection atlas, SpriteAtlas packed, Dictionary<Texture2D, UiAtlasPage> pages)
    {
        if (packed.spriteCount != atlas.Sprites.Length || atlas.Sprites.Any(x => !packed.CanBindTo(x.Asset)))
        {
            atlas.MembershipErrors.Add($"The pack returned {packed.spriteCount} Sprites for {atlas.Sprites.Length} " +
                "resolved inputs, or one of the source Sprites cannot bind.");
            return false;
        }
        if (!pages.Values.Any(x => x.Kind == "Primary")) return false;

        bool mapped = true;
        foreach (var group in atlas.Sprites.GroupBy(x => x.Name))
        {
            if (group.Count() != 1)
            {
                atlas.Warnings.Add($"Several imported Sprites are named {group.Key}. " +
                    "The public name lookup cannot determine their individual pages.");
                // Validate the duplicate-named source handles directly when Unity has bound them.
                foreach (var source in group)
                    mapped &= MapSprite(source, source.Asset);
                continue;
            }

            var original = group.First();
            Sprite sprite = packed.GetSprite(original.Name);
            try { mapped &= MapSprite(original, sprite); }
            finally { if (sprite != null && !EditorUtility.IsPersistent(sprite)) Object.DestroyImmediate(sprite); }
        }
        return mapped;

        bool MapSprite(UiAtlasSprite source, Sprite sprite)
        {
            if (sprite != null && sprite.packed && sprite.rect.width == source.Width && sprite.rect.height == source.Height &&
                pages.TryGetValue(sprite.texture, out var page) && page.Kind == "Primary")
            {
                page.Members.Add($"{source.Name} ({source.Path}, {source.Guid}:{source.LocalId})");
                return true;
            }
            atlas.Warnings.Add($"Could not verify the packed rect and primary page of {source.Path} [{source.Name}].");
            return false;
        }
    }

    private static UiAtlasPage[] SortedPages(IEnumerable<UiAtlasPage> pages) => pages
        .OrderBy(p => p.Kind == "Primary" ? 0 : 1).ThenBy(p => p.Index).ThenBy(p => p.Kind, StringComparer.Ordinal).ToArray();
}
