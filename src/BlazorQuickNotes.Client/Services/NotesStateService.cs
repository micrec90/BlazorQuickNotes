using BlazorQuickNotes.Core.Models;
using BlazorQuickNotes.Core.Services;
using Microsoft.JSInterop;
using System.Text.Json;

namespace BlazorQuickNotes.Client.Services
{
    public class NotesStateService(NoteDocumentService noteService, IJSRuntime jsRuntime)
    {
        private const string StorageKey = "BlazorQuickNotes.Documents.v1";

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        private readonly List<NoteDocument> _notes = [];
        public event Action? OnChange;

        public bool IsInitialized { get; private set; }
        public IReadOnlyList<NoteDocument> Notes => _notes;
        public Guid? ActiveNoteId { get; private set; }

        public NoteDocument? ActiveNote => _notes.FirstOrDefault(n => n.Id == ActiveNoteId) ?? _notes.FirstOrDefault();

        public async Task InitializeAsync()
        {
            if (IsInitialized)
                return;

            var loaded = await LoadFromStorageAsync();
            if (loaded is { Count: > 0 })
            {
                _notes.Clear();
                _notes.AddRange(loaded);
                ActiveNoteId = _notes[0].Id;
            }
            else
            {
                SeedDefaultNotes();
                await SaveToStorageAsync();
            }

            IsInitialized = true;
            NotifyChanged();
        }

        public void SelectNote(Guid noteId)
        {
            if (_notes.Any(n => n.Id == noteId))
            {
                ActiveNoteId = noteId;
                NotifyChanged();
            }
        }

        public async Task CreateNoteAsync(string title = "New Note")
        {
            var now = DateTimeOffset.UtcNow;
            var note = new NoteDocument(
                Id: Guid.NewGuid(),
                Title: string.IsNullOrWhiteSpace(title) ? "Untitled Note" : title.Trim(),
                UpdatedAtUtc: now,
                Items:
                [
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Checkbox, "Do the thing I said I'd do", false)
                ]
            );

            _notes.Insert(0, note);
            ActiveNoteId = note.Id;
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task DeleteNoteAsync(Guid noteId)
        {
            var removed = _notes.RemoveAll(n => n.Id == noteId);
            if (removed == 0)
                return;

            if (_notes.Count == 0)
                SeedDefaultNotes();
            else if (ActiveNoteId == noteId)
                ActiveNoteId = _notes[0].Id;

            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task UpdateTitleAsync(Guid noteId, string newTitle)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0)
            {
                return;
            }

            _notes[idx] = _notes[idx] with
            {
                Title = newTitle,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };

            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task AddItemAsync(Guid noteId, NoteItemKind kind, string text)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0 || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _notes[idx] = noteService.AddItem(_notes[idx], kind, text, DateTimeOffset.UtcNow);
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task ToggleCheckboxAsync(Guid noteId, Guid itemId)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0)
                return;

            _notes[idx] = noteService.ToggleCheckbox(_notes[idx], itemId, DateTimeOffset.UtcNow);
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task UpdateItemTextAsync(Guid noteId, Guid itemId, string text)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0)
                return;

            _notes[idx] = noteService.UpdateItemText(_notes[idx], itemId, text, DateTimeOffset.UtcNow);
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task ChangeItemKindAsync(Guid noteId, Guid itemId, NoteItemKind kind)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0)
                return;

            _notes[idx] = noteService.ChangeItemKind(_notes[idx], itemId, kind, DateTimeOffset.UtcNow);
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public async Task RemoveItemAsync(Guid noteId, Guid itemId)
        {
            var idx = _notes.FindIndex(n => n.Id == noteId);
            if (idx < 0)
                return;

            _notes[idx] = noteService.RemoveItem(_notes[idx], itemId, DateTimeOffset.UtcNow);
            await SaveToStorageAsync();
            NotifyChanged();
        }

        public ExportPayload BuildExport(NoteDocument note, ExportFormat format) => noteService.Export(note, format);

        public async Task<bool> DownloadExportAsync(NoteDocument note, ExportFormat format)
        {
            var payload = noteService.Export(note, format);
            try
            {
                return await jsRuntime.InvokeAsync<bool>(
                    "quickNotesInterop.downloadFile",
                    payload.FileName,
                    payload.MimeType,
                    payload.Content);
            }
            catch (JSException)
            {
                return false;
            }
        }

        private async Task<List<NoteDocument>?> LoadFromStorageAsync()
        {
            try
            {
                var json = await jsRuntime.InvokeAsync<string?>("quickNotesInterop.getItem", StorageKey);
                if (string.IsNullOrWhiteSpace(json))
                    return null;

                return JsonSerializer.Deserialize<List<NoteDocument>>(json, SerializerOptions);
            }
            catch (Exception ex) when (ex is JSException or JsonException)
            {
                return null;
            }
        }

        private async Task SaveToStorageAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(_notes, SerializerOptions);
                await jsRuntime.InvokeAsync<bool>("quickNotesInterop.setItem", StorageKey, json);
            }
            catch (JSException)
            {
                // Ignore storage errors in restricted environments
            }
        }

        private void SeedDefaultNotes()
        {
            var now = DateTimeOffset.UtcNow;
            var note = new NoteDocument(
                Id: Guid.NewGuid(),
                Title: "Meeting Notes (That Could Have Been an Email)",
                UpdatedAtUtc: now,
                Items:
                [
                    new NoteItem(Guid.NewGuid(), NoteItemKind.Checkbox, "Clarify 'synergy' before the demo", true),
                new NoteItem(Guid.NewGuid(), NoteItemKind.Checkbox, "Export checklist to Markdown so it looks official", false),
                new NoteItem(Guid.NewGuid(), NoteItemKind.Bullet, "Scope stayed small until someone asked for 'just one small tweak'", false),
                new NoteItem(Guid.NewGuid(), NoteItemKind.Arrow, "Follow up once someone actually reads the doc", false),
                new NoteItem(Guid.NewGuid(), NoteItemKind.PlainText, "Reminder: saving locally beats losing everything to an expired session.", false)
                ]
            );

            _notes.Clear();
            _notes.Add(note);
            ActiveNoteId = note.Id;
        }

        private void NotifyChanged() => OnChange?.Invoke();

        public sealed record NotesImportResult(bool Success, string Message);

        public string ExportAllNotesJson()
        {
            return JsonSerializer.Serialize(_notes, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }

        public async Task<NotesImportResult> ImportNotesJsonAsync(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new NotesImportResult(false, "The selected JSON file is empty.");

            List<NoteDocument>? imported;
            try
            {
                imported = JsonSerializer.Deserialize<List<NoteDocument>>(json, SerializerOptions);
            }
            catch (JsonException)
            {
                return new NotesImportResult(false, "Invalid JSON format. Existing notes were kept.");
            }

            if (imported is null || imported.Count == 0)
                return new NotesImportResult(false, "JSON does not contain any valid notes. Existing notes were kept.");

            _notes.Clear();
            _notes.AddRange(imported);
            ActiveNoteId = _notes[0].Id;

            await SaveToStorageAsync();
            NotifyChanged();

            return new NotesImportResult(true, $"Restored {_notes.Count} note(s) from backup.");
        }

        public async Task<bool> DownloadBackupJsonAsync()
        {
            var json = ExportAllNotesJson();
            var fileName = $"quick-notes-backup-{DateTime.Today:yyyy-MM-dd}.json";
            try
            {
                return await jsRuntime.InvokeAsync<bool>(
                    "quickNotesInterop.downloadFile",
                    fileName,
                    "application/json;charset=utf-8",
                    json);
            }
            catch (JSException)
            {
                return false;
            }
        }

    }
}
