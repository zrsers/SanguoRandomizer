using System.Text;
using SoulsFormats;

namespace SanguoRandomizer.Core;

public sealed class RandomizerOptions
{
    /// <summary>The Elden Ring "Game" folder (the one that contains eldenring.exe and msg\).</summary>
    public string GameDir { get; set; } = "";

    /// <summary>Where the generated msg\&lt;lang&gt;\*.msgbnd.dcx files go (ignored when OverwriteGame is true).</summary>
    public string OutputDir { get; set; } = "";

    /// <summary>Write straight into the game's msg folder (originals are backed up once as *.bak_sanguo).</summary>
    public bool OverwriteGame { get; set; }

    /// <summary>Language folder names under msg\, e.g. zhoTW, zhoCN.</summary>
    public List<string> Languages { get; set; } = new();

    public string Seed { get; set; } = "";

    /// <summary>Text file, one quote per line (UTF-8).</summary>
    public string QuotesPath { get; set; } = "";

    public bool RandomizePlaceNames { get; set; }

    /// <summary>Optional separate list for place names. Empty = use short lines from the quote file.</summary>
    public string PlaceNamesPath { get; set; } = "";

    /// <summary>Quotes longer than this (in characters) are not used for dialogue. 0 = no limit.</summary>
    public int MaxQuoteLength { get; set; } = 80;

    /// <summary>Maximum length for place-name replacements.</summary>
    public int MaxPlaceLength { get; set; } = 16;
}

public static class Randomizer
{
    public const string BackupSuffix = ".bak_sanguo";

    public static List<string> ListLanguages(string gameDir)
    {
        string msg = Path.Combine(gameDir, "msg");
        if (!Directory.Exists(msg)) return new List<string>();
        return Directory.GetDirectories(msg)
            .Select(d => Path.GetFileName(d)!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Read a one-quote-per-line text file. Blank lines and lines starting with # or // are ignored. A literal "\n" becomes a line break.</summary>
    public static List<string> LoadLines(string path, int maxLength)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (string raw in File.ReadAllLines(path, new UTF8Encoding(false)))
        {
            string line = raw.Trim().TrimStart('\uFEFF');
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("//")) continue;
            line = line.Replace("\\n", "\n");
            if (maxLength > 0 && line.Replace("\n", "").Length > maxLength) continue;
            if (seen.Add(line)) result.Add(line);
        }
        return result;
    }

    private enum Kind { None, Talk, Place }

    private static Kind Classify(string fmgBaseName, bool places)
    {
        string n = fmgBaseName.ToLowerInvariant();
        if (n.StartsWith("talkmsg")) return Kind.Talk;
        if (places && n.StartsWith("placename")) return Kind.Place;
        return Kind.None;
    }

    private static readonly HashSet<string> PlaceholderTexts = new(StringComparer.OrdinalIgnoreCase)
    {
        "%null%", "(dummyText)", "dummy", "DLC dummy",
    };

    private static bool IsEmptyText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return true;
        string t = text.Trim();
        return PlaceholderTexts.Contains(t) || t.StartsWith("[ERROR]", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// TalkMsg_FemalePC_Alt(.dlcNN) holds alternative lines for a female player character and uses the
    /// same entry IDs as TalkMsg. Giving both the same category makes the same ID pick the same quote,
    /// so the subtitle does not change depending on the player's body type.
    /// </summary>
    private static string CategoryOf(string baseNameLower) => baseNameLower.Replace("_femalepc_alt", "");

    private static string FileNameOnly(string name)
    {
        int i = name.LastIndexOfAny(new[] { '\\', '/' });
        return i >= 0 ? name.Substring(i + 1) : name;
    }

    public static void Run(RandomizerOptions o, Action<string> log)
    {
        if (!Directory.Exists(Path.Combine(o.GameDir, "msg")))
            throw new InvalidOperationException("遊戲資料夾裡找不到 msg 資料夾。請選擇含有 eldenring.exe 的 Game 資料夾。");
        if (string.IsNullOrWhiteSpace(o.Seed))
            throw new InvalidOperationException("種子碼是空的。");
        if (o.Languages.Count == 0)
            throw new InvalidOperationException("請至少勾選一個語言。");
        if (!File.Exists(o.QuotesPath))
            throw new InvalidOperationException("找不到台詞文檔。");
        if (!o.OverwriteGame && string.IsNullOrWhiteSpace(o.OutputDir))
            throw new InvalidOperationException("請選擇輸出資料夾。");

        // Oodle (oo2core_*_win64.dll) lives next to eldenring.exe.
        if (!Oodle.SearchPaths.Contains(o.GameDir)) Oodle.SearchPaths.Add(o.GameDir);

        // Diagnostics: which Oodle DLLs exist, and does this build contain the Oodle patch?
        var oodleDlls = Directory.GetFiles(o.GameDir, "oo2core*.dll").Select(Path.GetFileName).ToList();
        log(oodleDlls.Count > 0 ? $"Oodle：在遊戲資料夾找到 {string.Join(", ", oodleDlls)}" : "Oodle：遊戲資料夾裡找不到 oo2core*.dll");
        bool oodlePatched = typeof(Oodle).Assembly.GetType("SoulsFormats.OodleCompressor")
            ?.GetMethod("QueryVersion", new[] { typeof(IntPtr), typeof(string) }) != null;
        log(oodlePatched ? "Oodle 修補：已套用" : "Oodle 修補：【未套用】請用最新的 build.bat 重新編譯");

        var talkPool = LoadLines(o.QuotesPath, o.MaxQuoteLength);
        if (talkPool.Count == 0)
            throw new InvalidOperationException("台詞文檔裡沒有可用的台詞（可能全部超過字數上限）。");
        log($"台詞：{talkPool.Count} 句可用");

        List<string> placePool = new();
        if (o.RandomizePlaceNames)
        {
            if (!string.IsNullOrWhiteSpace(o.PlaceNamesPath))
            {
                if (!File.Exists(o.PlaceNamesPath)) throw new InvalidOperationException("找不到地名文檔。");
                placePool = LoadLines(o.PlaceNamesPath, o.MaxPlaceLength);
            }
            else
            {
                placePool = LoadLines(o.QuotesPath, o.MaxPlaceLength);
            }
            // Place names are single-line.
            placePool = placePool.Select(s => s.Replace("\n", "")).Distinct().ToList();
            if (placePool.Count == 0)
                throw new InvalidOperationException($"沒有 {o.MaxPlaceLength} 字以內的句子可以當地名。請另外提供地名文檔，或調高地名字數上限。");
            log($"地名：{placePool.Count} 個可用");
        }

        ulong seed = SeededRandom.SeedFromText(o.Seed);
        log($"種子碼：{o.Seed.Trim()}");

        int totalFiles = 0, totalEntries = 0;
        var seenFmgNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string lang in o.Languages)
        {
            string srcDir = Path.Combine(o.GameDir, "msg", lang);
            if (!Directory.Exists(srcDir)) { log($"[{lang}] 找不到資料夾，略過"); continue; }

            foreach (string srcPath in Directory.GetFiles(srcDir, "*.msgbnd.dcx").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                string bndName = Path.GetFileName(srcPath);

                // Always read from the pristine backup if we already replaced the original once.
                string readPath = File.Exists(srcPath + BackupSuffix) ? srcPath + BackupSuffix : srcPath;

                BND4 bnd = BND4.Read(readPath);
                int changedEntries = 0;

                // Pass 1: find the text files we care about.
                var parsed = new List<(BinderFile file, FMG fmg, string baseName, Kind kind)>();
                foreach (BinderFile file in bnd.Files)
                {
                    string baseName = FileNameOnly(file.Name ?? "");
                    if (baseName.EndsWith(".fmg", StringComparison.OrdinalIgnoreCase))
                        baseName = baseName.Substring(0, baseName.Length - 4);

                    seenFmgNames.Add(baseName);
                    Kind kind = Classify(baseName, o.RandomizePlaceNames);
                    if (kind == Kind.None) continue;

                    parsed.Add((file, FMG.Read(file.Bytes), baseName, kind));
                }

                // Place names: the same original name is stored under several IDs (area banner, map label,
                // ...). Treat every entry with identical original text as ONE place, so that all of them get
                // the same replacement. The group is keyed by its smallest (file, id), which is the same in
                // every msgbnd (the DLC bundles are supersets of the base one) and in every language.
                var placeGroup = new Dictionary<string, (string cat, int id)>(StringComparer.Ordinal);
                foreach (var p in parsed.Where(p => p.kind == Kind.Place))
                {
                    string cat = p.baseName.ToLowerInvariant();
                    foreach (FMG.Entry e in p.fmg.Entries)
                    {
                        if (IsEmptyText(e.Text)) continue;
                        string key = e.Text.Trim();
                        if (!placeGroup.TryGetValue(key, out var cur)
                            || string.CompareOrdinal(cat, cur.cat) < 0
                            || (cat == cur.cat && e.ID < cur.id))
                            placeGroup[key] = (cat, e.ID);
                    }
                }

                // Pass 2: replace.
                foreach (var (file, fmg, baseName, kind) in parsed)
                {
                    string category = CategoryOf(baseName.ToLowerInvariant());
                    int n = 0;
                    foreach (FMG.Entry entry in fmg.Entries)
                    {
                        if (IsEmptyText(entry.Text)) continue;

                        if (kind == Kind.Talk)
                        {
                            entry.Text = talkPool[SeededRandom.Pick(seed, category, entry.ID, talkPool.Count)];
                        }
                        else
                        {
                            var rep = placeGroup[entry.Text.Trim()];
                            entry.Text = placePool[SeededRandom.Pick(seed, rep.cat, rep.id, placePool.Count)];
                        }
                        n++;
                    }
                    if (n == 0) continue;
                    file.Bytes = fmg.Write();
                    changedEntries += n;
                    log($"[{lang}] {bndName} / {baseName}：{n} 條");
                }

                if (changedEntries == 0) continue;

                string writePath;
                if (o.OverwriteGame)
                {
                    if (!File.Exists(srcPath + BackupSuffix))
                    {
                        File.Copy(srcPath, srcPath + BackupSuffix);
                        log($"[{lang}] 已備份 {bndName} → {bndName}{BackupSuffix}");
                    }
                    writePath = srcPath;
                }
                else
                {
                    string outDir = Path.Combine(o.OutputDir, "msg", lang);
                    Directory.CreateDirectory(outDir);
                    writePath = Path.Combine(outDir, bndName);
                }

                try
                {
                    bnd.Write(writePath);
                }
                catch (Exception ex) when (bnd.Compression.Type != DCX.Type.DCX_DFLT)
                {
                    // The game accepts zlib (DFLT) compressed msgbnd files as well, so this is a safe fallback.
                    log($"[{lang}] {bndName}：原壓縮格式寫入失敗（{ex.Message}），改用 DFLT 壓縮");
                    bnd.Compression = new DCX.DcxDfltCompressionInfo(DCX.DfltCompressionPreset.DCX_DFLT_10000_44_9);
                    bnd.Write(writePath);
                }
                totalFiles++;
                totalEntries += changedEntries;
            }
        }

        if (totalEntries == 0)
        {
            log("警告：沒有找到任何可替換的對話文字（TalkMsg）。這些 msgbnd 檔裡的文字檔名稱如下，請把這段貼給作者：");
            log(string.Join(", ", seenFmgNames));
        }

        // Keep a note of which seed produced these files.
        string noteDir = o.OverwriteGame || string.IsNullOrWhiteSpace(o.OutputDir) ? AppContext.BaseDirectory : o.OutputDir;
        Directory.CreateDirectory(noteDir);
        File.WriteAllText(Path.Combine(noteDir, "sanguo_seed.txt"),
            $"seed={o.Seed.Trim()}{Environment.NewLine}languages={string.Join(",", o.Languages)}{Environment.NewLine}places={o.RandomizePlaceNames}{Environment.NewLine}",
            new UTF8Encoding(false));

        log($"完成：共輸出 {totalFiles} 個檔案，替換 {totalEntries} 條文字。");
    }

    /// <summary>Put the original files back (only for files that were overwritten in place).</summary>
    public static int RestoreBackups(string gameDir, IEnumerable<string> languages, Action<string> log)
    {
        int restored = 0;
        foreach (string lang in languages)
        {
            string dir = Path.Combine(gameDir, "msg", lang);
            if (!Directory.Exists(dir)) continue;
            foreach (string bak in Directory.GetFiles(dir, "*" + BackupSuffix))
            {
                string original = bak.Substring(0, bak.Length - BackupSuffix.Length);
                File.Copy(bak, original, overwrite: true);
                File.Delete(bak);
                restored++;
                log($"[{lang}] 已還原 {Path.GetFileName(original)}");
            }
        }
        log(restored == 0 ? "沒有找到備份檔。" : $"已還原 {restored} 個檔案。");
        return restored;
    }
}
