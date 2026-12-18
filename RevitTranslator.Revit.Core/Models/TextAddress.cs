using RevitTranslator.Revit.Core.Enums;

namespace RevitTranslator.Revit.Core.Models;

/// <summary>
/// Identifies one piece of text in a model so that it can be saved, e.g. to an exchange file,
/// and found again in a later job. Unlike <see cref="TranslationEntity"/>, it holds plain values only and no Revit types,
/// so that it can be copied into contracts that do not reference Revit.
/// </summary>
/// <remarks>
/// Which of the optional fields are set depends on <see cref="Kind"/>; the others are null.
/// An address is relative to the file it was made from, and does not say which file that is: see <see cref="DocumentFingerprint"/>.
/// Text of a family loaded in another document has no address, because Revit gives the elements of such a family
/// new UniqueIds every time it is opened. Open the family file itself to address its text.
/// The fields and kind codes of a <see cref="SchemaVersion"/> never change meaning: a breaking change is a new version.
/// </remarks>
public sealed record TextAddress
{
    /// <summary>
    /// Version of the rules for reading an address.
    /// </summary>
    public const int SchemaVersion = 1;

    /// <summary>
    /// UniqueId of the element that holds the text, in the document the job was run on: a project or a family file.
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
}
