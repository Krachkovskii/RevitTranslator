namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

/// <summary>
/// The out-of-the-box sample model used for the Revit version the tests are built for.
/// </summary>
public static class SampleModel
{
#if REVIT2023
    private const string FileName = "rac_advanced_sample_project.rvt";
    private const string Version = "2023";
#elif REVIT2026
    private const string FileName = "Snowdon Towers Sample Architectural.rvt";
    private const string Version = "2026";
#elif REVIT2027
    private const string FileName = "Snowdon Towers Sample Architectural.rvt";
    private const string Version = "2027";
#else
#error Revit tests are only configured for Revit 2023, 2026 and 2027.
#endif

    public static string Path { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        "Autodesk",
        $"Revit {Version}",
        "Samples",
        FileName);
}
