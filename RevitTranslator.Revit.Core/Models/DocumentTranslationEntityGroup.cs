namespace RevitTranslator.Revit.Core.Models;

public sealed class DocumentTranslationEntityGroup(Document document, bool isOpenedForTranslation = false)
{
    public Document Document { get; } = document;
    public List<TranslationEntity> TranslationEntities { get; } = [];

    /// <summary>
    /// True if the document was opened only to retrieve its text, so it must be closed once it is no longer needed.
    /// Documents that were already open, e.g. by the user, are never closed.
    /// </summary>
    public bool IsOpenedForTranslation { get; set; } = isOpenedForTranslation;

    /// <summary>
    /// Title of the document, kept so it can still be reported after the document is closed.
    /// </summary>
    public string DocumentTitle { get; } = document.Title;

    /// <summary>
    /// Whether the document is a family document, kept so it can still be read after the document is closed.
    /// </summary>
    public bool IsFamilyDocument { get; } = document.IsFamilyDocument;
}
