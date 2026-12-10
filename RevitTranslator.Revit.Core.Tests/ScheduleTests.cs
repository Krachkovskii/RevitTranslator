using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class ScheduleTests : SampleModelTest
{
    [Test]
    public async Task Retrieve_ViewSchedule_ReturnsColumnHeadings()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);

        var entities = new ScheduleTextRetriever(schedule).ElementTranslationUnits;

        await Assert.That(entities.Select(entity => entity.OriginalText)).IsEquivalentTo(SampleElements.ScheduleHeadings);
        using (Assert.Multiple())
        {
            await Assert.That(entities.All(entity => entity.Element is ScheduleField)).IsTrue();
            await Assert.That(entities.All(entity => entity.ParentElementId == schedule.Id)).IsTrue();
            await Assert.That(entities.All(entity => entity.ElementId == schedule.Id)).IsTrue();
        }
    }

    [Test]
    public async Task Retrieve_ScheduleSheetInstance_ReturnsHeadingsOfItsSchedule()
    {
        var scheduleInstance = GetScheduleSheetInstance();

        var entities = new ScheduleTextRetriever(scheduleInstance).ElementTranslationUnits;

        await Assert.That(entities.Select(entity => entity.OriginalText)).IsEquivalentTo(SampleElements.ScheduleHeadings);
        await Assert.That(entities.All(entity => entity.ParentElementId == SampleElements.Schedule)).IsTrue();
    }

    [Test]
    public async Task Retrieve_HeadingsWithoutLetters_AreSkipped()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);
        Modify(() =>
        {
            schedule.Definition.GetField(0).ColumnHeading = "2024";
            schedule.Definition.GetField(1).ColumnHeading = string.Empty;
        });

        var entities = new ScheduleTextRetriever(schedule).ElementTranslationUnits;

        await Assert.That(entities.Select(entity => entity.OriginalText))
            .IsEquivalentTo(SampleElements.ScheduleHeadings.Skip(2));
    }

    [Test]
    public async Task Retrieve_ViewSchedule_ReturnsScheduleName()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);

        var entities = new ElementTextRetriever(schedule).ElementTranslationUnits;

        var nameEntity = entities.Single(entity => entity.TranslationDetails == TranslationDetails.ElementName);
        await Assert.That(nameEntity.OriginalText).IsEqualTo(schedule.Name);
        await Assert.That(nameEntity.Element).IsSameReferenceAs(schedule);
    }

    [Test]
    public async Task Retrieve_ScheduleSheetInstance_ReturnsNameOfItsSchedule()
    {
        var scheduleInstance = GetScheduleSheetInstance();
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);

        var entities = new ElementTextRetriever(scheduleInstance).ElementTranslationUnits;

        var nameEntity = entities.Single(entity => entity.TranslationDetails == TranslationDetails.ElementName);
        await Assert.That(nameEntity.OriginalText).IsEqualTo(schedule.Name);
        await Assert.That(nameEntity.ElementId).IsEqualTo(schedule.Id);
    }

    [Test]
    public async Task Update_ViewSchedule_HeadingsAreTranslated()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);
        var group = ProjectGroup(new ScheduleTextRetriever(schedule).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(ReadHeadings(schedule))
            .IsEquivalentTo(SampleElements.ScheduleHeadings.Select(FakeTranslation.Translate));
    }

    [Test]
    public async Task Update_ScheduleSheetInstance_HeadingsAreTranslated()
    {
        var scheduleInstance = GetScheduleSheetInstance();
        var group = ProjectGroup(new ScheduleTextRetriever(scheduleInstance).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(ReadHeadings((ViewSchedule)Document.GetElement(SampleElements.Schedule)))
            .IsEquivalentTo(SampleElements.ScheduleHeadings.Select(FakeTranslation.Translate));
    }

    [Test]
    public async Task Update_ScheduleName_IsTranslated()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);
        var originalName = schedule.Name;
        var nameEntities = new ElementTextRetriever(schedule).ElementTranslationUnits
            .Where(entity => entity.TranslationDetails == TranslationDetails.ElementName);
        var group = ProjectGroup(nameEntities);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(schedule.Name).IsEqualTo(FakeTranslation.Translate(originalName));
    }

    private static List<string> ReadHeadings(ViewSchedule schedule)
    {
        var definition = schedule.Definition;
        return Enumerable.Range(0, definition.GetFieldCount())
            .Select(index => definition.GetField(index).ColumnHeading)
            .ToList();
    }
}
