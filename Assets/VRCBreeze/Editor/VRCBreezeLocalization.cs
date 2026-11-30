
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace VRCBreeze
{
    public static class VRCBreezeLocalization
    {
        private const string LocalizationGUID = "26d24caea8e51d146b7e7c6a45a10688";
        private const int LanguageCount = 6;

        private static List<Dictionary<string, string>> cachedTexts;

        public static List<Dictionary<string, string>> LoadAll()
        {
            if (cachedTexts != null)
                return cachedTexts;

            cachedTexts = new List<Dictionary<string, string>>();

            for (int i = 0; i < LanguageCount; i++)
                cachedTexts.Add(new Dictionary<string, string>());

            string path = AssetDatabase.GUIDToAssetPath(LocalizationGUID);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return cachedTexts;

            using (StreamReader reader = new StreamReader(path))
            {
                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    string[] values = line.Split(';');

                    if (values.Length < LanguageCount + 1)
                        continue;

                    string key = values[0].TrimStart('\uFEFF');

                    if (string.IsNullOrWhiteSpace(key))
                        continue;

                    for (int i = 0; i < LanguageCount; i++)
                        cachedTexts[i][key] = values[i + 1];
                }
            }
            return cachedTexts;
        }

        public static Dictionary<string, string> GetLanguage(int language)
        {
            var texts = LoadAll();

            if (language < 0 || language >= texts.Count)
                return new Dictionary<string, string>();

            return texts[language];
        }

        public static void ClearCache()
        {
            cachedTexts = null;
        }
    }
}