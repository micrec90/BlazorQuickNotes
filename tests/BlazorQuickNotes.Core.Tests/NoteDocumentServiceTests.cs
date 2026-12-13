using BlazorQuickNotes.Core.Models;
using BlazorQuickNotes.Core.Services;

namespace BlazorQuickNotes.Core.Tests
{
    public sealed class NoteDocumentServiceTests
    {
        private readonly NoteDocumentService _sut = new();

        [Fact]
        public void ToggleCheckbox_FlipsCheckedState_AndUpdatesTimestamp()
        {
            var checkId = Guid.NewGuid();
            var bulletId = Guid.NewGuid();
            var initialTime = new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
            var nextTime = new DateTimeOffset(2026, 12, 13, 11, 30, 0, TimeSpan.Zero);

            var note = new NoteDocument(
                Id: Guid.NewGuid(),
                Title: "Sprint Checklist",
                UpdatedAtUtc: initialTime,
                Items:
                [
                    new NoteItem(checkId, NoteItemKind.Checkbox, "Ship the feature", IsChecked: false),
                    new NoteItem(bulletId, NoteItemKind.Bullet, "Still just a bullet", IsChecked: false)
                ]);

            var toggled = _sut.ToggleCheckbox(note, checkId, nextTime);

            Assert.Equal(nextTime, toggled.UpdatedAtUtc);
            Assert.True(toggled.Items[0].IsChecked);
            Assert.False(toggled.Items[1].IsChecked);
        }

        [Fact]
        public void Export_Markdown_FormatsCheckboxesBulletsAndArrows()
        {
            var now = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
            var note = new NoteDocument(
                Id: Guid.NewGuid(),
                Title: "Release Notes",
                UpdatedAtUtc: now,
                Items:
                [
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Checkbox, "Done item", IsChecked: true),
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Checkbox, "Pending item", IsChecked: false),
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Bullet, "Bullet point"),
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Arrow, "Next step"),
                    new NoteItem(Guid.NewGuid(), NoteItemKind.PlainText, "Plain line")
                ]);

            var export = _sut.Export(note, ExportFormat.Markdown);

            Assert.Equal("release-notes.md", export.FileName);
            Assert.Contains("- [x] Done item", export.Content);
            Assert.Contains("- [ ] Pending item", export.Content);
            Assert.Contains("- Bullet point", export.Content);
            Assert.Contains("-> Next step", export.Content);
            Assert.Contains("Plain line", export.Content);
        }

        [Fact]
        public void Export_HtmlDocument_EncodesSpecialCharacters()
        {
            var now = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
            var note = new NoteDocument(
                Id: Guid.NewGuid(),
                Title: "XSS & <Script> Check",
                UpdatedAtUtc: now,
                Items:
                [
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Bullet, "1 < 2 & 3 > 0")
                ]);

            var export = _sut.Export(note, ExportFormat.HtmlDocument);

            Assert.Equal("xss-script-check.html", export.FileName);
            Assert.Contains("XSS &amp; &lt;Script&gt; Check", export.Content);
            Assert.Contains("1 &lt; 2 &amp; 3 &gt; 0", export.Content);
        }
    }
}
