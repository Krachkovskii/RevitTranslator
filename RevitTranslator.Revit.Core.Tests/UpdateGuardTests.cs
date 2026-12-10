using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class UpdateGuardTests : SampleModelTest
{
    private const string SeededNoteText = "Guarded note text";
    private const string SeededComment = "Guarded comment";

    [Test]
    public async Task Update_UntranslatedEntities_AreNotWritten()
    {
        var (note, instance) = SeedNoteAndComment();
        var noteEntity = new TextElementTextRetriever(note).ElementTranslationUnits[0];
        var commentEntity = CommentEntity(instance);
        noteEntity.TranslatedText = string.Empty;
        commentEntity.TranslatedText = commentEntity.OriginalText;

        UpdateModel(ProjectGroup([noteEntity, commentEntity]));

        using (Assert.Multiple())
        {
            await Assert.That(noteEntity.UpdatedInModel).IsFalse();
            await Assert.That(commentEntity.UpdatedInModel).IsFalse();
            await Assert.That(Normalize(note.Text)).IsEqualTo(SeededNoteText);
            await Assert.That(Comment(instance)).IsEqualTo(SeededComment);
        }
    }

    [Test]
    public async Task Update_ForbiddenCharacter_BlocksParameterButNotTextNote()
    {
        var (note, instance) = SeedNoteAndComment();
        var noteEntity = new TextElementTextRetriever(note).ElementTranslationUnits[0];
        var commentEntity = CommentEntity(instance);
        noteEntity.TranslatedText = "Note: allowed";
        commentEntity.TranslatedText = "Comment: blocked";

        var monitor = UpdateModel(ProjectGroup([noteEntity, commentEntity]));

        using (Assert.Multiple())
        {
            await Assert.That(commentEntity.IllegalCharacter).IsEqualTo(':');
            await Assert.That(commentEntity.UpdatedInModel).IsFalse();
            await Assert.That(Comment(instance)).IsEqualTo(SeededComment);
            await Assert.That(noteEntity.UpdatedInModel).IsTrue();
            await Assert.That(Normalize(note.Text)).IsEqualTo("Note: allowed");
            await Assert.That(monitor.ModelUpdatedReport).IsEqualTo((1, 1, 0));
        }
    }

    [Test]
    public async Task Update_FailingEntity_RollsBackWholeDocument()
    {
        var (note, failingNameEntity) = PrepareFailingUpdate();

        UpdateModel(ProjectGroup([note.Entity, failingNameEntity]));

        await Assert.That(Normalize(note.Element.Text)).IsEqualTo(SeededNoteText);
    }

    [Test]
    public async Task Update_FailingEntity_NoEntityReportsUpdated()
    {
        var (note, failingNameEntity) = PrepareFailingUpdate();

        UpdateModel(ProjectGroup([note.Entity, failingNameEntity]));

        await Assert.That(note.Entity.UpdatedInModel).IsFalse();
        await Assert.That(failingNameEntity.UpdatedInModel).IsFalse();
    }

    [Test]
    public async Task Update_FailingEntity_ReportsRolledBackEntities()
    {
        var (note, failingNameEntity) = PrepareFailingUpdate();

        var monitor = UpdateModel(ProjectGroup([note.Entity, failingNameEntity]));

        using (Assert.Multiple())
        {
            await Assert.That(monitor.ModelUpdatedReport).IsEqualTo((0, 0, 0));
            await Assert.That(monitor.RolledBackEntitiesCount).IsEqualTo(2);
            await Assert.That(note.Entity.RollbackReason).IsNotNull();
            await Assert.That(failingNameEntity.RollbackReason).IsNotNull();
        }
    }

    [Test]
    public async Task Update_FailingDocument_DoesNotAffectOtherDocuments()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var familyGroup = new FamilyTextRetriever(family).EntityGroup!;
        FakeTranslation.TranslateAll([familyGroup]);
        var (note, failingNameEntity) = PrepareFailingUpdate();

        var monitor = UpdateModel(ProjectGroup([note.Entity, failingNameEntity]), familyGroup);

        using (Assert.Multiple())
        {
            await Assert.That(familyGroup.TranslationEntities.All(entity => entity.UpdatedInModel)).IsTrue();
            await Assert.That(familyGroup.TranslationEntities.All(entity => entity.RollbackReason is null)).IsTrue();
            await Assert.That(monitor.ModelUpdatedReport)
                .IsEqualTo((0, SampleElements.TaggedFamilyTextCount, 1));
            await Assert.That(monitor.RolledBackEntitiesCount).IsEqualTo(2);
        }
    }

    /// <summary>
    /// A translated text note followed by a schedule rename to another schedule's name, which Revit rejects.
    /// </summary>
    private ((TextNote Element, TranslationEntity Entity) Note, TranslationEntity FailingNameEntity) PrepareFailingUpdate()
    {
        var (note, _) = SeedNoteAndComment();
        var noteEntity = new TextElementTextRetriever(note).ElementTranslationUnits[0];
        noteEntity.TranslatedText = FakeTranslation.Translate(noteEntity.OriginalText);

        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);
        var otherSchedule = (ViewSchedule)Document.GetElement(SampleElements.OtherSchedule);
        var failingNameEntity = new ElementTextRetriever(schedule).ElementTranslationUnits
            .Single(entity => entity.TranslationDetails == TranslationDetails.ElementName);
        failingNameEntity.TranslatedText = otherSchedule.Name;

        return ((note, noteEntity), failingNameEntity);
    }

    private (TextNote Note, FamilyInstance Instance) SeedNoteAndComment()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        var instance = (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA);
        Modify(() =>
        {
            note.Text = SeededNoteText;
            instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(SeededComment);
        });

        return (note, instance);
    }

    private static TranslationEntity CommentEntity(Element instance)
    {
        return new ElementParameterTextRetriever(instance).ElementTranslationUnits
            .FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)!;
    }

    private static string Comment(Element instance)
    {
        return instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString();
    }
}
