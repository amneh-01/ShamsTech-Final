using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShamsTech.Services;
using System.Security.Claims;

namespace ShamsTech.Controllers;

public class SiteAssistantController : Controller
{
    private readonly OllamaService _ai;
    private readonly IWebHostEnvironment _env;
    private readonly INotificationService _notifications;
    private static readonly object Gate = new();
    private static string? _version;
    private static Qa[] _qa = Array.Empty<Qa>();
    private static VectorDoc[] _vectors = Array.Empty<VectorDoc>();

    private record Qa(int Topic, string Audience, string Language, string Question,
        string Answer, string Controller, string Action, string Keywords);
    private record VectorDoc(int Topic, string Language, float[] Vector);
    private record IndexFile(string Model, string SourceHash, VectorDoc[] Documents);

    public SiteAssistantController(OllamaService ai, IWebHostEnvironment env, INotificationService notifications)
    {
        _ai = ai;
        _env = env;
        _notifications = notifications;
    }

    private (Qa[], VectorDoc[]) Load()
    {
        var source = Path.Combine(_env.ContentRootPath, "App_Data", "site-assistant-qa.json");
        var index = Path.Combine(_env.ContentRootPath, "App_Data", "site-assistant-vectors.json");
        lock (Gate)
        {
            var version = source + System.IO.File.GetLastWriteTimeUtc(source).Ticks + System.IO.File.GetLastWriteTimeUtc(index).Ticks;
            if (_version != version)
            {
                var bytes = System.IO.File.ReadAllBytes(source);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var qa = JsonSerializer.Deserialize<Qa[]>(bytes, options) ?? Array.Empty<Qa>();
                var vectors = Array.Empty<VectorDoc>();
                if (System.IO.File.Exists(index))
                {
                    var data = JsonSerializer.Deserialize<IndexFile>(System.IO.File.ReadAllBytes(index), options);
                    var hash = Convert.ToHexString(SHA256.HashData(bytes));
                    if (data?.Model == "bge-m3" && data.SourceHash == hash) vectors = data.Documents;
                }
                _qa = qa;
                _vectors = vectors;
                _version = version;
            }
            return (_qa, _vectors);
        }
    }

    private static readonly SemaphoreSlim IndexGate = new(1, 1);
    private static Qa[]? _indexedSource;

    private async Task<VectorDoc[]> EnsureVectorsAsync(Qa[] entries, VectorDoc[] existing)
    {
        if (existing.Length > 0) return existing;
        await IndexGate.WaitAsync();
        try
        {
            if (ReferenceEquals(_indexedSource, entries) && _vectors.Length > 0) return _vectors;
            var docs = entries.GroupBy(e => new { e.Topic, e.Language })
                .Select(g => g.First()).ToArray();
            var result = new List<VectorDoc>();
            foreach (var batch in docs.Chunk(8))
            {
                var vectors = await _ai.EmbedBatchAsync(batch.Select(e => e.Question + " " + e.Answer).ToArray(),
                    CancellationToken.None);
                if (vectors.Length != batch.Length) throw new InvalidOperationException("Invalid embedding count.");
                for (int i = 0; i < batch.Length; i++)
                    result.Add(new VectorDoc(batch[i].Topic, batch[i].Language, vectors[i]));
            }
            lock (Gate) { _vectors = result.ToArray(); _indexedSource = entries; }
            return result.ToArray();
        }
        finally { IndexGate.Release(); }
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(string? message, string? previousQuestion)
    {
        message = message?.Trim();
        if (string.IsNullOrEmpty(message) || message.Length > 1000)
            return BadRequest(new { answer = "Please enter a short question." });

        var normalizedMessage = message.ToLowerInvariant();
        var asksAboutNotifications = new[]
        {
            "notification", "notifications", "alert", "alerts", "اشعار", "اشعارات", "إشعار", "إشعارات", "تنبيه", "تنبيهات"
        }.Any(term => normalizedMessage.Contains(term, StringComparison.OrdinalIgnoreCase));
        if (asksAboutNotifications)
        {
            if (!User.Identity?.IsAuthenticated ?? true)
                return Json(new { answer = "Please sign in to see your notifications." });
            if (User.IsInRole("Supplier"))
                return Json(new { answer = "Notifications are not available for this account." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Json(new { answer = "Please sign in to see your notifications." });

            var unreadOnly = new[] { "unread", "غير مقروء", "غير مقروءة", "الجديدة", "الجديد" }
                .Any(term => normalizedMessage.Contains(term, StringComparison.OrdinalIgnoreCase));
            var items = await _notifications.GetForUserAsync(userId, unreadOnly ? "unread" : "all", 0, 5);
            if (items.Count == 0)
                return Json(new { answer = arabicMessage(message)
                    ? (unreadOnly ? "ما عندك إشعارات غير مقروءة." : "ما عندك إشعارات حالياً.")
                    : (unreadOnly ? "You have no unread notifications." : "You have no notifications yet.") });

            var answer = string.Join("\n", items.Select((item, index) =>
                $"{index + 1}. {item.Title}: {item.Message}{(item.IsRead ? "" : " (Unread)")}"));
            return Json(new { answer, link = Url.Action("Index", "Notifications"), label = "Open notifications" });
        }

        static bool arabicMessage(string text) => text.Any(c => c >= '\u0600' && c <= '\u06ff');

        bool arabic = message.Any(c => c >= '\u0600' && c <= '\u06ff');
        bool correction = new[] { "خطأ", "غلط", "مش هيك", "مو هيك", "wrong", "incorrect", "not what" }
            .Any(t => message.Contains(t, StringComparison.OrdinalIgnoreCase));
        var question = correction && !string.IsNullOrWhiteSpace(previousQuestion) && previousQuestion.Length <= 1000
            ? previousQuestion : message;
        var audience = User.IsInRole("Admin") ? "Admin" :
            User.IsInRole("EnergyCompany") ? "EnergyCompany" :
            User.IsInRole("Customer") ? "Customer" : "Public";
        var (entries, vectors) = Load();
        var allowed = entries.Where(e => e.Audience == "Public" || e.Audience == audience)
            .GroupBy(e => e.Topic).ToDictionary(g => g.Key, g => g.ToArray());
        var fallback = arabic ? "ما قدرت أحدد جواب موثوق. ممكن توضح سؤالك أكثر؟"
            : "I could not find a reliable answer. Could you clarify your question?";
        var stop = new HashSet<string> { "كيف", "شو", "وين", "ليش", "بدي", "ممكن", "عندي", "على", "من", "في", "عن", "هل", "ما", "هو", "هي", "احكيلي", "انواع", "the", "how", "what", "where", "can", "do", "is", "my", "to", "a", "of", "about", "are" };
        HashSet<string> Words(string text) => System.Text.RegularExpressions.Regex
            .Matches(text.ToLowerInvariant().Replace('أ','ا').Replace('إ','ا').Replace('آ','ا').Replace('ى','ي'), @"[\p{L}\p{N}]+")
            .Select(m => m.Value.StartsWith("ال") && m.Value.Length > 4 ? m.Value[2..] : m.Value)
            .Where(w => w.Length > 1 && !stop.Contains(w)).ToHashSet();
        var qWords = Words(question);
        var docs = allowed.Select(p => new {
            Topic = p.Key,
            Entries = p.Value,
            Terms = Words(p.Value[0].Keywords + " " + string.Join(" ", p.Value.Select(e => e.Question).Distinct().Take(4)) + " " +
                string.Join(" ", p.Value.Take(1).Select(e => e.Answer)))
        }).ToArray();
        var freq = docs.SelectMany(d => d.Terms).GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        var ranked = docs.Select(d => new {
            d.Topic, d.Entries,
            Score = qWords.Where(d.Terms.Contains).Sum(w => Math.Log(1 + (docs.Length + 1.0) / (1 + freq[w])))
        }).OrderByDescending(d => d.Score).ToArray();
        if (ranked.Length == 0) return Json(new { answer = fallback });
        var first = ranked[0];
        var entry = first.Entries.First(e => e.Language == (arabic ? "ar" : "en"));
        var hints = ranked.Skip(1).Where(d => d.Score > 0).Take(3)
            .Select(d => d.Entries.First(e => e.Language == (arabic ? "ar" : "en")).Question).ToArray();
        if (first.Score >= 3 && (ranked.Length < 2 || first.Score > ranked[1].Score + 1))
        {
            var link = string.IsNullOrEmpty(entry.Controller) ? null : Url.Action(entry.Action, entry.Controller);
            return Json(new { answer = entry.Answer, link, label = link == null ? null : entry.Action, hints });
        }
        // Only embed a small shortlist for ambiguous questions.
        try
        {
            var shortlist = ranked.Take(8).ToArray();
            var texts = shortlist.Select(d => d.Entries.First(e => e.Language == (arabic ? "ar" : "en")).Question).ToArray();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var queryTask = _ai.EmbedAsync(question, timeout.Token);
            var batchTask = _ai.EmbedBatchAsync(texts, timeout.Token);
            await Task.WhenAll(queryTask, batchTask);
            var query = await queryTask;
            var batch = await batchTask;
            var best = shortlist.Select((d, i) => new { Doc = d, Score = i < batch.Length ? Cosine(query, batch[i]) : 0 })
                .OrderByDescending(d => d.Score).FirstOrDefault();
            if (best != null && best.Score >= .55)
            {
                entry = best.Doc.Entries.First(e => e.Language == (arabic ? "ar" : "en"));
                var link = string.IsNullOrEmpty(entry.Controller) ? null : Url.Action(entry.Action, entry.Controller);
                return Json(new { answer = entry.Answer, link, label = link == null ? null : entry.Action, hints });
            }
        }
        catch (Exception) { }
        return Json(new { answer = fallback, hints });
    }
    private static double Cosine(float[]? a, float[] b)
    {
        if (a == null || a.Length != b.Length || a.Length == 0) return 0;
        double dot = 0, aa = 0, bb = 0;
        for (int i = 0; i < a.Length; i++) { dot += a[i] * b[i]; aa += a[i] * a[i]; bb += b[i] * b[i]; }
        return aa == 0 || bb == 0 ? 0 : dot / Math.Sqrt(aa * bb);
    }
}





