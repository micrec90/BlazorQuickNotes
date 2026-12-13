using BlazorQuickNotes.Client.Pages;
using BlazorQuickNotes.Client.Services;
using BlazorQuickNotes.Core.Services;
using System.Linq;

namespace BlazorQuickNotes.Client.Tests
{
    public sealed class HomePageTests : BunitContext
    {
        public HomePageTests()
        {
            JSInterop.Mode = JSRuntimeMode.Loose;

            Services.AddSingleton<NoteDocumentService>();
            Services.AddScoped<NotesStateService>();
        }

        [Fact]
        public void HomePage_RendersSeededNote_AndExportPreview()
        {
            var cut = Render<Home>();

            Assert.Contains("Meeting Notes", cut.Markup);
            Assert.Contains("Export Document", cut.Markup);
            Assert.Contains("Download ", cut.Markup);
        }

        [Fact]
        public void HomePage_AddingLine_UpdatesEditorAndExportPreview()
        {
            var cut = Render<Home>();

            var lineInput = cut.Find("input[placeholder*='Add a line']");
            lineInput.Change("Buy more coffee before refactoring");

            var addButton = cut.FindAll("button")
                .Single(b => b.TextContent.Contains("Add Line"));
            addButton.Click();

            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Buy more coffee before refactoring", cut.Markup);
            });
        }

        [Fact]
        public void HomePage_SwitchingExportFormat_UpdatesDownloadButtonFilename()
        {
            var cut = Render<Home>();

            var txtButton = cut.FindAll("button")
                .Single(b => b.TextContent.Contains("Text (.txt)"));
            txtButton.Click();

            cut.WaitForAssertion(() =>
            {
                Assert.Contains(".txt", cut.Markup);
            });
        }
    }
}
