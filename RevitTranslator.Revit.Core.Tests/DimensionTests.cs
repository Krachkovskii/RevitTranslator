using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class DimensionTests : SampleModelTest
{
    private const int SeededSegmentIndex = 1;

    private static readonly Dictionary<TranslationDetails, string> SeededOverrides = new()
    {
        [TranslationDetails.DimensionAbove] = "Above text",
        [TranslationDetails.DimensionBelow] = "Below text",
        [TranslationDetails.DimensionPrefix] = "Prefix text",
        [TranslationDetails.DimensionSuffix] = "Suffix text",
        [TranslationDetails.DimensionOverride] = "Override text",
    };

    [Test]
    public async Task Retrieve_SingleSegmentDimension_ReturnsAllOverrides()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.SingleSegmentDimension);
        Modify(() => SeedOverrides(dimension));

        var entities = new DimensionTextRetriever(dimension).ElementTranslationUnits;

        await Assert.That(entities.ToDictionary(entity => entity.TranslationDetails, entity => entity.OriginalText))
            .IsEquivalentTo(SeededOverrides);
        await Assert.That(entities.All(entity => ReferenceEquals(entity.Element, dimension))).IsTrue();
        await Assert.That(entities.All(entity => entity.ElementId == dimension.Id)).IsTrue();
    }

    [Test]
    public async Task Retrieve_MultiSegmentDimension_ReturnsOverridesOfSeededSegmentOnly()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.MultiSegmentDimension);
        Modify(() => SeedOverrides(dimension.Segments.get_Item(SeededSegmentIndex)));

        var entities = new DimensionTextRetriever(dimension).ElementTranslationUnits;

        await Assert.That(entities.ToDictionary(entity => entity.TranslationDetails, entity => entity.OriginalText))
            .IsEquivalentTo(SeededOverrides);
        using (Assert.Multiple())
        {
            await Assert.That(entities.All(entity => entity.Element is DimensionSegment)).IsTrue();
            await Assert.That(entities.All(entity => entity.ParentElementId == dimension.Id)).IsTrue();
            await Assert.That(entities.All(entity => entity.ElementId == dimension.Id)).IsTrue();
        }
    }

    [Test]
    public async Task Update_SingleSegmentDimension_AllOverridesAreTranslated()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.SingleSegmentDimension);
        Modify(() => SeedOverrides(dimension));
        var group = ProjectGroup(new DimensionTextRetriever(dimension).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(ReadOverrides(dimension)).IsEquivalentTo(TranslatedOverrides());
    }

    [Test]
    public async Task Update_MultiSegmentDimension_OnlySeededSegmentIsTranslated()
    {
        var dimension = (Dimension)Document.GetElement(SampleElements.MultiSegmentDimension);
        Modify(() => SeedOverrides(dimension.Segments.get_Item(SeededSegmentIndex)));
        var group = ProjectGroup(new DimensionTextRetriever(dimension).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(ReadOverrides(dimension.Segments.get_Item(SeededSegmentIndex))).IsEquivalentTo(TranslatedOverrides());
        var otherSegmentTexts = dimension.Segments
            .Cast<DimensionSegment>()
            .Where((_, index) => index != SeededSegmentIndex)
            .SelectMany(segment => ReadOverrides(segment).Values);
        await Assert.That(otherSegmentTexts.All(string.IsNullOrEmpty)).IsTrue();
    }

    private static Dictionary<TranslationDetails, string> TranslatedOverrides()
    {
        return SeededOverrides.ToDictionary(pair => pair.Key, pair => FakeTranslation.Translate(pair.Value));
    }

    private static void SeedOverrides(Dimension dimension)
    {
        dimension.Above = SeededOverrides[TranslationDetails.DimensionAbove];
        dimension.Below = SeededOverrides[TranslationDetails.DimensionBelow];
        dimension.Prefix = SeededOverrides[TranslationDetails.DimensionPrefix];
        dimension.Suffix = SeededOverrides[TranslationDetails.DimensionSuffix];
        dimension.ValueOverride = SeededOverrides[TranslationDetails.DimensionOverride];
    }

    private static void SeedOverrides(DimensionSegment segment)
    {
        segment.Above = SeededOverrides[TranslationDetails.DimensionAbove];
        segment.Below = SeededOverrides[TranslationDetails.DimensionBelow];
        segment.Prefix = SeededOverrides[TranslationDetails.DimensionPrefix];
        segment.Suffix = SeededOverrides[TranslationDetails.DimensionSuffix];
        segment.ValueOverride = SeededOverrides[TranslationDetails.DimensionOverride];
    }

    private static Dictionary<TranslationDetails, string> ReadOverrides(Dimension dimension)
    {
        return new Dictionary<TranslationDetails, string>
        {
            [TranslationDetails.DimensionAbove] = dimension.Above,
            [TranslationDetails.DimensionBelow] = dimension.Below,
            [TranslationDetails.DimensionPrefix] = dimension.Prefix,
            [TranslationDetails.DimensionSuffix] = dimension.Suffix,
            [TranslationDetails.DimensionOverride] = dimension.ValueOverride,
        };
    }

    private static Dictionary<TranslationDetails, string> ReadOverrides(DimensionSegment segment)
    {
        return new Dictionary<TranslationDetails, string>
        {
            [TranslationDetails.DimensionAbove] = segment.Above,
            [TranslationDetails.DimensionBelow] = segment.Below,
            [TranslationDetails.DimensionPrefix] = segment.Prefix,
            [TranslationDetails.DimensionSuffix] = segment.Suffix,
            [TranslationDetails.DimensionOverride] = segment.ValueOverride,
        };
    }
}
