using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class FamilyTests : SampleModelTest
{
    [Test]
    public async Task Retrieve_FamilyWithText_ReturnsTextOfFamilyDocument()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);

        var retriever = new FamilyTextRetriever(family);

        var group = retriever.EntityGroup;
        await Assert.That(group).IsNotNull();
        await Assert.That(group!.Document.IsFamilyDocument).IsTrue();
        await Assert.That(group.TranslationEntities.Count).IsEqualTo(SampleElements.TaggedFamilyTextCount);
        using (Assert.Multiple())
        {
            await Assert.That(group.TranslationEntities.All(entity => entity.Element is TextElement)).IsTrue();
            await Assert.That(group.TranslationEntities.All(entity => entity.Document.Equals(group.Document))).IsTrue();
            await Assert.That(group.TranslationEntities.Select(entity => Normalize(entity.OriginalText)))
                .IsEquivalentTo(ReadFamilyTexts(family));
        }
    }

    [Test]
    public async Task Retrieve_FamilyWithoutText_ReturnsNoGroup()
    {
        var family = (Family)Document.GetElement(SampleElements.FamilyWithoutText);

        var retriever = new FamilyTextRetriever(family);

        await Assert.That(retriever.EntityGroup).IsNull();
        await Assert.That(retriever.ElementTranslationUnits.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Retrieve_NonEditableFamily_ReturnsNoGroup()
    {
        var family = (Family)Document.GetElement(SampleElements.NonEditableFamily);

        var retriever = new FamilyTextRetriever(family);

        await Assert.That(retriever.EntityGroup).IsNull();
        await Assert.That(retriever.ElementTranslationUnits.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Update_FamilyText_IsTranslatedAfterReloadIntoProject()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);
        var expectedTexts = group.TranslationEntities.Select(entity => entity.TranslatedText).ToList();

        UpdateModel(group);

        // Reloading replaces the family element, so reach it again through its placed instance.
        var reloadedFamily = ((FamilyInstance)Document.GetElement(SampleElements.TaggedInstance)).Symbol.Family;
        await Assert.That(ReadFamilyTexts(reloadedFamily)).IsEquivalentTo(expectedTexts);
        await Assert.That(group.TranslationEntities.All(entity => entity.UpdatedInModel)).IsTrue();
    }

    [Test]
    [Skip("TODO: known bug, #71 - ModelUpdaterService never closes family documents opened by FamilyTextRetriever")]
    public async Task Update_FamilyText_FamilyDocumentIsClosed()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(group.Document.IsValidObject).IsFalse();
    }
}
