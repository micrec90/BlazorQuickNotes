# BlazorQuickNotes

> *"I'll definitely remember that action item without writing it down-said every developer ten minutes before forgetting it."*

A 100% client-side **Structured Note & Checklist Editor with Document Export** built with **Blazor WebAssembly**. Runs locally in your browser so you can jot down checklists, bullet points, and follow-up arrows, keep them in `localStorage`, and export clean documents before anyone asks for meeting minutes.

---

## What It Does

- **Structured Line Types:** Mix **Checkboxes** (`☐` / `☑`), **Bullets** (`•`), **Action Arrows** (`→`), and **Plain Text** inside the same note-and switch any line's symbol on the fly without retyping it.
- **Interactive Checklists:** Toggle tasks directly in the editor with automatic strikethrough styling and live export preview updates.
- **Multi-Format Document Export:** Preview and download any note as **Markdown (`.md`)**, **Plain Text (`.txt`)**, or a standalone, HTML-encoded **HTML Document (`.html`)**.
- **Local Persistence & JSON Backup:** Auto-saves every edit to `localStorage` and lets you export/import a full `.json` backup via `InputFile` so clearing browser data doesn't erase your brain.

---

## Why 100% Client-Side?

Because taking three bullet points of notes shouldn't require an account, an OAuth handshake, or a monthly subscription. Everything runs in WebAssembly inside your browser with zero backend servers and zero telemetry.

---

## Under the Hood

- **.NET 10 / Blazor WebAssembly Standalone** - Client-side SPA in C#
- **`BlazorQuickNotes.Core`** - Pure domain models and document serialization/export logic (`NoteDocumentService`) with HTML encoding and slug generation kept separate from UI markup
- **`BlazorQuickNotes.Client`** - Reactive note state container (`NotesStateService`), multi-note switcher, and Bootstrap UI
- **JS Interop (`IJSRuntime`)** - Lightweight `notesInterop.js` bridge strictly for `localStorage` persistence and client-side `Blob` file downloads
- **xUnit & bUnit** - Unit tests for checkbox toggling and Markdown/HTML export formatting, plus bUnit component tests for live editing and format switching
- **GitHub Actions CI** - Restores, builds, and runs all tests on every push and pull request

---

## Running Locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/micrec90/BlazorQuickNotes.git
cd BlazorQuickNotes
dotnet run --project src/BlazorQuickNotes.Client
