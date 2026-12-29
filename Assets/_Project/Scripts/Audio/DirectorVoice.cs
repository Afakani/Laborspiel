using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PlanErfuellt
{
    /// <summary>
    /// Findet zu einem Satz des Direktors die gesprochene Datei (D234). Dateiname = Textpfad mit Bindestrichen, z. B.
    /// director.shouts[0][1] → director-shouts-0-1. Eigene Aufnahmen (Resources/Kommissar/Eigene) gehen vor der erzeugten
    /// Stimme (Resources/Kommissar, Tools/gen_director_voice.py). Kein Treffer: null, dann grummelt er wie früher.
    /// </summary>
    public class DirectorVoice
    {
        public const string Folder = "Kommissar/";
        public const string OwnFolder = "Kommissar/Eigene/";
        static readonly string[] Roots = { "ui.intro.lines", "ui.directorPunch.lines", "ui.tutorial.steps", "ui.wardrobe.parts", "siberia", "director" };

        readonly Dictionary<string, string> keys = new Dictionary<string, string>();
        readonly List<(Regex pattern, string key)> templates = new List<(Regex, string)>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public DirectorVoice(TextDatabase texts)
        {
            foreach (var root in Roots)
                foreach (var (path, text) in texts.AllUnder(root))
                {
                    if (text.Length == 0) continue;
                    // Sätze mit Platzhaltern ({plan}) passen auf jeden eingesetzten Wert
                    if (text.Contains("{")) templates.Add((new Regex("^" + Regex.Replace(Regex.Escape(text), @"\\\{\w+}", ".+") + "$", RegexOptions.Singleline), KeyOf(path)));
                    else if (!keys.ContainsKey(text)) keys[text] = KeyOf(path);
                }
        }

        /// <summary>Textpfad als Dateiname.</summary>
        public static string KeyOf(string path) => path.Replace("][", "-").Replace("[", "-").Replace("].", "-").Replace("]", "").Replace(".", "-");

        /// <summary>Dateiname zum Satz oder null.</summary>
        public string Find(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            if (keys.TryGetValue(line, out var key)) return key;
            foreach (var t in templates)
                if (t.pattern.IsMatch(line)) return t.key;
            return null;
        }

        /// <summary>Aufnahme zum Satz (eigene zuerst) oder null.</summary>
        public AudioClip Clip(string line)
        {
            string key = Find(line);
            if (key == null) return null;
            if (clips.TryGetValue(key, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(OwnFolder + key);
            if (clip == null) clip = Resources.Load<AudioClip>(Folder + key);
            clips[key] = clip;
            return clip;
        }
    }
}
