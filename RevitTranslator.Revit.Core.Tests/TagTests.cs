using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class TagTests : SampleModelTest
{
    private const string SeededInstanceComment = "Tagged instance comment";
    private const string SeededTypeComment = "Tagged type comment";

    [Test]
    public async Task Retrieve_Tag_ReturnsTextOfTaggedInstanceTypeAndFamily()
    {
        var (tag, instance) = SeedTaggedInstance();

        var groups = RetrieveAll(tag);

        var projectEntities = groups[0].TranslationEntities;
        using (Assert.Multiple())
        {
            await Assert.That(projectEntities.FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS, instance.Id)?.OriginalText)
                .IsEqualTo(SeededInstanceComment);
            await Assert.That(projectEntities.FindParameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS, instance.Symbol.Id)?.OriginalText)
                .IsEqualTo(SeededTypeComment);
            await Assert.That(projectEntities.FindName(instance.Symbol.Id)?.OriginalText).IsEqualTo(instance.Symbol.Name);
            await Assert.That(groups.Count).IsEqualTo(2);
            await Assert.That(groups[1].Document.IsFamilyDocument).IsTrue();
            await Assert.That(groups[1].TranslationEntities.Count).IsEqualTo(SampleElements.TaggedFamilyTextCount);
        }
    }

    [Test]
    public async Task Update_Tag_TaggedInstanceTypeAndFamilyAreTranslated()
    {
        var (tag, instance) = SeedTaggedInstance();
        var originalTypeName = instance.Symbol.Name;
        var groups = RetrieveAll(tag);
        FakeTranslation.TranslateAll(groups);
        var expectedFamilyTexts = groups[1].TranslationEntities.Select(entity => entity.TranslatedText).ToList();

        UpdateModel(groups.ToArray());

        var symbol = ((FamilyInstance)Document.GetElement(SampleElements.TaggedInstance)).Symbol;
        using (Assert.Multiple())
        {
            await Assert.That(instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).AsString())
                .IsEqualTo(FakeTranslation.Translate(SeededInstanceComment));
            await Assert.That(symbol.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS).AsString())
                .IsEqualTo(FakeTranslation.Translate(SeededTypeComment));
            await Assert.That(symbol.Name).IsEqualTo(FakeTranslation.Translate(originalTypeName));
            await Assert.That(ReadFamilyTexts(symbol.Family)).IsEquivalentTo(expectedFamilyTexts);
        }
    }

    private (IndependentTag Tag, FamilyInstance Instance) SeedTaggedInstance()
    {
        var tag = (IndependentTag)Document.GetElement(SampleElements.Tag);
        var instance = (FamilyInstance)Document.GetElement(SampleElements.TaggedInstance);
        Modify(() =>
        {
            instance.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS).Set(SeededInstanceComment);
            instance.Symbol.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS).Set(SeededTypeComment);
        });

        return (tag, instance);
    }
}
