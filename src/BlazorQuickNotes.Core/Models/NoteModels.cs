namespace BlazorQuickNotes.Core.Models
{
    public enum NoteItemKind
    {
        Checkbox = 0,
        Bullet = 1,
        Arrow = 2,
        PlainText = 3
    }

    public sealed record NoteItem(Guid Id, NoteItemKind Kind, string Text, bool IsChecked = false);

    public sealed record NoteDocument(Guid Id, string Title, DateTimeOffset UpdatedAtUtc, IReadOnlyList<NoteItem> Items);
}
