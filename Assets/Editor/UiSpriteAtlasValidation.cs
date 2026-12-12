using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;

namespace Blockmates.Editor
{
    public enum UiAtlasStatus { Pass, Fail, Unverified }
    public enum UiAtlasGeometry { Fits, Boundary, Oversized }
    public enum UiAtlasPageOrigin { Unavailable, Cached, FreshTargetPack }

    public sealed class UiAtlasGroup
    {
        public string Name { get; }
        public string Folder => $"Assets/Art/UI/{Name}";
        public string AtlasPath => $"Assets/Art/Atlases/{Name}Atlas.spriteatlasv2";

        public int MaximumSize { get; }
        public string SizeExceptionReason { get; }
        internal IReadOnlyList<string> RequiredSpriteFiles { get; }

        internal UiAtlasGroup(string name, string[] requiredSpriteFiles, int maximumSize = UiAtlasPolicy.PreferredPageSize,
            string sizeExceptionReason = null)
        {
            if (maximumSize < 32 || !Mathf.IsPowerOfTwo(maximumSize) ||
                (maximumSize > UiAtlasPolicy.PreferredPageSize &&
                 (maximumSize != UiAtlasPolicy.ExceptionPageSize || string.IsNullOrWhiteSpace(sizeExceptionReason))))
                throw new ArgumentOutOfRangeException(nameof(maximumSize), "Use a power of two at or below the preferred size, or document the 2048 exception.");

            Name = name;
            MaximumSize = maximumSize;
            SizeExceptionReason = sizeExceptionReason;
            RequiredSpriteFiles = Array.AsReadOnly(requiredSpriteFiles);
        }
    }

    public sealed class UiAtlasSprite
    {
        public string Path { get; internal set; }
        public string Name { get; internal set; }
        public string Guid { get; internal set; }
        public long LocalId { get; internal set; }
        public float Width { get; internal set; }
        public float Height { get; internal set; }
        public UiAtlasGeometry Geometry(int maximumSize) => UiAtlasPolicy.Geometry(Width, Height, maximumSize);
        internal string Identity => $"{Guid}:{LocalId}";
        internal Sprite Asset { get; set; }
    }

    public sealed class UiAtlasPage
    {
        public int Index { get; internal set; }
        public string Kind { get; internal set; }
        public string Name { get; internal set; }
        public int Width { get; internal set; }
        public int Height { get; internal set; }
        public string Format { get; internal set; }
        public int MipCount { get; internal set; }
        public long? PayloadBytes { get; internal set; }
        public UiAtlasStatus Compliance(int maximumSize) => Width <= 0 || Height <= 0
            ? UiAtlasStatus.Unverified
            : Width <= maximumSize && Height <= maximumSize ? UiAtlasStatus.Pass : UiAtlasStatus.Fail;
        public List<string> Members { get; } = new List<string>();
    }

    public sealed class UiAtlasInspection
    {
        public UiAtlasGroup Group { get; internal set; }
        public BuildTarget Target { get; internal set; }
        public BuildTarget ImportedSpriteTarget { get; internal set; }
        public int DefaultMax { get; internal set; }
        public int AndroidConfiguredMax { get; internal set; }
        public int IosConfiguredMax { get; internal set; }
        public int AndroidEffectiveMax { get; internal set; }
        public int IosEffectiveMax { get; internal set; }
        public int RequestedEffectiveMax => Target == BuildTarget.Android ? AndroidEffectiveMax
            : Target == BuildTarget.iOS ? IosEffectiveMax : DefaultMax;
        public bool AndroidOverride { get; internal set; }
        public bool IosOverride { get; internal set; }
        public string PlatformFormats { get; internal set; }
        public string AtlasType { get; internal set; }
        public string PackingSettings { get; internal set; }
        public string[] Packables { get; internal set; } = Array.Empty<string>();
        public UiAtlasSprite[] Sprites { get; internal set; } = Array.Empty<UiAtlasSprite>();
        public List<string> ConfigurationErrors { get; } = new List<string>();
        public List<string> MembershipErrors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        internal SpriteAtlas Asset { get; set; }
    }

    internal sealed class UiAtlasEvidence
    {
        internal BuildTarget? Target;
        internal UiAtlasPageOrigin Origin;
        internal UiAtlasPage[] Pages = Array.Empty<UiAtlasPage>();
        internal string Problem;
        internal bool InputStateVerified;
        internal bool PackedBindingsVerified;
    }

    public sealed class UiAtlasResult
    {
        public UiAtlasInspection Inspection { get; internal set; }
        public UiAtlasStatus Configuration { get; internal set; }
        public UiAtlasStatus Membership { get; internal set; }
        public UiAtlasGeometry InputGeometry { get; internal set; }
        public UiAtlasStatus PackedPages { get; internal set; }
        public UiAtlasPageOrigin Verification { get; internal set; }
        public BuildTarget? EvidenceTarget { get; internal set; }
        public UiAtlasPage[] Pages { get; internal set; }
        public string[] Warnings { get; internal set; }
        public string[] Errors { get; internal set; }
        public UiAtlasStatus Status => Configuration == UiAtlasStatus.Fail || Membership == UiAtlasStatus.Fail ||
                                       PackedPages == UiAtlasStatus.Fail
            ? UiAtlasStatus.Fail : PackedPages;
    }

    internal static class UiAtlasPolicy
    {
        internal const int PreferredPageSize = 1024;
        internal const int ExceptionPageSize = 2048;

        internal static int EffectiveMax(int defaultMax, bool overridden, int platformMax)
            => overridden ? platformMax : defaultMax;

        internal static UiAtlasGeometry Geometry(float width, float height, int maximumSize)
        {
            float edge = Math.Max(width, height);
            if (edge > maximumSize) return UiAtlasGeometry.Oversized;
            return edge == maximumSize ? UiAtlasGeometry.Boundary : UiAtlasGeometry.Fits;
        }

        internal static bool NormalizeMax(TextureImporterPlatformSettings platform, UiAtlasGroup group)
        {
            if (platform.maxTextureSize == group.MaximumSize) return false;
            platform.maxTextureSize = group.MaximumSize;
            return true;
        }

        internal static void CheckPlatformCaps(UiAtlasInspection atlas)
        {
            Check("Default", atlas.DefaultMax, atlas.DefaultMax);
            Check("Android", atlas.AndroidConfiguredMax, atlas.AndroidEffectiveMax);
            Check("iOS", atlas.IosConfiguredMax, atlas.IosEffectiveMax);

            void Check(string name, int configured, int effective)
            {
                if (configured != atlas.Group.MaximumSize || effective != atlas.Group.MaximumSize)
                    atlas.ConfigurationErrors.Add($"{name} max is configured {configured}, effective {effective}. " +
                        $"Expected {atlas.Group.MaximumSize} for {atlas.Group.Name}. Run Synchronize Atlas Settings explicitly.");
            }
        }

        internal static void CheckStructure(UiAtlasInspection atlas, bool exists, IEnumerable<string> expectedIdentities)
        {
            if (!exists)
            {
                atlas.ConfigurationErrors.Add("Required V2 Master atlas is missing or failed to import. " +
                    "Check its asset path, or explicitly create it from its managed folder if absent.");
                atlas.MembershipErrors.Add("Membership cannot be verified without the managed atlas.");
                return;
            }

            if (atlas.Packables.Length != 1 || atlas.Packables[0] != atlas.Group.Folder)
                atlas.MembershipErrors.Add($"Expected the single folder packable {atlas.Group.Folder}. " +
                    "Review the atlas Objects for Packing in the Inspector.");

            var expected = new HashSet<string>(expectedIdentities, StringComparer.Ordinal);
            var resolved = new HashSet<string>(atlas.Sprites.Select(x => x.Identity), StringComparer.Ordinal);
            if (expected.Count == 0)
                atlas.MembershipErrors.Add("The managed source folder contains no imported Sprites.");
            if (!expected.SetEquals(resolved))
                atlas.MembershipErrors.Add($"Resolved membership differs from the managed folder " +
                    $"({expected.Except(resolved).Count()} missing, {resolved.Except(expected).Count()} extra).");
        }

        internal static void CheckRequiredSprites(UiAtlasInspection atlas)
        {
            var present = new HashSet<string>(atlas.Sprites.Select(x => x.Path), StringComparer.Ordinal);
            foreach (var file in atlas.Group.RequiredSpriteFiles)
            {
                var path = $"{atlas.Group.Folder}/{file}.png";
                if (!present.Contains(path))
                    atlas.MembershipErrors.Add($"Required Sprite is missing or no longer imported as a Sprite: {path}.");
            }
        }

        internal static UiAtlasResult Evaluate(UiAtlasInspection atlas, UiAtlasEvidence evidence)
        {
            var warnings = new List<string>(atlas.Warnings);
            var errors = atlas.ConfigurationErrors.Concat(atlas.MembershipErrors).ToList();
            var geometry = UiAtlasGeometry.Fits;
            foreach (var sprite in atlas.Sprites)
            {
                var spriteGeometry = sprite.Geometry(atlas.Group.MaximumSize);
                if ((int)spriteGeometry > (int)geometry) geometry = spriteGeometry;
                if (spriteGeometry == UiAtlasGeometry.Oversized)
                    warnings.Add($"{sprite.Path} [{sprite.Name}, {sprite.Guid}:{sprite.LocalId}] imports at " +
                        $"{sprite.Width:g} × {sprite.Height:g} on {atlas.ImportedSpriteTarget}. Review its importer in Unity.");
            }

            var output = UiAtlasStatus.Unverified;
            if (evidence.Origin != UiAtlasPageOrigin.FreshTargetPack)
                warnings.Add(evidence.Problem ?? "Available Inspector pages are cached with unknown target or freshness.");
            else if (evidence.Target != atlas.Target || atlas.ImportedSpriteTarget != atlas.Target ||
                     !evidence.InputStateVerified)
                warnings.Add(evidence.Problem ?? "Packed evidence does not match this target and current inputs.");
            else
            {
                foreach (var page in evidence.Pages.Where(p => p.Compliance(atlas.Group.MaximumSize) == UiAtlasStatus.Fail))
                {
                    output = UiAtlasStatus.Fail;
                    errors.Add($"{atlas.Target} {page.Kind} page {page.Index} measures {page.Width} × {page.Height} " +
                        $"and exceeds the authorized {atlas.Group.MaximumSize} on at least one axis. Review the listed Sprite inputs.");
                }
                if (output != UiAtlasStatus.Fail)
                {
                    int primaryCount = evidence.Pages.Count(p => p.Kind == "Primary");
                    if (evidence.Pages.Length == 0 || evidence.Pages.Any(p => p.Compliance(atlas.Group.MaximumSize) == UiAtlasStatus.Unverified))
                        warnings.Add("The targeted pack did not return a complete set of measurable pages.");
                    else if (primaryCount != 1 || evidence.Pages.Length != 1)
                    {
                        output = UiAtlasStatus.Fail;
                        errors.Add($"{atlas.Target} fresh pack generated {primaryCount} primary and " +
                            $"{evidence.Pages.Length - primaryCount} additional texture pages. Expected exactly one primary page. " +
                            "Review source sizes and packing before building.");
                    }
                    else if (!evidence.PackedBindingsVerified)
                        warnings.Add(evidence.Problem ?? "Packed Sprite bindings could not be verified.");
                    else
                        output = UiAtlasStatus.Pass;
                }
            }

            return new UiAtlasResult
            {
                Inspection = atlas, Configuration = Status(atlas.ConfigurationErrors),
                Membership = Status(atlas.MembershipErrors), InputGeometry = geometry,
                PackedPages = output, Verification = evidence.Origin, EvidenceTarget = evidence.Target,
                Pages = evidence.Pages, Warnings = warnings.ToArray(), Errors = errors.ToArray()
            };
        }

        internal static string PackingUnavailable(BuildTarget requested, BuildTarget active, bool targetSupported)
        {
            if (requested != BuildTarget.Android && requested != BuildTarget.iOS)
                return $"{requested} is outside the managed Android/iOS packing policy.";
            if (!targetSupported)
                return $"{requested} build support is unavailable in this Editor.";
            if (requested != active)
                return $"The requested target is {requested}, but the active target is {active}. " +
                    "Switch the active build platform explicitly before verifying pages.";
            return null;
        }

        private static UiAtlasStatus Status(List<string> errors) => errors.Count == 0 ? UiAtlasStatus.Pass : UiAtlasStatus.Fail;
    }
}
