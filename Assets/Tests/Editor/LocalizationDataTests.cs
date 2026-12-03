using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

/// <summary>Every UI phrase key (PhraseCollection) exists, once and non-empty, in every shipped translation file.</summary>
[TestFixture]
public class LocalizationDataTests
{
    public static IEnumerable<ELanguageCode> Languages()
    {
        foreach (ELanguageCode code in Enum.GetValues(typeof(ELanguageCode)))
        {
            yield return code;
        }
    }

    private static List<string> PhraseKeys()
    {
        var keys = new List<string>();
        foreach (FieldInfo field in typeof(PhraseCollection).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.IsLiteral && field.FieldType == typeof(string))
            {
                keys.Add((string)field.GetRawConstantValue());
            }
        }

        return keys;
    }

    [TestCaseSource(nameof(Languages))]
    public void TranslationFileHasEveryPhraseOnce(ELanguageCode language)
    {
        // Same location LocalizationManager reads: StreamingAssets/Translations/<code>.json
        string path = Path.Combine(Application.streamingAssetsPath, "Translations", language + ".json");
        Assert.IsTrue(File.Exists(path), "missing " + path);

        TranslationData data = JsonUtility.FromJson<TranslationData>(File.ReadAllText(path));
        Assert.IsNotNull(data?.Phrases, "unreadable translation file " + path);

        var values = new Dictionary<string, string>();
        foreach (PhraseData phrase in data.Phrases)
        {
            Assert.IsFalse(string.IsNullOrEmpty(phrase.Key), language + ": phrase without key");
            Assert.IsFalse(values.ContainsKey(phrase.Key), language + ": duplicate key " + phrase.Key);
            values.Add(phrase.Key, phrase.Value);
        }

        foreach (string key in PhraseKeys())
        {
            Assert.IsTrue(values.TryGetValue(key, out string value), language + ": missing phrase " + key);
            Assert.IsFalse(string.IsNullOrWhiteSpace(value), language + ": empty phrase " + key);
        }
    }
}
