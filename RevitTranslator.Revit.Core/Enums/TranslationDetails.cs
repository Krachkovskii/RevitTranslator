namespace RevitTranslator.Revit.Core.Enums;

/// <summary>
/// Represents translation attribute for elements that have multiple text properties
/// </summary>
/// <remarks>
/// Stored by number in <see cref="Models.TextAddress.Details"/>: append-only, a value is never removed, reused or renumbered.
/// </remarks>
public enum TranslationDetails
{
    /// <summary>
    /// Default value
    /// </summary>
    None = 0,

    /// <summary>
    /// User-visible name of the element
    /// </summary>
    ElementName = 1,

    /// <summary>
    /// "Above" override of dimension
    /// </summary>
    DimensionAbove = 2,

    /// <summary>
    /// "Below" override of dimension
    /// </summary>
    DimensionBelow = 3,

    /// <summary>
    /// Prefix override of dimension
    /// </summary>
    DimensionPrefix = 4,

    /// <summary>
    /// Suffix override of dimension
    /// </summary>
    DimensionSuffix = 5,

    /// <summary>
    /// CurrentValue override of dimension
    /// </summary>
    DimensionOverride = 6,

    /// <summary>
    /// Address field in the document
    /// </summary>
    ProjectInfoAddress = 7,

    /// <summary>
    /// Author field in the document
    /// </summary>
    ProjectInfoAuthor = 8,

    /// <summary>
    /// Building Name field in the document
    /// </summary>
    ProjectInfoBuildingName = 9,

    /// <summary>
    /// Client Name field in the document
    /// </summary>
    ProjectInfoClientName = 10,

    /// <summary>
    /// Issue Date in the document
    /// </summary>
    ProjectInfoIssueDate = 11,

    /// <summary>
    /// Name of the project
    /// </summary>
    ProjectInfoName = 12,

    /// <summary>
    /// Number of the project
    /// </summary>
    ProjectInfoNumber = 13,

    /// <summary>
    /// Organization Description in the document
    /// </summary>
    ProjectInfoOrganizationDescription = 14,

    /// <summary>
    /// Organization Name in the document
    /// </summary>
    ProjectInfoOrganizationName = 15,

    /// <summary>
    /// Status of the project
    /// </summary>
    ProjectInfoStatus = 16,
}
