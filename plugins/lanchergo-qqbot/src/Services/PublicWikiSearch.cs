using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace LauncherGo.QQBot.Services;

internal sealed class PublicWikiSearch(HttpClient client)
{
    internal const string Site = "https://vscn-studio.github.io/Civilization-Simulation-Wiki/";
    private const string Archive = "https://codeload.github.com/vscn-studio/Civilization-Simulation-Wiki/zip/refs/heads/main";
    private const string Docs = "Civilization-Simulation-Wiki-main/docs/";
    private readonly SemaphoreSlim _gate = new(1);
    private Section[] _sections = [];
    private DateTimeOffset _expires;

    internal sealed record Section(string Path, string Title, string Heading, string Anchor, string Text)
    {
        public string Url => Site + (Path.EndsWith("/index", StringComparison.Ordinal) ? Path[..^5]
            : Path == "index" ? "" : Path + ".html") + (Anchor.Length > 0 ? "#" + Uri.EscapeDataString(Anchor) : "");
    }

    public async Task<Section[]> SearchAsync(Uri source, string question, CancellationToken token)
    {
        var sections = await LoadAsync(token);
        var path = Uri.UnescapeDataString(source.AbsolutePath).TrimEnd('/');
        if (source.Host == "github.com")
        {
            path = Regex.Replace(path, @"^/vscn-studio/Civilization-Simulation-Wiki(?:/(?:blob|tree)/main(?:/docs)?)?(?:/|$)", "", RegexOptions.IgnoreCase);
            if (path.Equals("README.md", StringComparison.OrdinalIgnoreCase)) path = "";
        }
        else
            path = path["/Civilization-Simulation-Wiki".Length..].TrimStart('/');
        path = Regex.Replace(path, @"\.(?:html|mdx?)$", "", RegexOptions.IgnoreCase);
        var anchor = Uri.UnescapeDataString(source.Fragment.TrimStart('#'));
        var terms = Terms(question);
        if (path == "index" && anchor.Length == 0) path = "";
        if (path.Length == 0 && (terms.Length == 0 || anchor.Length > 0)) path = "index";
        if (path.Length > 0)
        {
            sections = sections.Where(s => s.Path.Equals(path, StringComparison.OrdinalIgnoreCase)
                || s.Path.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        if (anchor.Length > 0)
        {
            var anchored = sections.Where(s => anchor.Equals(s.Anchor, StringComparison.OrdinalIgnoreCase)
                || anchor.Equals(HeadingSlug(s.Heading), StringComparison.OrdinalIgnoreCase)).ToArray();
            if (anchored.Length > 0)
                sections = anchored.Select(s => s.Anchor.Length == 0 ? s with { Anchor = anchor } : s).ToArray();
            else
                anchor = "";
        }
        if (terms.Length == 0)
            return sections.OrderByDescending(s => s.Path == path + "/index").Take(8).ToArray();

        return Rank(sections, terms, anchor.Length > 0, token);
    }

    private static string HeadingSlug(string heading)
    {
        // VitePress normalizes full-width punctuation and prefixes headings starting with a number.
        var normalized = heading.Normalize(NormalizationForm.FormKD).ToLowerInvariant();
        var slug = Regex.Replace(normalized, @"[\s\p{IsBasicLatin}-[a-z0-9]]+", "-").Trim('-');
        return slug.Length > 0 && char.IsAsciiDigit(slug[0]) ? "_" + slug : slug;
    }

    private static Section[] Rank(Section[] sections, string[] terms, bool anchored, CancellationToken token)
    {
        var scores = new double[sections.Length];
        var matches = new int[sections.Length];
        var weights = new int[sections.Length];
        foreach (var term in terms)
        {
            token.ThrowIfCancellationRequested();
            var count = 0;
            for (var i = 0; i < sections.Length; i++)
            {
                var s = sections[i];
                weights[i] = (s.Heading.Contains(term, StringComparison.OrdinalIgnoreCase) ? 4 : 0)
                    + (s.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                    + (s.Text.Contains(term, StringComparison.OrdinalIgnoreCase) ? 2 : 0);
                if (weights[i] > 0)
                {
                    count++;
                    matches[i]++;
                }
            }
            // Rare words and exact phrases carry more information than common pairs of characters.
            var weight = Math.Log(1 + (double)sections.Length / (1 + count)) * (term.Length > 2 ? 2 : 1);
            for (var i = 0; i < sections.Length; i++) scores[i] += weights[i] * weight;
        }

        // Avoid answering a long question on the basis of one coincidental two-character match.
        var minimum = terms.Length >= 5 ? 2 : 1;
        var best = scores.DefaultIfEmpty().Max();
        return Enumerable.Range(0, sections.Length)
            .Where(i => anchored || matches[i] >= minimum && scores[i] >= best * 0.3)
            .OrderByDescending(i => scores[i])
            .Select(i => sections[i]).Take(8).ToArray();
    }

    private static string[] Terms(string question)
    {
        var text = Regex.Replace(question, @"wiki|文明模拟百科|请问|帮我|查一下|搜索|查询|怎么|如何|为什么|什么|多少|哪些|可以|需要|介绍|总结|这个|页面|内容|一下|这篇|讲解|链接|这段|解释", " ", RegexOptions.IgnoreCase);
        var terms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in Regex.Matches(text, @"[a-zA-Z0-9_][a-zA-Z0-9_.:-]*|[\u3400-\u9fff]+"))
        {
            var word = match.Value.Trim('的', '了', '是', '有', '吗', '呢', '要', '在', '和');
            if (word.Length == 0 || word.Length == 1 && text.Trim(' ', '?', '？', '。') != word) continue;
            terms.Add(word);
            if (!char.IsAscii(word[0]))
                for (var i = 0; i + 1 < word.Length; i++) terms.Add(word.Substring(i, 2));
        }
        return terms.Take(40).ToArray();
    }

    private async Task<Section[]> LoadAsync(CancellationToken token)
    {
        await _gate.WaitAsync(token);
        try
        {
            if (DateTimeOffset.UtcNow < _expires) return _sections;
            using var request = new HttpRequestMessage(HttpMethod.Get, Archive);
            request.Headers.UserAgent.ParseAdd("LauncherGo-QQBot/3.0");
            using var response = await client.SendAsync(request, token);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            var result = new List<Section>();
            long remaining = 32 * 1024 * 1024;
            foreach (var entry in archive.Entries)
            {
                token.ThrowIfCancellationRequested();
                if (!entry.FullName.StartsWith(Docs, StringComparison.Ordinal)) continue;
                var file = entry.FullName[Docs.Length..];
                if (!Regex.IsMatch(file, @"^[\w/-]+\.mdx?$")) continue;
                remaining -= entry.Length;
                if (remaining < 0 || entry.Length > 4 * 1024 * 1024)
                    throw new InvalidDataException("Wiki documents exceed the size limit.");
                using var input = entry.Open();
                var bytes = new byte[entry.Length];
                input.ReadExactly(bytes);
                result.AddRange(Split(file[..file.LastIndexOf('.')], Encoding.UTF8.GetString(bytes)));
            }
            if (result.Count == 0) throw new InvalidDataException("No Wiki documents found.");
            _sections = result.ToArray();
            _expires = DateTimeOffset.UtcNow.AddMinutes(30);
            return _sections;
        }
        finally { _gate.Release(); }
    }

    private static IEnumerable<Section> Split(string path, string markdown)
    {
        var title = "";
        var heading = "";
        var anchor = "";
        var body = new StringBuilder();
        var tableHeader = "";
        // The Wiki publishes large duplicate JSON recipe definitions below its readable tables.
        markdown = Regex.Replace(markdown, @"(?ms)^```json[^\n]*\n.*?^```", "");
        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.StartsWith("<!--", StringComparison.Ordinal) || line.StartsWith("<PortalCards ", StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(line)) continue;
            var header = Regex.Match(line, @"^(#{1,6})\s+(.+?)(?:\s+\{#([^}]+)\})?$");
            if (!line.StartsWith('|')) tableHeader = "";
            if (body.Length > 0 && (header.Success || body.Length + line.Length > 1600))
            {
                yield return new Section(path, title, heading, anchor, body.ToString());
                body.Clear();
                if (tableHeader.Length > 0) body.AppendLine(tableHeader);
            }
            if (header.Success)
            {
                heading = header.Groups[2].Value;
                if (header.Groups[1].Length == 1) title = heading;
                anchor = header.Groups[3].Value;
            }
            else
            {
                if (line.StartsWith('|') && tableHeader.Length == 0 && line.Length < 300) tableHeader = line;
                body.AppendLine(line[..Math.Min(1600, line.Length)]);
            }
        }
        if (body.Length > 0) yield return new Section(path, title, heading, anchor, body.ToString());
    }
}
