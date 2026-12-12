using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.U2D;

namespace Blockmates.Editor
{
    // Unity 6.6's Inspector uses these internal accessors to enumerate primary, secondary
    // and split-alpha preview textures. The public SpriteAtlas API cannot enumerate pages.
    internal static class UiSpriteAtlasPreview
    {
        private static readonly MethodInfo Textures = Find("GetPreviewTextures", typeof(Texture2D[]), typeof(SpriteAtlas));
        private static readonly MethodInfo Alpha = Find("GetPreviewAlphaTextures", typeof(Texture2D[]), typeof(SpriteAtlas));
        private static readonly MethodInfo PageNumber = Find("GetPageNumberInAtlas", typeof(string), typeof(string));
        private static readonly MethodInfo SecondaryName = Find("GetSecondaryTextureNameInAtlas", typeof(string), typeof(string));

        internal static string AvailabilityProblem =>
            !Application.unityVersion.StartsWith("6000.6.", StringComparison.Ordinal)
                ? $"Atlas page enumeration has not been verified on Unity {Application.unityVersion}."
                : Textures == null || Alpha == null || PageNumber == null || SecondaryName == null
                    ? "The expected Unity 6.6 Inspector page accessors are unavailable." : null;

        internal static bool TryRead(SpriteAtlas atlas, out Dictionary<Texture2D, UiAtlasPage> pages, out string problem)
        {
            pages = new Dictionary<Texture2D, UiAtlasPage>();
            problem = AvailabilityProblem;
            if (problem != null) return false;

            try
            {
                var main = (Texture2D[])Textures.Invoke(null, new object[] { atlas });
                var alpha = (Texture2D[])Alpha.Invoke(null, new object[] { atlas });
                if (main == null || main.Length == 0 || main.Any(page => page == null))
                {
                    problem = "No complete Sprite Atlas preview is available.";
                    return false;
                }

                for (int i = 0; i < main.Length; ++i)
                {
                    var texture = main[i];
                    var number = (string)PageNumber.Invoke(null, new object[] { texture.name });
                    var secondary = (string)SecondaryName.Invoke(null, new object[] { texture.name });
                    if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int index) ||
                        secondary == null)
                        throw new InvalidOperationException($"Unity could not identify the preview texture {texture.name}.");
                    var kind = secondary.Length == 0 ? "Primary" : $"Secondary {secondary}";
                    pages.Add(texture, Describe(texture, index, kind));
                }

                if (alpha != null)
                {
                    for (int i = 0; i < alpha.Length; ++i)
                    {
                        if (alpha[i] == null || pages.ContainsKey(alpha[i])) continue;
                        if (i >= main.Length)
                            throw new InvalidOperationException("A split-alpha page has no corresponding texture page.");
                        var page = pages[main[i]];
                        pages.Add(alpha[i], Describe(alpha[i], page.Index, $"{page.Kind} split alpha"));
                    }
                }
                return true;
            }
            catch (Exception exception)
            {
                pages.Clear();
                problem = $"Unity could not enumerate the atlas preview pages: {exception.GetBaseException().Message}";
                return false;
            }
        }

        private static MethodInfo Find(string name, Type result, Type parameter)
        {
            var method = typeof(SpriteAtlasExtensions).GetMethod(name, BindingFlags.Static | BindingFlags.Public |
                BindingFlags.NonPublic, null, new[] { parameter }, null);
            return method?.ReturnType == result ? method : null;
        }

        private static UiAtlasPage Describe(Texture2D texture, int index, string kind)
        {
            var format = texture.graphicsFormat;
            var width = GraphicsFormatUtility.GetBlockWidth(format);
            var height = GraphicsFormatUtility.GetBlockHeight(format);
            var size = GraphicsFormatUtility.GetBlockSize(format);
            long? bytes = null;
            if (width > 0 && height > 0 && size > 0 && texture.mipmapCount > 0)
            {
                bytes = 0;
                for (int mip = 0; mip < texture.mipmapCount; ++mip)
                {
                    long x = Math.Max(1, texture.width >> mip);
                    long y = Math.Max(1, texture.height >> mip);
                    bytes += ((x + width - 1) / width) * ((y + height - 1) / height) * size;
                }
            }

            return new UiAtlasPage
            {
                Index = index, Kind = kind, Name = texture.name, Width = texture.width,
                Height = texture.height, Format = format.ToString(), MipCount = texture.mipmapCount, PayloadBytes = bytes
            };
        }
    }
}
