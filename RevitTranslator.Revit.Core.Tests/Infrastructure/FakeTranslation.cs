using RevitTranslator.Revit.Core.Models;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

/// <summary>
/// Deterministic stand-in for a translation service: trims, reverses and prefixes the text.
/// Never introduces characters from ValidationUtils.ForbiddenParameterSymbols.
/// </summary>
public static class FakeTranslation
{
    private const string Prefix = "TR_";

    public static string Translate(string text) => Prefix + new string(text.Trim().Reverse().ToArray());

    public static void TranslateAll(IEnumerable<DocumentTranslationEntityGroup> groups)
    {
        foreach (var entity in groups.SelectMany(group => group.TranslationEntities))
        {
            entity.TranslatedText = Translate(entity.OriginalText);
        }
    }
}
