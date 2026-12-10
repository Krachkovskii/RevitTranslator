using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Services;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

/// <summary>
/// Opens a fresh copy of the sample model for every test and closes it, together with any
/// family document the test opened, afterwards. The installed sample is never opened.
/// </summary>
public abstract class SampleModelTest : RevitApiTest
{
    // Keep Revit types out of anything TUnit inspects before Revit is injected into the process:
    // e.g. a generic helper constrained to Element made injection fail with "Attempted to write protected memory".
    private string? _modelCopyPath;
    private HashSet<string>? _documentsOpenBeforeTest;
    private Document? _document;

    protected Document Document => _document ?? throw new InvalidOperationException("The model copy is not open.");

    [Before(Test)]
    public void OpenModelCopy()
    {
        if (!File.Exists(SampleModel.Path))
        {
            throw new FileNotFoundException("Sample model not found. Install the Revit sample models.", SampleModel.Path);
        }

        _documentsOpenBeforeTest = GetOpenDocumentKeys();

        _modelCopyPath = Path.Combine(Path.GetTempPath(), $"RevitTranslatorTests_{Path.GetRandomFileName()}.rvt");
        File.Copy(SampleModel.Path, _modelCopyPath);
        File.SetAttributes(_modelCopyPath, FileAttributes.Normal);

        _document = Application.OpenDocumentFile(_modelCopyPath);
    }

    [After(Test)]
    public void CloseModelCopy()
    {
        var familyDocuments = Application.Documents
            .Cast<Document>()
            .Where(document => document.IsFamilyDocument)
            .Where(document => _documentsOpenBeforeTest?.Contains(GetDocumentKey(document)) != true)
            .ToList();

        foreach (var familyDocument in familyDocuments)
        {
            familyDocument.Close(false);
        }

        _document?.Close(false);
        _document = null;

        if (_modelCopyPath is null || !File.Exists(_modelCopyPath)) return;

        File.Delete(_modelCopyPath);
    }

    /// <summary>
    /// Applies test setup changes to the model copy in a committed transaction.
    /// </summary>

    protected void Modify(Action change)
    {
        using var transaction = new Transaction(Document, "Seed test data");
        transaction.Start();
        change();
        transaction.Commit();
    }

    protected ScheduleSheetInstance GetScheduleSheetInstance()
    {
        if (SampleElements.ScheduleSheetInstance is { } instanceId)
        {
            return (ScheduleSheetInstance)Document.GetElement(instanceId);
        }

        ScheduleSheetInstance placedInstance = null!;
        Modify(() => placedInstance = ScheduleSheetInstance.Create(
            Document, SampleElements.ScheduleSheet, SampleElements.Schedule, XYZ.Zero));

        return placedInstance;
    }

    protected List<DocumentTranslationEntityGroup> RetrieveAll(params Element[] elements)
    {
        var retriever = new MultiElementTextRetriever(new FakeRevitContextProvider(Document));
        return retriever.CreateEntities(elements, false, out _);
    }

    protected DocumentTranslationEntityGroup ProjectGroup(IEnumerable<TranslationEntity> entities)
    {
        var group = new DocumentTranslationEntityGroup(Document);
        group.TranslationEntities.AddRange(entities);
        return group;
    }

    protected FakeTranslationProgressMonitor UpdateModel(params DocumentTranslationEntityGroup[] groups)
    {
        var monitor = new FakeTranslationProgressMonitor();
        var updater = new ModelUpdaterService(monitor, new FakeRevitContextProvider(Document));
        updater.Update(groups.ToList());
        return monitor;
    }

    protected List<string> ReadFamilyTexts(Family family)
    {
        var familyDocument = Document.EditFamily(family);
        return new FilteredElementCollector(familyDocument)
            .WhereElementIsNotElementType()
            .WherePasses(new ElementMulticlassFilter([typeof(TextElement)]))
            .Cast<TextElement>()
            .Select(textElement => Normalize(textElement.Text))
            .ToList();
    }

    /// <summary>
    /// Revit appends a carriage return to text note text; compare trimmed values.
    /// </summary>

    protected static string Normalize(string? text) => text?.Trim() ?? string.Empty;

    private HashSet<string> GetOpenDocumentKeys()
    {
        return Application.Documents
            .Cast<Document>()
            .Select(GetDocumentKey)
            .ToHashSet();
    }

    private static string GetDocumentKey(Document document) => $"{document.Title}|{document.PathName}";
}
