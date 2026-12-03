using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Zillneuron.Utilities;
using Zillneuron.Blockmates.Services.SignIn;

public class LocalizationManager : MonoSingleton<LocalizationManager>
{
    private const string TranslationFilePathTemplate = "Translations/{0}.json";
    private Dictionary<string, string> translations;
    private ELanguageCode? loadedLanguage;
    private ELanguageCode requestedLanguage;
    private Task loadingTask;

    public ELanguageCode LanguageCode { get {  return AccountService.Instance.LanguageCode; }  }

    /// <summary>True when the phrases of <paramref name="languageCode"/> are the ones GetPhrase returns.</summary>
    public bool IsLoaded(ELanguageCode languageCode)
    {
        return translations != null && loadedLanguage == languageCode;
    }

    /// <summary>Loads a language. A request for the language already loading reuses that load.</summary>
    public Task Initialize(ELanguageCode languageCode)
    {
        if (loadingTask != null && !loadingTask.IsCompleted && requestedLanguage == languageCode)
        {
            return loadingTask;
        }

        requestedLanguage = languageCode;
        loadingTask = LoadAsync(languageCode);
        return loadingTask;
    }

    private async Task LoadAsync(ELanguageCode languageCode)
    {
        var loadedTranslations = new Dictionary<string, string>();
        string path = Path.Combine(Application.streamingAssetsPath, string.Format(TranslationFilePathTemplate, languageCode));
#if UNITY_ANDROID && !UNITY_EDITOR
        // Android packages StreamingAssets inside the APK.
        using var request = UnityWebRequest.Get(path);
        await request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new IOException("Could not load the translation file: " + request.error);
        }
        string translationJson = request.downloadHandler.text;
#else
        string translationJson = await File.ReadAllTextAsync(path);
#endif
        TranslationData translationData = JsonUtility.FromJson<TranslationData>(translationJson);

        for (int i = 0; i < translationData.Phrases.Length; i++)
        {
            loadedTranslations.Add(translationData.Phrases[i].Key, translationData.Phrases[i].Value);
        }

        // An older request that finishes late must not replace the language asked for since.
        if (languageCode == requestedLanguage)
        {
            translations = loadedTranslations;
            loadedLanguage = languageCode;
        }
    }

    public string GetPhrase(string phraseKey)
    {
        if (translations != null && translations.TryGetValue(phraseKey, out string phrase))
        {
            return phrase;
        }

        // A phrase missing from one language file must not break the whole screen; show the key instead.
        Debug.LogWarning("Missing translation phrase: " + phraseKey);
        return phraseKey;
    }
}
