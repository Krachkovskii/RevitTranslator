using RevitTranslator.Revit.Core.Contracts;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

public sealed class FakeTranslationProgressMonitor : ITranslationProgressMonitor
{
    public (int NonUpdated, int Updated, int UpdatedFamilies)? ModelUpdatedReport { get; private set; }

    public void Initialize()
    {
    }

    public void OnTextRetrieved(int unitCount)
    {
    }

    public void OnEntitiesTranslated(int entityCount, int charCount)
    {
    }

    public void OnTranslationFinished(bool wasCancelled)
    {
    }

    public void OnModelUpdated(int nonUpdatedEntitiesCount, int updatedInModelCount, int updatedFamiliesCount)
    {
        ModelUpdatedReport = (nonUpdatedEntitiesCount, updatedInModelCount, updatedFamiliesCount);
    }

    public Task<bool> ShouldUpdateAfterCancellationAsync() => Task.FromResult(true);
}
