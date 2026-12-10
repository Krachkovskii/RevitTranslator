using RevitTranslator.Revit.Abstractions.Contracts;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

public sealed class FakeRevitContextProvider(Document activeDocument) : IRevitContextProvider
{
    public Document ActiveDocument { get; } = activeDocument;
}
