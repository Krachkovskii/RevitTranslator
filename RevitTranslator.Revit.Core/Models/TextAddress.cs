using RevitTranslator.Revit.Core.Enums;

namespace RevitTranslator.Revit.Core.Models;

/// <summary>
/// Identifies one piece of text in a model so that it can be saved, e.g. to an exchange file,
/// and found again in a later job. Unlike <see cref="TranslationEntity"/>, it holds plain values only and no Revit types,
/// so that it can be copied into contracts that do not reference Revit.
/// </summary>
/// <remarks>
/// Which of the optional fields are set depends on <see cref="Kind"/>; the others are null.
/// The fields and kind codes of a <see cref="SchemaVersion"/> never change meaning: a breaking change is a new version.
/// </remarks>
public sealed record TextAddress
{
    /// <summary>
    /// Version of the rules for reading an address.
    /// </summary>
    public const int SchemaVersion = 1;

    /// <summary>
    /// The document that holds the element: empty for the project itself, otherwise the families to go through
    /// from the project down, the first loaded in the project, each next one loaded in the previous.
    /// </summary>
    public IReadOnlyList<FamilyReference> FamilyPath { get; init; } = [];

    /// <summary>
    /// UniqueId of the element that holds the text, in the document given by <see cref="FamilyPath"/>.
    /// For a parameter, its owner; for a schedule heading, the schedule; for a dimension segment, the dimension.
    /// </summary>
    public string ElementUniqueId { get; init; } = string.Empty;

    /// <summary>
    /// Which text of the element this is.
    /// </summary>
    public TextKind Kind { get; init; }

    /// <summary>
    /// <see cref="TextKind.BuiltInParameter"/>: the numeric value of the built-in parameter.
    /// </summary>
    public int? BuiltInParameterId { get; init; }

    /// <summary>
    /// <see cref="TextKind.SharedParameter"/>: the GUID of the shared parameter.
    /// </summary>
    public Guid? SharedParameterGuid { get; init; }

    /// <summary>
    /// <see cref="TextKind.NamedParameter"/>: the name of the parameter.
    /// </summary>
    public string? ParameterName { get; init; }

    /// <summary>
    /// <see cref="TextKind.ScheduleHeading"/>: the id of the schedule field, which does not change when fields are reordered.
    /// </summary>
    public int? ScheduleFieldId { get; init; }

    /// <summary>
    /// <see cref="TextKind.DimensionText"/>: the index of the segment, for a dimension of several segments only.
    /// </summary>
    public int? DimensionSegmentIndex { get; init; }

    /// <summary>
    /// <see cref="TextKind.DimensionText"/> and <see cref="TextKind.ProjectInformation"/>: which of the element's texts this is.
    /// </summary>
    public TranslationDetails Details { get; init; } = TranslationDetails.None;

    /// <summary>
    /// The text as it was when the address was made, so a later job can tell whether the model's text has changed since.
    /// </summary>
    public string SourceText { get; init; } = string.Empty;

    public bool Equals(TextAddress? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return FamilyPath.SequenceEqual(other.FamilyPath)
               && ElementUniqueId == other.ElementUniqueId
               && Kind == other.Kind
               && BuiltInParameterId == other.BuiltInParameterId
               && SharedParameterGuid == other.SharedParameterGuid
               && ParameterName == other.ParameterName
               && ScheduleFieldId == other.ScheduleFieldId
               && DimensionSegmentIndex == other.DimensionSegmentIndex
               && Details == other.Details
               && SourceText == other.SourceText;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            foreach (var family in FamilyPath)
            {
                hash = hash * 31 + family.GetHashCode();
            }

            hash = hash * 31 + ElementUniqueId.GetHashCode();
            hash = hash * 31 + (int)Kind;
            hash = hash * 31 + (int)Details;
            hash = hash * 31 + SourceText.GetHashCode();
            return hash;
        }
    }
}
