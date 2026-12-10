using RevitTranslator.Revit.Core.Contracts;

namespace RevitTranslator.Revit.Core.Tests.Infrastructure;

public sealed class FakeTranslationProgressMonitor : ITranslationProgressMonitor
{
    public (int NonUpdated, int Updated, int UpdatedFamilies)? ModelUpdatedReport { get; private set; }

    public int? RolledBackEntitiesCount { get; private set; }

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

    public void OnModelUpdated(int nonUpdatedEntitiesCount, int updatedInModelCount, int updatedFamiliesCount, int rolledBackEntitiesCount)
    {
        ModelUpdatedReport = (nonUpdatedEntitiesCount, updatedInModelCount, updatedFamiliesCount);
        RolledBackEntitiesCount = rolledBackEntitiesCount;
    }

    public Task<bool> ShouldUpdateAfterCancellationAsync() => Task.FromResult(true);
}
