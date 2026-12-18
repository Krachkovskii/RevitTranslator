namespace RevitTranslator.Revit.Core.Models;

/// <summary>
/// Plain values that describe the file a set of <see cref="TextAddress"/> was made from, so that a later job
/// can warn when it is given a different file.
/// </summary>
/// <remarks>
/// A sanity check, not an identity: the title changes when the file is renamed,
/// and a copy made with Save As has the same <see cref="CreationGuid"/> as its original.
/// </remarks>
public sealed record DocumentFingerprint
{
    /// <summary>
    /// Title of the document, without a file extension.
    /// </summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// True for a family file, false for a project.
    /// </summary>
    public bool IsFamily { get; init; }

    /// <summary>
    /// Numeric value of the built-in category of the family, null for a project.
    /// </summary>
    public int? FamilyCategoryId { get; init; }

    /// <summary>
    /// GUID Revit gave the document when it was created, null in Revit 2023, which does not expose it.
    /// </summary>
    public Guid? CreationGuid { get; init; }
}
