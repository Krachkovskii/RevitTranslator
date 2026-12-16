namespace RevitTranslator.Revit.Core.Enums;

/// <summary>
/// Which text of an element a <see cref="Models.TextAddress"/> points at.
/// </summary>
/// <remarks>
/// Saved addresses store the number, not the name. The list is append-only:
/// a value is never removed, reused or renumbered, and its meaning never changes within a
/// <see cref="Models.TextAddress.SchemaVersion"/>. Zero is not a kind, so an address that was never filled in is recognisable.
/// </remarks>
public enum TextKind
{
    /// <summary>
    /// User-visible name of the element, e.g. of a type or a schedule.
    /// </summary>
    ElementName = 1,

    /// <summary>
    /// Value of a built-in parameter, identified by <see cref="Models.TextAddress.BuiltInParameterId"/>.
    /// </summary>
    BuiltInParameter = 2,

    /// <summary>
    /// Value of a shared parameter, identified by <see cref="Models.TextAddress.SharedParameterGuid"/>.
    /// </summary>
    SharedParameter = 3,

    /// <summary>
    /// Value of a parameter that is neither built-in nor shared, e.g. a project parameter,
    /// identified by <see cref="Models.TextAddress.ParameterName"/>.
    /// </summary>
    NamedParameter = 4,

    /// <summary>
    /// Text of a text element: a text note in a project or a text element in a family.
    /// </summary>
    TextElement = 5,

    /// <summary>
    /// Column heading of a schedule field, identified by <see cref="Models.TextAddress.ScheduleFieldId"/>.
    /// </summary>
    ScheduleHeading = 6,

    /// <summary>
    /// Text override of a dimension, identified by <see cref="Models.TextAddress.Details"/>, and by
    /// <see cref="Models.TextAddress.DimensionSegmentIndex"/> for a dimension of several segments.
    /// </summary>
    DimensionText = 7,

    /// <summary>
    /// A field of the project information, identified by <see cref="Models.TextAddress.Details"/>.
    /// </summary>
    ProjectInformation = 8,
}
