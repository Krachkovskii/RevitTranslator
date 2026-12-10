using Autodesk.Revit.DB.Events;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

/// <summary>
/// Counts committed changes to one document while it is alive, e.g. to detect that a family was loaded into it.
/// </summary>
public sealed class ProjectChangeCounter : IDisposable
{
    private readonly Document _document;

    public ProjectChangeCounter(Document document)
    {
        _document = document;
        _document.Application.DocumentChanged += OnDocumentChanged;
    }

    public int Count { get; private set; }

    public void Dispose()
    {
        _document.Application.DocumentChanged -= OnDocumentChanged;
    }

    private void OnDocumentChanged(object? sender, DocumentChangedEventArgs args)
    {
        if (!args.GetDocument().Equals(_document)) return;

        Count++;
    }
}
