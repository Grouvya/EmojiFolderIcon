using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace EmojiFolderIcon.Core
{
    public static class EmojiSearch
    {
        private sealed class Annotation
        {
            public string Name { get; set; } = "";
            public List<string> Terms { get; } = new();
        }

        private static readonly Lazy<Dictionary<string, Annotation>> Annotations = new(LoadAnnotations);

        public static string GetName(string emoji)
        {
            return Annotations.Value.TryGetValue(Normalize(emoji), out var annotation) &&
                   !string.IsNullOrEmpty(annotation.Name)
                ? annotation.Name
                : emoji;
        }

        public static bool Matches(string emoji, string category, string? query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;

            query = query.Trim();
            string normalizedEmoji = Normalize(emoji);
            Annotations.Value.TryGetValue(normalizedEmoji, out var annotation);
            foreach (string word in query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                string normalizedWord = Normalize(word);
                bool matchesEmoji = normalizedWord.Length > 0 &&
                                    normalizedEmoji.Contains(normalizedWord, StringComparison.Ordinal);
                bool matchesAnnotation = annotation != null &&
                    (annotation.Name.Contains(word, StringComparison.OrdinalIgnoreCase) ||
                     annotation.Terms.Exists(term => term.Contains(word, StringComparison.OrdinalIgnoreCase)));
                if (!matchesEmoji && !category.Contains(word, StringComparison.OrdinalIgnoreCase) && !matchesAnnotation)
                    return false;
            }
            return true;
        }

        private static string Normalize(string value) => value.Replace("\uFE0F", "").Replace("\uFE0E", "");

        private static Dictionary<string, Annotation> LoadAnnotations()
        {
            var result = new Dictionary<string, Annotation>(StringComparer.Ordinal);
            foreach (string resource in new[] { "EmojiFolderIcon.Annotations", "EmojiFolderIcon.DerivedAnnotations" })
            {
                using var stream = typeof(EmojiSearch).Assembly.GetManifestResourceStream(resource)
                    ?? throw new InvalidDataException($"Missing emoji annotation resource: {resource}");
                using var reader = XmlReader.Create(stream, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Ignore,
                    XmlResolver = null
                });
                foreach (var element in XDocument.Load(reader).Descendants("annotation"))
                {
                    string? emoji = (string?)element.Attribute("cp");
                    if (string.IsNullOrEmpty(emoji) || string.IsNullOrWhiteSpace(element.Value))
                        continue;
                    string key = Normalize(emoji);
                    if (!result.TryGetValue(key, out var annotation))
                        result.Add(key, annotation = new Annotation());
                    if ((string?)element.Attribute("type") == "tts")
                        annotation.Name = element.Value;
                    else
                        annotation.Terms.Add(element.Value);
                }
            }
            return result;
        }
    }
}
