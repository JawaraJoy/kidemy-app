using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace KimeeKatalog;

internal static class Catalog
{
    public const string ExportFolder = "Kimee-Export";
    static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;
    static readonly Regex Core = new(@"\.(loader\.js|framework\.js|data|wasm)(\.(unityweb|gz|br))?$", RegexOptions.IgnoreCase);
    static readonly Regex Native = new(@"\.(wasm|js|data|json)\.(br|gz)$", RegexOptions.IgnoreCase);
    static readonly UTF8Encoding Utf8 = new(false);

    sealed record Asset(string Name, long Length, DateTime Modified, Func<Stream> Read);
    sealed record Game(string Name, string Source, bool Archived, DateTime Modified, List<Asset> Files);

    public static (string Path, int Count) Export(string source, string output, Action<string> progress)
    {
        source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
        output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(output));
        if (!Directory.Exists(source) || IgnoreCase.Equals(source, output))
            throw new IOException("Pilih folder sumber yang ada dan folder hasil yang berbeda.");
        var games = new List<Game>();
        var photos = new List<FileInfo>();
        var archives = new List<ZipArchive>();
        var notes = new List<string>();
        try
        {
            Scan(new DirectoryInfo(source), output, games, archives, photos);
            if (games.Count == 0) throw new InvalidDataException("Tidak ada build Unity WebGL. Pilih folder yang berisi index.html dan Build, atau ZIP per game.");
            var selected = games.GroupBy(g => g.Name, IgnoreCase).Select(group =>
            {
                // ZIP timestamps have two-second precision. Prefer the unpacked copy in a tie.
                var copies = group.OrderByDescending(g => g.Modified.Ticks / (TimeSpan.TicksPerSecond * 2))
                    .ThenBy(g => g.Archived).ThenBy(g => g.Source, StringComparer.Ordinal).ToArray();
                notes.Add($"{group.Key}\n  Dipakai: {copies[0].Source}");
                notes.AddRange(copies.Skip(1).Select(g => $"  Duplikat: {g.Source}"));
                return copies[0];
            }).OrderBy(g => Title(g.Name), IgnoreCase).ToArray();

            Directory.CreateDirectory(output);
            string id = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}"[..23];
            string staging = Path.Combine(output, ".kimee-" + id);
            string final = Path.Combine(output, "Katalog-" + id);
            Directory.CreateDirectory(staging);
            try
            {
                string site = Path.Combine(staging, "site");
                Directory.CreateDirectory(site);
                var cards = new StringBuilder();
                bool threaded = false;
                for (int i = 0; i < selected.Length; i++)
                {
                    Game game = selected[i];
                    string title = Title(game.Name);
                    progress($"{i+1}/{selected.Length} · {title}");
                    string route = $"games/{i+1:D3}";
                    string dest = Path.Combine(site, route);
                    WriteGame(game, dest);
                    threaded |= game.Files.Any(f => f.Name.Contains(".worker.js", StringComparison.OrdinalIgnoreCase));
                    string shortName = Regex.Replace(game.Name, @"^Island[_ -]*\d+[_ -]+", "", RegexOptions.IgnoreCase);
                    var photo = photos.Where(f => IgnoreCase.Equals(Path.GetFileNameWithoutExtension(f.Name), shortName))
                        .OrderByDescending(f => f.LastWriteTimeUtc).ThenBy(f => f.FullName, StringComparer.Ordinal).FirstOrDefault();
                    string pic = "";
                    if (photo != null)
                    {
                        string rel = $"covers/{i+1:D3}{photo.Extension.ToLowerInvariant()}";
                        Directory.CreateDirectory(Path.Combine(site, "covers"));
                        File.Copy(photo.FullName, Path.Combine(site, rel));
                        pic = $"<img src=\"{rel}\" alt=\"\" loading=\"lazy\">";
                    }
                    else pic = "<span class=\"play-art\" aria-hidden=\"true\">▶</span>";
                    string label = WebUtility.HtmlEncode(title);
                    cards.AppendLine($"<a class=\"card c{i%4}\" href=\"{route}/index.html\"><span class=\"art\">{pic}</span><span class=\"name\">{label}</span></a>");
                }
                using var template = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("KimeeKatalog.Menu.html")!);
                File.WriteAllText(Path.Combine(site, "index.html"), template.ReadToEnd().Replace("{{COUNT}}", selected.Length.ToString()).Replace("{{CARDS}}", cards.ToString()), Utf8);
                if (threaded)
                    File.WriteAllText(Path.Combine(site, "_headers"), "/*\n  Cross-Origin-Opener-Policy: same-origin\n  Cross-Origin-Embedder-Policy: require-corp\n", Utf8);
                progress("Membuat ZIP koleksi…");
                ZipFile.CreateFromDirectory(site, Path.Combine(staging, "Kimee-Katalog.zip"), CompressionLevel.Fastest, false);
                File.WriteAllLines(Path.Combine(staging, "Sumber build.txt"), notes, Utf8);
                Directory.Move(staging, final);
                return (final, selected.Length);
            }
            finally { if (Directory.Exists(staging)) Directory.Delete(staging, true); }
        }
        finally { foreach (var archive in archives) archive.Dispose(); }
    }

    static bool Skip(FileSystemInfo entry, string output) =>
        (entry.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System)) != 0 ||
        entry.Name.StartsWith('.') || entry.Name == "__MACOSX" ||
        (entry is DirectoryInfo && (IgnoreCase.Equals(entry.Name, ExportFolder) || IgnoreCase.Equals(entry.FullName, output)));

    static void Scan(DirectoryInfo dir, string output, List<Game> games, List<ZipArchive> archives, List<FileInfo> photos)
    {
        if (File.Exists(Path.Combine(dir.FullName, "index.html")) && Directory.Exists(Path.Combine(dir.FullName, "Build")))
        {
            var files = Walk(dir, output).Select(f => new Asset(Path.GetRelativePath(dir.FullName, f.FullName).Replace('\\','/'),
                f.Length, f.LastWriteTimeUtc, f.OpenRead)).ToList();
            games.Add(Identify(dir.Name, dir.FullName, false, files));
            return;
        }
        foreach (var entry in dir.EnumerateFileSystemInfos().Where(e => !Skip(e, output)))
        {
            if (entry is DirectoryInfo child) Scan(child, output, games, archives, photos);
            else if (entry is FileInfo file)
            {
                if (IgnoreCase.Equals(file.Extension, ".zip")) ScanZip(file, games, archives);
                else if (Regex.IsMatch(file.Extension, @"^\.(png|jpe?g|webp)$", RegexOptions.IgnoreCase) &&
                         dir.Name.Contains("screenshot", StringComparison.OrdinalIgnoreCase)) photos.Add(file);
            }
        }
    }

    static IEnumerable<FileInfo> Walk(DirectoryInfo dir, string output)
    {
        foreach (var entry in dir.EnumerateFileSystemInfos().Where(e => !Skip(e, output)))
            if (entry is DirectoryInfo child) { foreach (var f in Walk(child, output)) yield return f; }
            else if (entry is FileInfo file) yield return file;
    }

    static void ScanZip(FileInfo file, List<Game> games, List<ZipArchive> archives)
    {
        var archive = ZipFile.OpenRead(file.FullName);
        archives.Add(archive);
        var entries = archive.Entries.Where(e => e.Name.Length > 0)
            .Select(e => new Asset(e.FullName.Replace('\\', '/'), e.Length, e.LastWriteTime.UtcDateTime, e.Open))
            .Where(e => !e.Name.Split('/').Any(s => s.StartsWith('.') || s == "__MACOSX")).ToList();
        foreach (var index in entries.Where(e => Path.GetFileName(e.Name) == "index.html"))
        {
            string prefix = index.Name[..^"index.html".Length];
            if (!entries.Any(e => e.Name.StartsWith(prefix + "Build/", StringComparison.Ordinal))) continue;
            string name = prefix.Length == 0 ? Path.GetFileNameWithoutExtension(file.Name) : prefix.TrimEnd('/').Split('/')[^1];
            var files = entries.Where(e => e.Name.StartsWith(prefix, StringComparison.Ordinal))
                .Select(e => e with { Name = e.Name[prefix.Length..] }).ToList();
            games.Add(Identify(name, file.FullName + "!/" + prefix, true, files));
        }
    }

    static Game Identify(string name, string source, bool archived, List<Asset> files)
    {
        var runtime = files.Where(f => f.Name.StartsWith("Build/", StringComparison.Ordinal) && Core.IsMatch(f.Name)).ToList();
        foreach (string suffix in new[]{"loader.js","framework.js","data","wasm"})
            if (!runtime.Any(f => f.Length > 0 && IgnoreCase.Equals(Core.Match(f.Name).Groups[1].Value, suffix)))
                throw new InvalidDataException($"Build tidak lengkap ({suffix}): {source}");
        // Generic export folders are common. Use the loader name when it identifies the game.
        if (Regex.IsMatch(name, "^(Build|WebGL|HTML5)$", RegexOptions.IgnoreCase))
        {
            var loader = runtime.First(f => f.Name.EndsWith(".loader.js", StringComparison.OrdinalIgnoreCase));
            var stem = Path.GetFileName(loader.Name)[..^".loader.js".Length];
            if (!Regex.IsMatch(stem, "^(Build|WebGL|HTML5|[a-f0-9]{32})$", RegexOptions.IgnoreCase)) name = stem;
            else name = archived ? Path.GetFileNameWithoutExtension(source.Split('!')[0]) : Directory.GetParent(source)?.Name ?? name;
        }
        return new Game(name, source, archived, runtime.Max(f => f.Modified), files);
    }

    static string Title(string folder)
    {
        var name = Regex.Replace(folder, @"^Island[_ -]*\d+[_ -]+", "", RegexOptions.IgnoreCase);
        name = Regex.Replace(name, @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ").Replace('_',' ');
        return Regex.Replace(name, @"\b3 D\b", "3D").Trim();
    }

    static void WriteGame(Game game, string dest)
    {
        var index = game.Files.Single(f => f.Name == "index.html");
        using var reader = new StreamReader(index.Read());
        string html = reader.ReadToEnd();
        Directory.CreateDirectory(dest);
        foreach (var file in game.Files.Where(f => f != index))
        {
            var parts = file.Name.Split('/');
            if (parts.Any(p => p.Length == 0 || p == ".." || p.EndsWith('.') || p.EndsWith(' ') ||
                p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Regex.IsMatch(p, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", RegexOptions.IgnoreCase)))
                throw new InvalidDataException("Nama file tidak valid di " + game.Source);
            string rel = file.Name;
            bool unpack = rel.StartsWith("Build/", StringComparison.Ordinal) && Native.IsMatch(rel);
            if (unpack)
            {
                string oldName = parts[^1];
                rel = rel[..rel.LastIndexOf('.')];
                if (!html.Contains(oldName, StringComparison.Ordinal))
                    throw new InvalidDataException($"Template khusus mereferensikan {oldName} di luar index.html. Gunakan Unity Decompression Fallback untuk build ini: {game.Source}");
                html = html.Replace(oldName, Path.GetFileName(rel), StringComparison.Ordinal);
            }
            string target = Path.Combine(dest, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = file.Read();
            using var written = new FileStream(target, FileMode.CreateNew, FileAccess.Write);
            if (unpack)
            {
                using Stream decoded = file.Name.EndsWith(".br", StringComparison.OrdinalIgnoreCase)
                    ? new BrotliStream(input, CompressionMode.Decompress) : new GZipStream(input, CompressionMode.Decompress);
                decoded.CopyTo(written);
            }
            else input.CopyTo(written);
        }
        File.WriteAllText(Path.Combine(dest, "index.html"), html, Utf8);
    }
}
