using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Services;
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
    public async Task Update_FailingFamilyDocument_IsNotLoadedIntoProject()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);
        group.TranslationEntities.Add(CreateEntityOutsideFamilyDocument());
        var projectChanges = new ProjectChangeCounter(Document);

        var monitor = UpdateModel(group);

        projectChanges.Dispose();
        using (Assert.Multiple())
        {
            // The project stays untouched. Revit treats loading an unchanged family as a no-op,
            // so this guards the outcome rather than proving the load was skipped.
            await Assert.That(projectChanges.Count).IsEqualTo(0);
            await Assert.That(group.TranslationEntities.Any(entity => entity.UpdatedInModel)).IsFalse();
            await Assert.That(group.TranslationEntities.All(entity => entity.RollbackReason is not null)).IsTrue();
            await Assert.That(monitor.ModelUpdatedReport).IsEqualTo((0, 0, 0));
            await Assert.That(monitor.RolledBackEntitiesCount).IsEqualTo(group.TranslationEntities.Count);
        }
    }

    [Test]
    public async Task Update_FamilyText_FamilyDocumentIsClosed()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(group.Document.IsValidObject).IsFalse();
    }

    [Test]
    public async Task Retrieve_FamilyWithoutText_ClosesFamilyDocument()
    {
        var family = (Family)Document.GetElement(SampleElements.FamilyWithoutText);
        var openDocumentCount = Application.Documents.Size;

        _ = new FamilyTextRetriever(family);

        await Assert.That(Application.Documents.Size).IsEqualTo(openDocumentCount);
    }

    [Test]
    public async Task Update_FailingFamilyDocument_IsClosed()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);
        group.TranslationEntities.Add(CreateEntityOutsideFamilyDocument());

        UpdateModel(group);

        await Assert.That(group.TranslationEntities.Any(entity => entity.RollbackReason is not null)).IsTrue();
        await Assert.That(group.Document.IsValidObject).IsFalse();
    }

    [Test]
    public async Task Update_FamilyDocumentOpenBeforeRetrieval_IsNotClosed()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var openFamilyDocument = Document.EditFamily(family);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(group.Document.Equals(openFamilyDocument)).IsTrue();
        await Assert.That(openFamilyDocument.IsValidObject).IsTrue();
    }

    [Test]
    public async Task CloseOpenedDocuments_WithoutUpdate_ClosesFamilyDocument()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        var updater = new ModelUpdaterService(new FakeTranslationProgressMonitor(), new FakeRevitContextProvider(Document));

        updater.CloseOpenedDocuments([group]);

        await Assert.That(group.Document.IsValidObject).IsFalse();
    }

    [Test]
    public async Task Update_FamilyRetrievedThroughSeveralInstances_AllFamilyDocumentsAreClosed()
    {
        // Instances of one type reach the same family more than once (#74): its document must still be closed once.
        var instanceA = Document.GetElement(SampleElements.SameTypeInstanceA);
        var instanceB = Document.GetElement(SampleElements.SameTypeInstanceB);
        var openDocumentCount = Application.Documents.Size;
        var groups = RetrieveAll(instanceA, instanceB);
        FakeTranslation.TranslateAll(groups);

        UpdateModel(groups.ToArray());

        await Assert.That(groups.Any(group => group.IsFamilyDocument)).IsTrue();
        await Assert.That(Application.Documents.Size).IsEqualTo(openDocumentCount);
    }

    /// <summary>
    /// An entity of the project's text note: writing it while only the family document has an open
    /// transaction throws, which makes the family document update fail.
    /// </summary>
    private TranslationEntity CreateEntityOutsideFamilyDocument()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        var entity = new TextElementTextRetriever(note).ElementTranslationUnits[0];
        entity.TranslatedText = FakeTranslation.Translate(entity.OriginalText);
        return entity;
    }
}
