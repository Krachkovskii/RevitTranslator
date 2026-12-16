using System.Text.Json;
using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Tests.Infrastructure;
using RevitTranslator.Revit.Core.Utils;
using CoreParameterUtils = RevitTranslator.Revit.Core.Utils.ParameterUtils;

namespace RevitTranslator.Revit.Core.Tests;

/// <summary>
/// Every kind of text gets an address that survives being written to JSON and read back (#87).
/// </summary>
public sealed class AddressTests : SampleModelTest
{
    private const int SeededSegmentIndex = 1;
    private const string SeededText = "Seeded address text";

    [Test]
    public async Task TextKind_ValuesNeverChange()
    {
        // Saved addresses store these numbers: a failure here breaks every file written before.
        var values = Enum.GetValues(typeof(TextKind)).Cast<TextKind>().ToDictionary(kind => kind.ToString(), kind => (int)kind);

        await Assert.That(values).IsEquivalentTo(new Dictionary<string, int>
        {
            [nameof(TextKind.ElementName)] = 1,
            [nameof(TextKind.BuiltInParameter)] = 2,
            [nameof(TextKind.SharedParameter)] = 3,
            [nameof(TextKind.NamedParameter)] = 4,
            [nameof(TextKind.TextElement)] = 5,
            [nameof(TextKind.ScheduleHeading)] = 6,
            [nameof(TextKind.DimensionText)] = 7,
            [nameof(TextKind.ProjectInformation)] = 8,
        });
    }

    [Test]
    public async Task TranslationDetails_ValuesNeverChange()
    {
        var names = Enum.GetValues(typeof(TranslationDetails)).Cast<TranslationDetails>()
            .OrderBy(details => (int)details)
            .Select(details => $"{(int)details}:{details}");

        await Assert.That(names).IsEquivalentTo([
            "0:None", "1:ElementName", "2:DimensionAbove", "3:DimensionBelow", "4:DimensionPrefix",
            "5:DimensionSuffix", "6:DimensionOverride", "7:ProjectInfoAddress", "8:ProjectInfoAuthor",
            "9:ProjectInfoBuildingName", "10:ProjectInfoClientName", "11:ProjectInfoIssueDate", "12:ProjectInfoName",
            "13:ProjectInfoNumber", "14:ProjectInfoOrganizationDescription", "15:ProjectInfoOrganizationName",
            "16:ProjectInfoStatus",
        ]);
    }

    [Test]
    public async Task Address_HoldsNoRevitTypes()
    {
        var revitTypes = new[] { typeof(TextAddress), typeof(FamilyReference) }
            .SelectMany(type => type.GetProperties())
            .SelectMany(property => FlattenType(property.PropertyType))
            .Where(type => type.Assembly == typeof(Element).Assembly)
            .ToList();

        await Assert.That(revitTypes).IsEmpty();
    }

    [Test]
    public async Task Json_StoresKindAsNumber()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        var entity = new TextElementTextRetriever(note).ElementTranslationUnits.Single();

        var json = JsonSerializer.Serialize(entity.Address);

        await Assert.That(json).Contains("\"Kind\":5");
        await Assert.That(json).DoesNotContain(nameof(TextKind.TextElement));
    }

    [Test]
    public async Task ElementName_RoundTrips()
    {
        var elementType = (ElementType)Document.GetElement(SampleElements.SharedType);

        var entity = new ElementTextRetriever(elementType).ElementTranslationUnits.FindName(elementType.Id)!;

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.ElementName);
        await Assert.That(address.ElementUniqueId).IsEqualTo(elementType.UniqueId);
    }

    [Test]
    public async Task ScheduleSheetInstanceName_IsAddressedToItsSchedule()
    {
        var scheduleInstance = GetScheduleSheetInstance();
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);

        var entity = new ElementTextRetriever(scheduleInstance).ElementTranslationUnits.FindName(schedule.Id)!;

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.ElementUniqueId).IsEqualTo(schedule.UniqueId);
    }

    [Test]
    public async Task BuiltInParameter_RoundTrips()
    {
        var instance = (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA);
        Modify(() => instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(SeededText));

        var entity = new ElementParameterTextRetriever(instance).ElementTranslationUnits
            .FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)!;

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.BuiltInParameter);
        await Assert.That(address.BuiltInParameterId).IsEqualTo((int)BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
        await Assert.That(address.ElementUniqueId).IsEqualTo(instance.UniqueId);
        await Assert.That(address.SourceText).IsEqualTo(SeededText);
    }

    [Test]
    public async Task SharedParameter_RoundTrips()
    {
        var parameter = FindUsableParameter(shared: true);
        Skip.When(parameter is null, "The sample model has no shared text parameter with a value.");

        var entity = RetrieveParameter(parameter!);

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.SharedParameter);
        await Assert.That(address.SharedParameterGuid).IsEqualTo(parameter!.GUID);
        await Assert.That(address.ElementUniqueId).IsEqualTo(parameter.Element.UniqueId);
    }

    [Test]
    public async Task NamedParameter_RoundTrips()
    {
        var parameter = FindUsableParameter(shared: false);
        Skip.When(parameter is null, "The sample model has no project text parameter with a value.");

        var entity = RetrieveParameter(parameter!);

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.NamedParameter);
        await Assert.That(address.ParameterName).IsEqualTo(parameter!.Definition.Name);
        await Assert.That(address.ElementUniqueId).IsEqualTo(parameter.Element.UniqueId);
    }

    [Test]
    public async Task TextNote_RoundTrips()
    {
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);

        var entity = new TextElementTextRetriever(note).ElementTranslationUnits.Single();

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.TextElement);
        await Assert.That(address.ElementUniqueId).IsEqualTo(note.UniqueId);
        await Assert.That(address.FamilyPath).IsEmpty();
    }

    [Test]
    public async Task ScheduleHeadings_RoundTrip()
    {
        var schedule = (ViewSchedule)Document.GetElement(SampleElements.Schedule);

        var entities = new ScheduleTextRetriever(schedule).ElementTranslationUnits;

        foreach (var entity in entities)
        {
            var address = await AssertRoundTrips(entity);
            await Assert.That(address.Kind).IsEqualTo(TextKind.ScheduleHeading);
            await Assert.That(address.ElementUniqueId).IsEqualTo(schedule.UniqueId);
            await Assert.That(address.ScheduleFieldId).IsEqualTo(((ScheduleField)entity.Element).FieldId.IntegerValue);
        }

        await Assert.That(entities.Select(entity => entity.Address!.ScheduleFieldId).Distinct().Count()).IsEqualTo(entities.Count);
    }

    [Test]
    public async Task SingleSegmentDimension_RoundTrips()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.SingleSegmentDimension);
        Modify(() => dimension.Above = SeededText);

        var entity = new DimensionTextRetriever(dimension).ElementTranslationUnits
            .Single(entity => entity.TranslationDetails == TranslationDetails.DimensionAbove);

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.DimensionText);
        await Assert.That(address.Details).IsEqualTo(TranslationDetails.DimensionAbove);
        await Assert.That(address.DimensionSegmentIndex).IsNull();
        await Assert.That(address.ElementUniqueId).IsEqualTo(dimension.UniqueId);
    }

    [Test]
    public async Task MultiSegmentDimension_RoundTripsWithSegmentIndex()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.MultiSegmentDimension);
        Modify(() => dimension.Segments.get_Item(SeededSegmentIndex).Suffix = SeededText);

        var entity = new DimensionTextRetriever(dimension).ElementTranslationUnits
            .Single(entity => entity.TranslationDetails == TranslationDetails.DimensionSuffix);

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.DimensionText);
        await Assert.That(address.Details).IsEqualTo(TranslationDetails.DimensionSuffix);
        await Assert.That(address.DimensionSegmentIndex).IsEqualTo(SeededSegmentIndex);
        await Assert.That(address.ElementUniqueId).IsEqualTo(dimension.UniqueId);
    }

    [Test]
    public async Task ProjectInformation_RoundTrips()
    {
        Modify(() => Document.ProjectInformation.Name = SeededText);

        var entity = new ProjectParameterTextRetriever(Document).ElementTranslationUnits
            .Single(entity => entity.TranslationDetails == TranslationDetails.ProjectInfoName);

        var address = await AssertRoundTrips(entity);
        await Assert.That(address.Kind).IsEqualTo(TextKind.ProjectInformation);
        await Assert.That(address.Details).IsEqualTo(TranslationDetails.ProjectInfoName);
        await Assert.That(address.ElementUniqueId).IsEqualTo(Document.ProjectInformation.UniqueId);
    }

    [Test]
    public async Task FamilyText_RoundTripsWithFamilyPath()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);

        var group = new FamilyTextRetriever(family).EntityGroup!;

        await Assert.That(group.TranslationEntities.Count).IsEqualTo(SampleElements.TaggedFamilyTextCount);
        foreach (var entity in group.TranslationEntities)
        {
            var address = await AssertRoundTrips(entity);
            await Assert.That(address.Kind).IsEqualTo(TextKind.TextElement);
            await Assert.That(address.ElementUniqueId).IsEqualTo(((TextElement)entity.Element).UniqueId);
            await Assert.That(address.FamilyPath).IsEquivalentTo([
                new FamilyReference { FamilyUniqueId = family.UniqueId, FamilyName = family.Name },
            ]);
        }
    }

    [Test]
    public async Task MixedSelection_EveryEntityHasAnAddressThatRoundTrips()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.SingleSegmentDimension);
        Modify(() => dimension.Prefix = SeededText);
        var groups = RetrieveAll(
            Document.GetElement(SampleElements.Tag),
            Document.GetElement(SampleElements.TextNote),
            Document.GetElement(SampleElements.Schedule),
            dimension);

        var entities = groups.AllEntities();

        await Assert.That(entities).IsNotEmpty();
        foreach (var entity in entities)
        {
            var address = await AssertRoundTrips(entity);
            await Assert.That(Enum.IsDefined(typeof(TextKind), address.Kind)).IsTrue();
            await Assert.That(address.ElementUniqueId).IsNotEmpty();
        }

        // No two entities may share an address: the resolver could not tell them apart.
        await Assert.That(entities.Select(entity => entity.Address).Distinct().Count()).IsEqualTo(entities.Count);
    }

    /// <summary>
    /// Checks, rather than assumes, that the text of a family keeps its address once the family
    /// was edited through EditFamily and loaded back into the project.
    /// </summary>
    [Test]
    public async Task FamilyReload_TextElementsKeepTheirUniqueIds()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        var uniqueIdsBefore = group.TranslationEntities.Select(entity => entity.Address!.ElementUniqueId).ToList();
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        var reloadedGroup = new FamilyTextRetriever(GetReloadedTaggedFamily()).EntityGroup!;
        var uniqueIdsAfter = reloadedGroup.TranslationEntities.Select(entity => entity.Address!.ElementUniqueId);
        await Assert.That(uniqueIdsAfter).IsEquivalentTo(uniqueIdsBefore);
    }

    [Test]
    public async Task FamilyReload_FamilyKeepsItsReference()
    {
        var family = (Family)Document.GetElement(SampleElements.TaggedFamily);
        var group = new FamilyTextRetriever(family).EntityGroup!;
        var referenceBefore = group.TranslationEntities[0].Address!.FamilyPath.Single();
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        var reloadedFamily = GetReloadedTaggedFamily();
        await Assert.That(reloadedFamily.Name).IsEqualTo(referenceBefore.FamilyName);
        await Assert.That(reloadedFamily.UniqueId).IsEqualTo(referenceBefore.FamilyUniqueId);
    }

    /// <summary>
    /// Writes the entity's address to JSON, reads it back and checks the two are equal.
    /// </summary>
    private static async Task<TextAddress> AssertRoundTrips(TranslationEntity entity)
    {
        await Assert.That(entity.Address).IsNotNull();
        var address = entity.Address!;
        await Assert.That(address.SourceText).IsEqualTo(entity.OriginalText);

        var json = JsonSerializer.Serialize(address);
        var readBack = JsonSerializer.Deserialize<TextAddress>(json);

        await Assert.That(readBack).IsEqualTo(address);
        return address;
    }

    /// <summary>
    /// Reloading replaces the family element, so reach it again through its placed instance.
    /// </summary>
    private Family GetReloadedTaggedFamily()
    {
        return ((FamilyInstance)Document.GetElement(SampleElements.TaggedInstance)).Symbol.Family;
    }

    private TranslationEntity RetrieveParameter(Parameter parameter)
    {
        return new ElementParameterTextRetriever(parameter.Element).ElementTranslationUnits
            .Single(entity => entity.Element is Parameter candidate && candidate.Id == parameter.Id);
    }

    /// <summary>
    /// Finds a translatable text parameter that is shared, or that is neither shared nor built-in.
    /// </summary>
    private Parameter? FindUsableParameter(bool shared)
    {
        var elements = new FilteredElementCollector(Document).WhereElementIsNotElementType()
            .Concat(new FilteredElementCollector(Document).WhereElementIsElementType());

        foreach (var element in elements)
        {
            foreach (Parameter parameter in element.Parameters)
            {
                if (!CoreParameterUtils.CanUseParameter(parameter) || !parameter.GetText().HasText()) continue;
                if (parameter.IsShared != shared) continue;
                if (!shared && parameter.Definition is InternalDefinition { BuiltInParameter: not BuiltInParameter.INVALID }) continue;

                return parameter;
            }
        }

        return null;
    }

    private static IEnumerable<Type> FlattenType(Type type)
    {
        yield return type;

        var elementType = type.IsArray ? type.GetElementType() : null;
        var innerTypes = type.GetGenericArguments().Concat(elementType is null ? [] : [elementType]);
        foreach (var inner in innerTypes.SelectMany(FlattenType))
        {
            yield return inner;
        }
    }
}
