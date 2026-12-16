namespace RevitTranslator.Revit.Core.Models;

/// <summary>
/// One step from a document down into a family loaded in it. Plain values only.
/// </summary>
public sealed record FamilyReference
{
    /// <summary>
    /// UniqueId of the family element in the document it is loaded into.
    /// </summary>
    public string FamilyUniqueId { get; init; } = string.Empty;

    /// <summary>
    /// Name of the family, which is unique among the families of the document it is loaded into.
    /// Kept in case reloading the family gives the family element a new UniqueId.
    /// </summary>
    public string FamilyName { get; init; } = string.Empty;
}
