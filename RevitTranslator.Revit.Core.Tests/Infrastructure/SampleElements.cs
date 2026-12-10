namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

/// <summary>
/// Known elements of the sample model for the Revit version the tests are built for.
/// Revit 2026 and 2027 ship the same Snowdon Towers model, with the same element ids.
/// </summary>
public static class SampleElements
{
#if REVIT2023
    // rac_advanced_sample_project.rvt
    public static ElementId TextNote => Id(213581);
    public static ElementId SingleSegmentDimension => Id(213196);
    public static ElementId MultiSegmentDimension => Id(213203);

    public static ElementId Schedule => Id(217745);
    // The model has no schedule placed on a sheet: tests place Schedule on this sheet.
    public static ElementId? ScheduleSheetInstance => null;
    public static ElementId ScheduleSheet => Id(213102);
    public static string[] ScheduleHeadings { get; } =
        ["Door #", "Width", "Height", "Hardware Group", "Type", "Material", "Fire Rating", "Comments"];

    public static ElementId Tag => Id(216508);
    public static ElementId TaggedInstance => Id(145607);
    public static ElementId TaggedFamily => Id(98188);
    public static int TaggedFamilyTextCount => 4;

    public static ElementId SameTypeInstanceA => Id(145607);
    public static ElementId SameTypeInstanceB => Id(145683);
    public static ElementId SharedType => Id(33077);

    public static ElementId FamilyWithoutText => Id(91729);
    public static ElementId NonEditableFamily => Id(12609);

    // A second schedule: renaming Schedule to its name fails, because view names must be unique.
    public static ElementId OtherSchedule => Id(217804);
#elif REVIT2026 || REVIT2027
    // Snowdon Towers Sample Architectural.rvt
    public static ElementId TextNote => Id(1357944);
    public static ElementId SingleSegmentDimension => Id(621230);
    public static ElementId MultiSegmentDimension => Id(855810);

    public static ElementId Schedule => Id(1224499);
    public static ElementId? ScheduleSheetInstance => Id(2289239);
    public static ElementId ScheduleSheet => ElementId.InvalidElementId;
    public static string[] ScheduleHeadings { get; } =
        ["Level", "Type Mark", "Description", "Count", "Comments"];

    public static ElementId Tag => Id(2167796);
    public static ElementId TaggedInstance => Id(792079);
    public static ElementId TaggedFamily => Id(2159935);
    public static int TaggedFamilyTextCount => 6;

    public static ElementId SameTypeInstanceA => Id(760268);
    public static ElementId SameTypeInstanceB => Id(785807);
    public static ElementId SharedType => Id(2162724);

    public static ElementId FamilyWithoutText => Id(1868529);
    public static ElementId NonEditableFamily => Id(20915);

    // A second schedule: renaming Schedule to its name fails, because view names must be unique.
    public static ElementId OtherSchedule => Id(510933);
#endif

#if REVIT2024_OR_GREATER
    private static ElementId Id(long value) => new(value);
#else
    private static ElementId Id(long value) => new((int)value);
#endif
}
