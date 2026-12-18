using RevitTranslator.Revit.Core.Models;

namespace RevitTranslator.Revit.Core.Utils;

public static class DocumentFingerprintFactory
{
    private static readonly string[] RevitExtensions = [".rvt", ".rfa"];

    public static DocumentFingerprint Create(Document document) => new()
    {
        Title = RemoveExtension(document.Title),
        IsFamily = document.IsFamilyDocument,
        FamilyCategoryId = document.IsFamilyDocument ? (int?)document.OwnerFamily.FamilyCategory?.BuiltInCategory : null,
#if REVIT2024_OR_GREATER
        CreationGuid = document.CreationGUID,
#endif
    };

    /// <summary>
    /// Whether Revit adds the extension to the title depends on the Windows settings of the machine.
    /// </summary>
    private static string RemoveExtension(string title)
    {
        var extension = RevitExtensions.FirstOrDefault(candidate => title.EndsWith(candidate, StringComparison.OrdinalIgnoreCase));
        return extension is null ? title : title.Substring(0, title.Length - extension.Length);
    }
}
