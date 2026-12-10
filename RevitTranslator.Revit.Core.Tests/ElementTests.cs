using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Tests.Infrastructure;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class ElementTests : SampleModelTest
{
    private const string SeededInstanceComment = "Seeded instance comment";
    private const string SeededTypeComment = "Seeded type comment";

    [Test]
    public async Task Retrieve_Instance_ReturnsInstanceParameter()
    {
        var instance = (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA);
        Modify(() => InstanceComments(instance).Set(SeededInstanceComment));

        var entities = new ElementParameterTextRetriever(instance).ElementTranslationUnits;

        var commentEntity = entities.FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
        await Assert.That(commentEntity).IsNotNull();
        await Assert.That(commentEntity!.OriginalText).IsEqualTo(SeededInstanceComment);
        await Assert.That(commentEntity.ParentElementId).IsEqualTo(instance.Id);
    }

    [Test]
    public async Task Retrieve_ElementType_ReturnsNameAndTypeParameter()
    {
        var elementType = (ElementType)Document.GetElement(SampleElements.SharedType);
        Modify(() => TypeComments(elementType).Set(SeededTypeComment));

        var entities = new ElementTextRetriever(elementType).ElementTranslationUnits;

        var nameEntity = entities.Single(entity => entity.TranslationDetails == TranslationDetails.ElementName);
        await Assert.That(nameEntity.OriginalText).IsEqualTo(elementType.Name);
        await Assert.That(nameEntity.Element).IsSameReferenceAs(elementType);
        var commentEntity = entities.FindParameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS);
        await Assert.That(commentEntity?.OriginalText).IsEqualTo(SeededTypeComment);
    }

    [Test]
    public async Task Retrieve_Instance_ReturnsOnlyUsableParameters()
    {
        var instance = (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA);
        Modify(() => InstanceComments(instance).Set("12345"));

        var entities = new ElementParameterTextRetriever(instance).ElementTranslationUnits;

        await Assert.That(entities.FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)).IsNull();
        var parameters = entities.Select(entity => entity.Element).Cast<Parameter>().ToList();
        using (Assert.Multiple())
        {
            await Assert.That(parameters.All(parameter => parameter.StorageType == StorageType.String)).IsTrue();
            await Assert.That(parameters.All(parameter => !parameter.IsReadOnly)).IsTrue();
            await Assert.That(parameters.Any(parameter => parameter.Definition.Name.Contains("GUID"))).IsFalse();
            await Assert.That(parameters.Any(parameter => parameter.Definition.Name == "Text Font")).IsFalse();
            await Assert.That(entities.All(entity => entity.OriginalText.HasText())).IsTrue();
        }
    }

    [Test]
    public async Task Update_InstanceParameter_IsTranslated()
    {
        var instance = (FamilyInstance)Document.GetElement(SampleElements.SameTypeInstanceA);
        Modify(() => InstanceComments(instance).Set(SeededInstanceComment));
        var entities = new ElementParameterTextRetriever(instance).ElementTranslationUnits;
        var group = ProjectGroup([entities.FindParameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)!]);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        await Assert.That(InstanceComments(instance).AsString()).IsEqualTo(FakeTranslation.Translate(SeededInstanceComment));
    }

    [Test]
    public async Task Update_ElementType_NameAndTypeParameterAreTranslated()
    {
        var elementType = (ElementType)Document.GetElement(SampleElements.SharedType);
        var originalName = elementType.Name;
        Modify(() => TypeComments(elementType).Set(SeededTypeComment));
        var entities = new ElementTextRetriever(elementType).ElementTranslationUnits;
        var group = ProjectGroup(entities.Where(entity =>
            entity.TranslationDetails == TranslationDetails.ElementName
            || entity == entities.FindParameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS)));
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);

        using (Assert.Multiple())
        {
            await Assert.That(elementType.Name).IsEqualTo(FakeTranslation.Translate(originalName));
            await Assert.That(TypeComments(elementType).AsString()).IsEqualTo(FakeTranslation.Translate(SeededTypeComment));
        }
    }

    private static Parameter InstanceComments(Element element) => element.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);

    private static Parameter TypeComments(Element element) => element.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_COMMENTS);
}
