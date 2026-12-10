using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class TextElementTests : SampleModelTest
{
    private const string SeededText = "Seeded note text";

    [Test]
    public async Task Retrieve_TextNote_ReturnsItsText()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        Modify(() => note.Text = SeededText);

        var entities = new TextElementTextRetriever(note).ElementTranslationUnits;

        await Assert.That(entities.Count).IsEqualTo(1);
        using (Assert.Multiple())
        {
            await Assert.That(Normalize(entities[0].OriginalText)).IsEqualTo(SeededText);
            await Assert.That(entities[0].Element).IsSameReferenceAs(note);
            await Assert.That(entities[0].ElementId).IsEqualTo(note.Id);
            await Assert.That(entities[0].Document.Equals(Document)).IsTrue();
        }
    }

    [Test]
    public async Task Retrieve_WhitespaceTextNote_ReturnsNothing()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        Modify(() => note.Text = " ");

        var entities = new TextElementTextRetriever(note).ElementTranslationUnits;

        await Assert.That(entities.Count).IsEqualTo(0);
    }

    [Test]
    [Skip("TODO: known bug, #75 - Revit appends '\\r' to TextNote.Text, so ValidationUtils.HasText does not reject digit-only notes")]
    public async Task Retrieve_DigitOnlyTextNote_ReturnsNothing()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        Modify(() => note.Text = "12345");

        var entities = new TextElementTextRetriever(note).ElementTranslationUnits;

        await Assert.That(entities.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Update_TextNote_TextIsTranslated()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        Modify(() => note.Text = SeededText);
        var group = ProjectGroup(new TextElementTextRetriever(note).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(Normalize(note.Text)).IsEqualTo(FakeTranslation.Translate(SeededText));
        await Assert.That(group.TranslationEntities[0].UpdatedInModel).IsTrue();
    }
}
