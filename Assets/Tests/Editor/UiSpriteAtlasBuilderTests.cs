using System;
using System.Linq;
using Blockmates.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

public sealed class UiSpriteAtlasBuilderTests
{
    [TestCase(1024, 1024, UiAtlasStatus.Pass)]
    [TestCase(1024, 512, UiAtlasStatus.Pass)]
    [TestCase(512, 1024, UiAtlasStatus.Pass)]
    [TestCase(512, 512, UiAtlasStatus.Pass)]
    [TestCase(2048, 1024, UiAtlasStatus.Fail)]
    [TestCase(1024, 2048, UiAtlasStatus.Fail)]
    [TestCase(4096, 4096, UiAtlasStatus.Fail)]
    public void ValidatesBothPageAxes(int width, int height, UiAtlasStatus expected)
    {
        var result = UiAtlasPolicy.Evaluate(Atlas(), Fresh(Page(width, height)));
        Assert.That(result.PackedPages, Is.EqualTo(expected));
        Assert.That(result.Status, Is.EqualTo(expected));
    }

    [Test]
    public void RejectsTwoIndividuallyCompliantPrimaryPages()
    {
        var result = UiAtlasPolicy.Evaluate(Atlas(), Fresh(Page(1024, 1024), Page(1024, 512)));
        Assert.That(result.PackedPages, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(result.Errors.Single(), Does.Contain("2 primary"));
    }

    [Test]
    public void FailsForAnyMeasuredOversizedPageEvenIfOtherEvidenceIsIncomplete()
    {
        var oversized = Page(512, 2048, "Secondary mask");
        var evidence = Fresh(Page(512, 512), oversized, Page(0, 0));
        evidence.PackedBindingsVerified = false;
        var result = UiAtlasPolicy.Evaluate(Atlas(), evidence);
        Assert.That(result.PackedPages, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(result.Errors.Single(), Does.Contain("Secondary mask").And.Contain("512 × 2048"));
    }

    [Test]
    public void NonemptyAtlasWithoutPagesIsUnverified()
    {
        var result = UiAtlasPolicy.Evaluate(Atlas(), Fresh());
        Assert.That(result.Inspection.Sprites.Length, Is.EqualTo(1));
        Assert.That(result.PackedPages, Is.EqualTo(UiAtlasStatus.Unverified));
    }

    [TestCase(1024, UiAtlasGeometry.Boundary)]
    [TestCase(1025, UiAtlasGeometry.Oversized)]
    public void InputGeometryIsIndependentOfMeasuredOutput(int width, UiAtlasGeometry expected)
    {
        var atlas = Atlas();
        atlas.Sprites[0].Width = width;
        var result = UiAtlasPolicy.Evaluate(atlas, Fresh(Page(1024, 1024)));
        Assert.That(result.InputGeometry, Is.EqualTo(expected));
        Assert.That(result.Status, Is.EqualTo(UiAtlasStatus.Pass));
        if (expected == UiAtlasGeometry.Oversized)
            Assert.That(result.Warnings.Single(), Does.Contain(atlas.Sprites[0].Path)
                .And.Contain("1025 × 512").And.Contain("Review its importer"));
    }

    [TestCase(1024, true, 2048, 2048)]
    [TestCase(1024, false, 2048, 1024)]
    [TestCase(4096, false, 1024, 4096)]
    [TestCase(4096, true, 1024, 1024)]
    public void AppliesPlatformOverridePrecedence(int standard, bool overridden, int platform, int effective)
    {
        Assert.That(UiAtlasPolicy.EffectiveMax(standard, overridden, platform), Is.EqualTo(effective));
    }

    [Test]
    public void RejectsIncorrectEffectivePlatformLimit()
    {
        var atlas = Atlas();
        atlas.IosConfiguredMax = atlas.IosEffectiveMax = 4096;
        UiAtlasPolicy.CheckPlatformCaps(atlas);
        var result = UiAtlasPolicy.Evaluate(atlas, Fresh(Page(512, 512)));
        Assert.That(result.Configuration, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(result.Errors.Single(), Does.Contain("iOS").And.Contain("effective 4096"));
    }

    [Test]
    public void ReportsMissingManagedAtlas()
    {
        var atlas = Atlas();
        UiAtlasPolicy.CheckStructure(atlas, false, new[] { "guid:1" });
        var result = UiAtlasPolicy.Evaluate(atlas, new UiAtlasEvidence());
        Assert.That(result.Status, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(result.Errors, Has.Some.Contains("missing"));
    }

    [Test]
    public void ReportsUnexpectedPackablesAndMembers()
    {
        var atlas = Atlas();
        atlas.Packables = new[] { "Assets/Art/UI/Unrelated" };
        UiAtlasPolicy.CheckStructure(atlas, true, new[] { "other-guid:2" });
        var result = UiAtlasPolicy.Evaluate(atlas, Fresh(Page(512, 512)));
        Assert.That(result.Membership, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(result.Errors, Has.Some.Contains("1 missing, 1 extra"));
    }

    [Test]
    public void ExplainsUnavailableTargetSupportAndActiveTargetMismatch()
    {
        Assert.That(UiAtlasPolicy.PackingUnavailable(BuildTarget.iOS, BuildTarget.Android, false),
            Does.Contain("build support is unavailable"));
        Assert.That(UiAtlasPolicy.PackingUnavailable(BuildTarget.iOS, BuildTarget.Android, true),
            Does.Contain("active target is Android"));
        Assert.That(UiAtlasPolicy.PackingUnavailable(BuildTarget.Android, BuildTarget.Android, true), Is.Null);
    }

    [TestCase(UiAtlasPageOrigin.Cached, BuildTarget.Android, true, true)]
    [TestCase(UiAtlasPageOrigin.FreshTargetPack, BuildTarget.iOS, true, true)]
    [TestCase(UiAtlasPageOrigin.FreshTargetPack, BuildTarget.Android, false, true)]
    [TestCase(UiAtlasPageOrigin.FreshTargetPack, BuildTarget.Android, true, false)]
    public void StaleWrongPlatformOrUnassociatedPagesCannotPass(
        UiAtlasPageOrigin origin, BuildTarget target, bool current, bool bound)
    {
        var evidence = Fresh(Page(1024, 1024));
        evidence.Origin = origin;
        evidence.Target = target;
        evidence.InputStateVerified = current;
        evidence.PackedBindingsVerified = bound;
        Assert.That(UiAtlasPolicy.Evaluate(Atlas(), evidence).PackedPages, Is.EqualTo(UiAtlasStatus.Unverified));
    }

    [Test]
    public void InactiveTargetReportsGeometryForTheActiveImportPlatform()
    {
        var atlas = Atlas();
        atlas.Target = BuildTarget.iOS;
        atlas.Sprites[0].Width = 2048;
        var evidence = Fresh(Page(1024, 1024));
        evidence.Target = BuildTarget.iOS;
        var result = UiAtlasPolicy.Evaluate(atlas, evidence);
        Assert.That(result.PackedPages, Is.EqualTo(UiAtlasStatus.Unverified));
        Assert.That(result.Warnings, Has.Some.Contains("2048 × 512 on Android"));
    }

    [Test]
    public void NormalizationIsIdempotentAndPreservesOtherSettings()
    {
        var settings = new TextureImporterPlatformSettings
        {
            name = "iPhone", maxTextureSize = 2048, overridden = true,
            format = TextureImporterFormat.ASTC_8x8, compressionQuality = 75
        };
        Assert.That(UiAtlasPolicy.NormalizeMax(settings, Atlas().Group), Is.True);
        Assert.That(UiAtlasPolicy.NormalizeMax(settings, Atlas().Group), Is.False);
        Assert.That(settings.maxTextureSize, Is.EqualTo(1024));
        Assert.That(settings.name, Is.EqualTo("iPhone"));
        Assert.That(settings.overridden, Is.True);
        Assert.That(settings.format, Is.EqualTo(TextureImporterFormat.ASTC_8x8));
        Assert.That(settings.compressionQuality, Is.EqualTo(75));
    }

    [Test]
    public void TargetedInspectionSelectsOneGroupAndRejectsUnmanagedPaths()
    {
        var loading = UiSpriteAtlasBuilder.ManagedGroups.Single(x => x.Name == "Loading");
        var siblingHashes = UiSpriteAtlasBuilder.ManagedGroups.Where(x => x != loading).Select(x => x.AtlasPath)
            .ToDictionary(path => path, AssetDatabase.GetAssetDependencyHash);
        var result = UiSpriteAtlasBuilder.Inspect(BuildTarget.Android, loading.AtlasPath).Single();
        Assert.That(result.Inspection.Group, Is.EqualTo(loading));
        Assert.That(result.PackedPages, Is.EqualTo(UiAtlasStatus.Unverified));
        foreach (var sibling in siblingHashes)
            Assert.That(AssetDatabase.GetAssetDependencyHash(sibling.Key), Is.EqualTo(sibling.Value));
        Assert.Throws<ArgumentException>(() => UiSpriteAtlasBuilder.Inspect(BuildTarget.Android,
            "Assets/Art/Atlases/Unmanaged.spriteatlasv2"));
    }

    [TestCase("none")]
    [TestCase("configuration")]
    [TestCase("membership")]
    [TestCase("oversized")]
    [TestCase("unverified")]
    [TestCase("incomplete")]
    [TestCase("extra-page")]
    public void BuildGateRequiresEveryManagedAtlasToPass(string problem)
    {
        var results = UiSpriteAtlasBuilder.ManagedGroups.Select(group =>
        {
            var atlas = Atlas(group);
            var evidence = Fresh(Page(group.MaximumSize, group.MaximumSize));
            if (group == UiSpriteAtlasBuilder.ManagedGroups[0])
            {
                if (problem == "configuration") atlas.ConfigurationErrors.Add("Bad cap.");
                if (problem == "membership") atlas.MembershipErrors.Add("Missing member.");
                if (problem == "oversized") evidence.Pages[0].Width = group.MaximumSize * 2;
                if (problem == "extra-page") evidence = Fresh(Page(512, 512), Page(512, 512));
                if (problem == "unverified") evidence = new UiAtlasEvidence { Problem = "No target evidence." };
            }
            return UiAtlasPolicy.Evaluate(atlas, evidence);
        }).ToArray();

        if (problem == "none")
            Assert.DoesNotThrow(() => UiSpriteAtlasBuilder.EnsureBuildPasses(results));
        else
            Assert.Throws<BuildFailedException>(() => UiSpriteAtlasBuilder.EnsureBuildPasses(
                problem == "incomplete" ? results.Skip(1).ToArray() : results));
    }

    [TestCase(512, 512, 512)]
    [TestCase(1024, 1024, 1024)]
    [TestCase(2048, 2048, 1024)]
    [TestCase(2048, 2048, 2048)]
    public void AcceptsSinglePageWithinTheAuthorizedGroupLimit(int limit, int width, int height)
    {
        var group = new UiAtlasGroup("Fixture", Array.Empty<string>(), limit,
            limit == 2048 ? "Approved fixture exception." : null);
        var result = UiAtlasPolicy.Evaluate(Atlas(group), Fresh(Page(width, height)));
        Assert.That(result.Status, Is.EqualTo(UiAtlasStatus.Pass));
    }

    [TestCase(2048)]
    [TestCase(4096)]
    public void RejectsUnauthorizedOrExcessiveGroupPolicy(int limit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UiAtlasGroup("Fixture", Array.Empty<string>(),
            limit, limit == 4096 ? "A reason does not authorize this limit." : null));
    }

    [Test]
    public void RejectsAnUnapprovedAtlasIncrease()
    {
        var atlas = Atlas();
        atlas.DefaultMax = atlas.AndroidConfiguredMax = atlas.AndroidEffectiveMax = 2048;
        UiAtlasPolicy.CheckPlatformCaps(atlas);
        Assert.That(UiAtlasPolicy.Evaluate(atlas, Fresh(Page(512, 512))).Configuration, Is.EqualTo(UiAtlasStatus.Fail));
    }

    [Test]
    public void FreshPrimaryWithAuxiliaryTextureIsRejected()
    {
        var result = UiAtlasPolicy.Evaluate(Atlas(), Fresh(Page(512, 512), Page(512, 512, "Secondary normal")));
        Assert.That(result.Errors.Single(), Does.Contain("1 additional"));
        Assert.That(result.Status, Is.EqualTo(UiAtlasStatus.Fail));
    }

    [Test]
    public void MissingRequiredSourceCannotBeReplacedByAnotherSprite()
    {
        var group = new UiAtlasGroup("Fixture", new[] { "Required" });
        var atlas = Atlas(group);
        UiAtlasPolicy.CheckRequiredSprites(atlas);
        Assert.That(UiAtlasPolicy.Evaluate(atlas, Fresh(Page(512, 512))).Membership, Is.EqualTo(UiAtlasStatus.Fail));
        Assert.That(atlas.MembershipErrors.Single(), Does.Contain("Required.png"));
    }

    [Test]
    public void LiveTargetedSyncAndPackAreIdempotentAndLeaveSourceImportersAndSiblingsAlone()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            Assert.Ignore("Android must be active for this fresh packing fixture.");
        var loading = UiSpriteAtlasBuilder.ManagedGroups.Single(x => x.Name == "Loading");
        var files = UiSpriteAtlasBuilder.ManagedGroups.SelectMany(x => new[] { x.AtlasPath, x.AtlasPath + ".meta" })
            .Concat(System.IO.Directory.GetFiles(loading.Folder, "*.png.meta")).ToArray();
        var before = files.ToDictionary(x => x, System.IO.File.ReadAllBytes);
        Assert.That(UiSpriteAtlasBuilder.SynchronizeSettings(loading.AtlasPath), Is.Empty);
        Assert.That(UiSpriteAtlasBuilder.SynchronizeSettings(loading.AtlasPath), Is.Empty);
        var result = UiSpriteAtlasBuilder.PackAndValidate(BuildTarget.Android, loading.AtlasPath).Single();
        Assert.That(result.Status, Is.EqualTo(UiAtlasStatus.Pass));
        Assert.That(result.Pages.Length, Is.EqualTo(1));
        foreach (var path in files)
            Assert.That(System.IO.File.ReadAllBytes(path), Is.EqualTo(before[path]), path);
    }

    private static UiAtlasInspection Atlas(UiAtlasGroup group = null)
    {
        group = group ?? new UiAtlasGroup("Fixture", new[] { "Sprite" });
        return new UiAtlasInspection
        {
            Group = group, Target = BuildTarget.Android, ImportedSpriteTarget = BuildTarget.Android,
            DefaultMax = group.MaximumSize, AndroidConfiguredMax = group.MaximumSize,
            AndroidEffectiveMax = group.MaximumSize, IosConfiguredMax = group.MaximumSize, IosEffectiveMax = group.MaximumSize,
            Packables = new[] { group.Folder },
            Sprites = new[] { new UiAtlasSprite { Path = group.Folder + "/Sprite.png", Name = "Sprite",
                Guid = "guid", LocalId = 1, Width = 512, Height = 512 } }
        };
    }

    private static UiAtlasPage Page(int width, int height, string kind = "Primary") => new UiAtlasPage
        { Width = width, Height = height, Kind = kind };

    private static UiAtlasEvidence Fresh(params UiAtlasPage[] pages) => new UiAtlasEvidence
    {
        Pages = pages, Target = BuildTarget.Android, Origin = UiAtlasPageOrigin.FreshTargetPack,
        InputStateVerified = true, PackedBindingsVerified = true
    };
}
