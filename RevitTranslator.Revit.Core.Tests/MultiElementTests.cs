using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Extensions;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class MultiElementTests : SampleModelTest
{
    [Test]
    public async Task CreateEntities_MixedSelection_GroupsEntitiesPerDocument()
    {
        var elements = SeedMixedSelection();
        var retriever = new MultiElementTextRetriever(new FakeRevitContextProvider(Document));

        var groups = retriever.CreateEntities(elements, false, out var unitCount);

        using (Assert.Multiple())
        {
            await Assert.That(unitCount).IsEqualTo(groups.AllEntities().Count);
            await Assert.That(groups.Count).IsEqualTo(2);
            await Assert.That(groups[0].Document.Equals(Document)).IsTrue();
            await Assert.That(groups[1].Document.IsFamilyDocument).IsTrue();
            await Assert.That(groups.All(group => group.TranslationEntities.Count > 0)).IsTrue();
            await Assert.That(groups.All(group => group.TranslationEntities.All(entity => entity.Document.Equals(group.Document)))).IsTrue();
        }
    }

    [Test]
    public async Task CreateEntities_InstancesOfSameType_TypeAndFamilyAreProcessedOnce()
    {
        var instances = new Element[]
        {
            (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA),
            (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceB),
        };

        var groups = RetrieveAll(instances);

        var typeNameEntities = groups[0].TranslationEntities
            .Count(entity => entity.TranslationDetails == TranslationDetails.ElementName && entity.ElementId == SampleElements.SharedType);
        using (Assert.Multiple())
        {
            await Assert.That(typeNameEntities).IsEqualTo(1);
            await Assert.That(groups.Count(group => group.Document.IsFamilyDocument)).IsEqualTo(1);
            await Assert.That(groups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task CreateEntities_InstancesOfSameType_SecondInstanceAddsOnlyItsOwnEntities()
    {
        var singleGroups = RetrieveAll((FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA));
        var singleProjectCount = singleGroups[0].TranslationEntities.Count;
        var singleFamilyCount = singleGroups[1].TranslationEntities.Count;

        var bothGroups = RetrieveAll(
            (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA),
            (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceB));

        var instanceBCount = bothGroups[0].TranslationEntities
            .Count(entity => entity.ParentElementId == SampleElements.SameTypeInstanceB);
        using (Assert.Multiple())
        {
            await Assert.That(bothGroups.Count).IsEqualTo(2);
            await Assert.That(bothGroups[0].TranslationEntities.Count).IsEqualTo(singleProjectCount + instanceBCount);
            await Assert.That(bothGroups[1].Document.IsFamilyDocument).IsTrue();
            await Assert.That(bothGroups[1].TranslationEntities.Count).IsEqualTo(singleFamilyCount);
            await Assert.That(bothGroups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task CreateEntities_SameInstanceSelectedTwice_IsProcessedOnce()
    {
        var singleGroups = RetrieveAll((FamilyInstance)Document.GetElement(SampleElements.TaggedInstance));

        var twiceGroups = RetrieveAll(
            (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance),
            (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance));

        using (Assert.Multiple())
        {
            await Assert.That(twiceGroups.Count).IsEqualTo(singleGroups.Count);
            await Assert.That(twiceGroups.Select(group => group.TranslationEntities.Count))
                .IsEquivalentTo(singleGroups.Select(group => group.TranslationEntities.Count));
            await Assert.That(twiceGroups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task CreateEntities_TagAndItsTaggedInstance_InstanceIsProcessedOnce()
    {
        var tagGroups = RetrieveAll((IndependentTag)Document.GetElement(SampleElements.Tag));

        var groups = RetrieveAll(
            (IndependentTag)Document.GetElement(SampleElements.Tag),
            (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance));

        using (Assert.Multiple())
        {
            await Assert.That(groups.Count).IsEqualTo(tagGroups.Count);
            await Assert.That(groups.Select(group => group.TranslationEntities.Count))
                .IsEquivalentTo(tagGroups.Select(group => group.TranslationEntities.Count));
            await Assert.That(groups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task CreateEntities_SingleInstance_PullsInItsTypeAndFamily()
    {
        var instance = (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance);

        var groups = RetrieveAll(instance);

        await Assert.That(groups[0].TranslationEntities.FindName(instance.Symbol.Id)).IsNotNull();
        await Assert.That(groups.Count(group => group.Document.IsFamilyDocument)).IsEqualTo(1);
    }

    [Test]
    public async Task CreateEntities_EmptySelection_ReturnsEmptyProjectGroup()
    {
        var retriever = new MultiElementTextRetriever(new FakeRevitContextProvider(Document));

        var groups = retriever.CreateEntities([], false, out var unitCount);

        await Assert.That(groups.Count).IsEqualTo(1);
        await Assert.That(groups[0].Document.Equals(Document)).IsTrue();
        await Assert.That(unitCount).IsEqualTo(0);
    }

    [Test]
    public async Task CreateEntities_ScheduleAndItsSheetInstance_NoDuplicateHeadings()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);
        var scheduleInstance = GetScheduleSheetInstance();

        var groups = RetrieveAll(schedule, scheduleInstance);

        var headingEntities = groups.AllEntities().Count(entity => entity.Element is ScheduleField);
        await Assert.That(headingEntities).IsEqualTo(SampleElements.ScheduleHeadings.Length);
    }

    [Test]
    public async Task CreateEntities_ScheduleAndItsSheetInstance_MatchesScheduleAlone()
    {
        var scheduleInstance = GetScheduleSheetInstance();
        var scheduleGroups = RetrieveAll((ViewSchedule)Document.GetElement(SampleElements.Schedule));

        var groups = RetrieveAll((ViewSchedule)Document.GetElement(SampleElements.Schedule), scheduleInstance);

        var scheduleNameEntities = groups.AllEntities()
            .Count(entity => entity.TranslationDetails == TranslationDetails.ElementName && entity.ElementId == SampleElements.Schedule);
        using (Assert.Multiple())
        {
            await Assert.That(groups.Count).IsEqualTo(1);
            await Assert.That(groups[0].TranslationEntities.Count).IsEqualTo(scheduleGroups[0].TranslationEntities.Count);
            await Assert.That(scheduleNameEntities).IsEqualTo(1);
            await Assert.That(groups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task CreateEntities_SheetInstanceBeforeItsSchedule_ScheduleIsProcessedOnce()
    {
        var scheduleInstance = GetScheduleSheetInstance();

        var groups = RetrieveAll(scheduleInstance, (ViewSchedule)Document.GetElement(SampleElements.Schedule));

        var entities = groups.AllEntities();
        var headingEntities = entities.Count(entity => entity.Element is ScheduleField);
        var scheduleNameEntities = entities
            .Count(entity => entity.TranslationDetails == TranslationDetails.ElementName && entity.ElementId == SampleElements.Schedule);
        using (Assert.Multiple())
        {
            await Assert.That(headingEntities).IsEqualTo(SampleElements.ScheduleHeadings.Length);
            await Assert.That(scheduleNameEntities).IsEqualTo(1);
            await Assert.That(groups.FindDuplicates()).IsEmpty();
        }
    }

    [Test]
    public async Task Update_MixedSelection_RetrievingAgainReturnsTranslations()
    {
        var elements = SeedMixedSelection();
        var groups = RetrieveAll(elements);
        FakeTranslation.TranslateAll(groups);

        UpdateModel(groups.ToArray());

        // Entities blocked by a forbidden character (e.g. a parameter holding "<None>") keep their original text.
        var entities = groups.AllEntities();
        await Assert.That(entities.All(entity => entity.UpdatedInModel != entity.IllegalCharacter.HasValue)).IsTrue();
        var expectedTexts = entities
            .Select(entity => entity.UpdatedInModel ? entity.TranslatedText : Normalize(entity.OriginalText))
            .OrderBy(text => text)
            .ToList();
        var actualTexts = RetrieveAll(SelectMixedElements()).AllEntities()
            .Select(entity => Normalize(entity.OriginalText))
            .OrderBy(text => text)
            .ToList();
        await Assert.That(actualTexts).IsEquivalentTo(expectedTexts);
    }

    [Test]
    public async Task Update_MixedSelection_ReportsCountsToMonitor()
    {
        var groups = RetrieveAll(SeedMixedSelection());
        FakeTranslation.TranslateAll(groups);

        var blockedCount = groups.AllEntities()
            .Count(entity => entity.NameHasIllegalCharacters());

        var monitor = UpdateModel(groups.ToArray());

        await Assert.That(monitor.ModelUpdatedReport).IsEqualTo((blockedCount, groups.AllEntities().Count - blockedCount, 1));
    }

    private Element[] SeedMixedSelection()
    {
        var elements = SelectMixedElements();
        var note = (TextNote)elements[0];
        var dimension = (Dimension)elements[1];
        var instance = (FamilyInstance)elements[3];
        Modify(() =>
        {
            note.Text = "Mixed selection note";
            dimension.Above = "Mixed selection above";
            dimension.Suffix = "Mixed selection suffix";
            instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set("Mixed selection comment");
        });

        return elements;
    }

    private Element[] SelectMixedElements()
    {
        return
        [
            (TextNote)Document.GetElement(SampleElements.TextNote),
            (Dimension)Document.GetElement(SampleElements.SingleSegmentDimension),
            (ViewSchedule)Document.GetElement(SampleElements.Schedule),
            (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance),
        ];
    }
}
