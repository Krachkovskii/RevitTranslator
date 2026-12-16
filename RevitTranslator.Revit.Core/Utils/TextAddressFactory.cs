using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;

namespace RevitTranslator.Revit.Core.Utils;

/// <summary>
/// Makes the <see cref="TextAddress"/> of each kind of text from the Revit objects it is read from.
/// </summary>
public static class TextAddressFactory
{
    public static TextAddress ForElementName(Element element, string sourceText) => new()
    {
        ElementUniqueId = element.UniqueId,
        Kind = TextKind.ElementName,
        SourceText = sourceText,
    };

    public static TextAddress ForParameter(Parameter parameter, string sourceText)
    {
        var address = new TextAddress
        {
            ElementUniqueId = parameter.Element.UniqueId,
            SourceText = sourceText,
        };

        if (parameter.Definition is InternalDefinition { BuiltInParameter: var builtInParameter }
            && builtInParameter != BuiltInParameter.INVALID)
        {
            return address with { Kind = TextKind.BuiltInParameter, BuiltInParameterId = (int)builtInParameter };
        }

        if (parameter.IsShared)
        {
            return address with { Kind = TextKind.SharedParameter, SharedParameterGuid = parameter.GUID };
        }

        return address with { Kind = TextKind.NamedParameter, ParameterName = parameter.Definition.Name };
    }

    public static TextAddress ForTextElement(TextElement textElement, string sourceText) => new()
    {
        ElementUniqueId = textElement.UniqueId,
        Kind = TextKind.TextElement,
        SourceText = sourceText,
    };

    public static TextAddress ForScheduleHeading(ViewSchedule schedule, ScheduleField field, string sourceText) => new()
    {
        ElementUniqueId = schedule.UniqueId,
        Kind = TextKind.ScheduleHeading,
        ScheduleFieldId = field.FieldId.IntegerValue,
        SourceText = sourceText,
    };

    /// <param name="segmentIndex">Index of the segment for a dimension of several segments, otherwise null.</param>
    public static TextAddress ForDimension(Dimension dimension, int? segmentIndex, TranslationDetails details, string sourceText) => new()
    {
        ElementUniqueId = dimension.UniqueId,
        Kind = TextKind.DimensionText,
        DimensionSegmentIndex = segmentIndex,
        Details = details,
        SourceText = sourceText,
    };

    public static TextAddress ForProjectInformation(Document document, TranslationDetails details, string sourceText) => new()
    {
        ElementUniqueId = document.ProjectInformation.UniqueId,
        Kind = TextKind.ProjectInformation,
        Details = details,
        SourceText = sourceText,
    };

    /// <summary>
    /// The address of the same text, reached from the document the family is loaded into.
    /// </summary>
    public static TextAddress InFamily(this TextAddress address, Family family)
    {
        var step = new FamilyReference { FamilyUniqueId = family.UniqueId, FamilyName = family.Name };
        return address with { FamilyPath = [step, ..address.FamilyPath] };
    }
}
