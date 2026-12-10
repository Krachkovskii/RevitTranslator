using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

public static class TranslationEntityQueries
{
    public static TranslationEntity? FindParameter(
        this IEnumerable<TranslationEntity> entities,
        BuiltInParameter builtInParameter,
        ElementId? ownerId = null)
    {
        return entities.FirstOrDefault(entity =>
            entity.Element is Parameter { Definition: InternalDefinition definition }
            && definition.BuiltInParameter == builtInParameter
            && (ownerId is null || entity.ParentElementId == ownerId));
    }

    public static TranslationEntity? FindName(this IEnumerable<TranslationEntity> entities, ElementId elementId)
    {
        return entities.FirstOrDefault(entity =>
            entity.TranslationDetails == TranslationDetails.ElementName
            && entity.ElementId == elementId);
    }

    public static List<TranslationEntity> AllEntities(this IEnumerable<DocumentTranslationEntityGroup> groups)
    {
        return groups.SelectMany(group => group.TranslationEntities).ToList();
    }
}
