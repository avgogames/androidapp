using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CodeSprout.Core.Levels;
using CodeSprout.Core.Model;

namespace CodeSprout.Core.Progress
{
    /// <summary>
    /// Stars per level and the child's last program per level, as small text files in a folder.
    /// Writes go to a temp file that is then moved into place, so a crash never leaves a half
    /// written file. Unknown level ids, bad values and unreadable programs are ignored on load.
    /// </summary>
    public sealed class ProgressStore
    {
        private readonly string directory;
        private readonly HashSet<string> knownIds;
        private readonly Dictionary<string, int> stars = new Dictionary<string, int>();

        public event Action Changed;

        public ProgressStore(string directory, IEnumerable<Level> levels = null)
        {
            this.directory = directory;
            knownIds = new HashSet<string>((levels ?? LevelCatalog.Levels).Select(l => l.Id));
            Load();
        }

        public IReadOnlyDictionary<string, int> Stars => stars;

        public int StarsFor(string levelId) => stars.TryGetValue(levelId, out var s) ? s : 0;

        public int TotalStars => stars.Values.Sum();

        private string StarsPath => Path.Combine(directory, "stars.txt");

        private string ProgramPath(string levelId) => Path.Combine(directory, "programs", levelId + ".txt");

        private void Load()
        {
            stars.Clear();
            if (!File.Exists(StarsPath)) return;
            foreach (var line in File.ReadAllLines(StarsPath))
            {
                var parts = line.Split('=');
                if (parts.Length != 2) continue;
                var id = parts[0].Trim();
                if (!knownIds.Contains(id)) continue;
                if (int.TryParse(parts[1].Trim(), out var value) && value >= 1 && value <= 3) stars[id] = value;
            }
        }

        /// <summary>Keeps the best result: replaying a level for fewer stars never lowers the score.</summary>
        public void RecordSuccess(string levelId, int earned)
        {
            if (earned < 1 || earned > 3) throw new ArgumentOutOfRangeException(nameof(earned));
            stars[levelId] = Math.Max(earned, StarsFor(levelId));
            WriteAtomically(StarsPath, string.Join("\n", stars.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Key}={kv.Value}")));
            Changed?.Invoke();
        }

        public void SaveProgram(string levelId, Program program) => WriteAtomically(ProgramPath(levelId), ProgramCodec.Encode(program));

        public Program LoadProgram(string levelId)
        {
            var path = ProgramPath(levelId);
            return File.Exists(path) ? ProgramCodec.Decode(File.ReadAllText(path)) : null;
        }

        public void ResetAll()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            stars.Clear();
            Changed?.Invoke();
        }

        private static void WriteAtomically(string target, string text)
        {
            var folder = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            var temp = target + ".tmp";
            File.WriteAllText(temp, text);
            if (File.Exists(target)) File.Delete(target);
            File.Move(temp, target);
        }
    }

    /// <summary>Levels unlock in order: the first is always open, each next one opens when the previous is solved.</summary>
    public static class Unlocks
    {
        public static bool IsUnlocked(Level level, IReadOnlyDictionary<string, int> stars)
        {
            int index = LevelCatalog.IndexOf(level);
            if (index <= 0) return true;
            return stars.TryGetValue(LevelCatalog.Levels[index - 1].Id, out var s) && s > 0;
        }

        /// <summary>The first unsolved level: where Play on the home screen goes.</summary>
        public static Level NextToPlay(IReadOnlyDictionary<string, int> stars) =>
            LevelCatalog.Levels.FirstOrDefault(l => !stars.ContainsKey(l.Id)) ?? LevelCatalog.Levels.Last();
    }
}
