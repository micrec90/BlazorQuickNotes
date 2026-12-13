using BlazorQuickNotes.Core.Models;
using System.Net;
using System.Text;

namespace BlazorQuickNotes.Core.Services
{
    public enum ExportFormat
    {
        Markdown = 0,
        PlainText = 1,
        HtmlDocument = 2
    }
    public sealed record ExportPayload(string FileName, string MimeType, string Content);
    public sealed class NoteDocumentService
    {
        public static string GetSymbol(NoteItem item) => item.Kind switch
        {
            NoteItemKind.Checkbox => item.IsChecked ? "☑" : "☐",
            NoteItemKind.Bullet => "•",
            NoteItemKind.Arrow => "→",
            _ => string.Empty
        };

        public NoteDocument ToggleCheckbox(NoteDocument note, Guid itemId, DateTimeOffset updatedAtUtc)
        {
            ArgumentNullException.ThrowIfNull(note);

            var updatedItems = note.Items.Select(item =>
                item.Id == itemId && item.Kind == NoteItemKind.Checkbox
                    ? item with { IsChecked = !item.IsChecked }
                    : item
            ).ToList();

            return note with
            {
                Items = updatedItems,
                UpdatedAtUtc = updatedAtUtc
            };
        }

        public NoteDocument AddItem(NoteDocument note, NoteItemKind kind, string text, DateTimeOffset updatedAtUtc)
        {
            ArgumentNullException.ThrowIfNull(note);

            var newItem = new NoteItem(
                Id: Guid.NewGuid(),
                Kind: kind,
                Text: text.Trim(),
                IsChecked: false
            );

            return note with
            {
                Items = [.. note.Items, newItem],
                UpdatedAtUtc = updatedAtUtc
            };
        }

        public NoteDocument UpdateItemText(NoteDocument note, Guid itemId, string text, DateTimeOffset updatedAtUtc)
        {
            ArgumentNullException.ThrowIfNull(note);

            var updatedItems = note.Items.Select(item =>
                item.Id == itemId
                    ? item with { Text = text }
                    : item
            ).ToList();

            return note with
            {
                Items = updatedItems,
                UpdatedAtUtc = updatedAtUtc
            };
        }

        public NoteDocument ChangeItemKind(NoteDocument note, Guid itemId, NoteItemKind newKind, DateTimeOffset updatedAtUtc)
        {
            ArgumentNullException.ThrowIfNull(note);

            var updatedItems = note.Items.Select(item =>
                item.Id == itemId
                    ? item with
                    {
                        Kind = newKind,
                        IsChecked = newKind == NoteItemKind.Checkbox && item.IsChecked
                    }
                    : item
            ).ToList();

            return note with
            {
                Items = updatedItems,
                UpdatedAtUtc = updatedAtUtc
            };
        }

        public NoteDocument RemoveItem(NoteDocument note, Guid itemId, DateTimeOffset updatedAtUtc)
        {
            ArgumentNullException.ThrowIfNull(note);

            var remaining = note.Items.Where(item => item.Id != itemId).ToList();

            return note with
            {
                Items = remaining,
                UpdatedAtUtc = updatedAtUtc
            };
        }

        public ExportPayload Export(NoteDocument note, ExportFormat format)
        {
            ArgumentNullException.ThrowIfNull(note);

            var safeTitle = string.IsNullOrWhiteSpace(note.Title) ? "Untitled Note" : note.Title.Trim();
            var slug = ToFileSlug(safeTitle);

            return format switch
            {
                ExportFormat.Markdown => new ExportPayload(
                    FileName: $"{slug}.md",
                    MimeType: "text/markdown;charset=utf-8",
                    Content: ToMarkdown(safeTitle, note.Items)),

                ExportFormat.HtmlDocument => new ExportPayload(
                    FileName: $"{slug}.html",
                    MimeType: "text/html;charset=utf-8",
                    Content: ToHtmlDocument(safeTitle, note.Items, note.UpdatedAtUtc)),

                _ => new ExportPayload(
                    FileName: $"{slug}.txt",
                    MimeType: "text/plain;charset=utf-8",
                    Content: ToPlainText(safeTitle, note.Items))
            };
        }

        private static string ToMarkdown(string title, IReadOnlyList<NoteItem> items)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# {title}");
            sb.AppendLine();

            foreach (var item in items)
            {
                var line = item.Kind switch
                {
                    NoteItemKind.Checkbox => $"- [{(item.IsChecked ? "x" : " ")}] {item.Text}",
                    NoteItemKind.Bullet => $"- {item.Text}",
                    NoteItemKind.Arrow => $"-> {item.Text}",
                    _ => item.Text
                };
                sb.AppendLine(line);
            }

            return sb.ToString().TrimEnd();
        }

        private static string ToPlainText(string title, IReadOnlyList<NoteItem> items)
        {
            var sb = new StringBuilder();
            sb.AppendLine(title);
            sb.AppendLine(new string('=', title.Length));
            sb.AppendLine();

            foreach (var item in items)
            {
                var symbol = GetSymbol(item);
                sb.AppendLine(string.IsNullOrEmpty(symbol) ? item.Text : $"{symbol} {item.Text}");
            }

            return sb.ToString().TrimEnd();
        }

        private static string ToHtmlDocument(string title, IReadOnlyList<NoteItem> items, DateTimeOffset updatedAtUtc)
        {
            var encodedTitle = WebUtility.HtmlEncode(title);
            var sb = new StringBuilder();

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"en\">");
            sb.AppendLine("<head>");
            sb.AppendLine("  <meta charset=\"utf-8\" />");
            sb.AppendLine($"  <title>{encodedTitle}</title>");
            sb.AppendLine("  <style>body{font-family:system-ui,-apple-system,sans-serif;max-width:720px;margin:2rem auto;padding:0 1rem;line-height:1.5}.meta{color:#666;font-size:.875rem;margin-bottom:1.5rem}ul{list-style:none;padding-left:0}li{margin:.4rem 0}.done{text-decoration:line-through;color:#666}</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine($"  <h1>{encodedTitle}</h1>");
            sb.AppendLine($"  <p class=\"meta\">Updated (UTC): {updatedAtUtc:yyyy-MM-dd HH:mm}</p>");
            sb.AppendLine("  <ul>");

            foreach (var item in items)
            {
                var encodedText = WebUtility.HtmlEncode(item.Text);
                var cssClass = item.Kind == NoteItemKind.Checkbox && item.IsChecked ? " class=\"done\"" : string.Empty;
                var prefix = item.Kind switch
                {
                    NoteItemKind.Checkbox => item.IsChecked ? "☑ " : "☐ ",
                    NoteItemKind.Bullet => "• ",
                    NoteItemKind.Arrow => "→ ",
                    _ => string.Empty
                };

                sb.AppendLine($"    <li{cssClass}>{WebUtility.HtmlEncode(prefix)}{encodedText}</li>");
            }

            sb.AppendLine("  </ul>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        private static string ToFileSlug(string input)
        {
            var chars = input
                .ToLowerInvariant()
                .Select(c => char.IsLetterOrDigit(c) ? c : '-')
                .ToArray();

            var collapsed = string.Join("-", new string(chars)
                .Split('-', StringSplitOptions.RemoveEmptyEntries));

            return string.IsNullOrWhiteSpace(collapsed) ? "note-export" : collapsed;
        }
    }
}