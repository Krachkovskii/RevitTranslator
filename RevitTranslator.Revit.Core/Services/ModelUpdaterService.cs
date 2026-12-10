using RevitTranslator.Revit.Abstractions.Contracts;
using RevitTranslator.Revit.Core.Contracts;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Extensions;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.Services;

public class ModelUpdaterService(ITranslationProgressMonitor progressMonitor, IRevitContextProvider contextProvider)
{
    private TranslationEntity _currentEntity = null!;

    public void Update(List<DocumentTranslationEntityGroup> documentGroups)
    {
        foreach (var group in documentGroups)
        {
            var isUpdated = UpdateDocument(group);
            if (!isUpdated || !group.Document.IsFamilyDocument) continue;

            group.Document.LoadFamilyToActiveDocument(contextProvider.ActiveDocument);
        }

        var allEntities = documentGroups
            .SelectMany(group => group.TranslationEntities)
            .ToList();

        var nonUpdatedEntitiesCount = allEntities.Count(entity => entity.IllegalCharacter.HasValue);
        var updatedInModelCount = allEntities.Count(entity => entity.UpdatedInModel);
        var rolledBackEntitiesCount = allEntities.Count(entity => entity.RollbackReason is not null);

        var updatedFamiliesCount = documentGroups
            .Count(group => group.Document.IsFamilyDocument
                && group.TranslationEntities.Any(entity => entity.UpdatedInModel));

        progressMonitor.OnModelUpdated(nonUpdatedEntitiesCount, updatedInModelCount, updatedFamiliesCount, rolledBackEntitiesCount);
    }

    /// <summary>
    /// Applies all entities of the group in one transaction.
    /// If any of them fails, the whole document is rolled back and none of its entities count as updated.
    /// </summary>
    /// <returns>True if the transaction was committed.</returns>
    private bool UpdateDocument(DocumentTranslationEntityGroup group)
    {
        var title = group.Document.IsFamilyDocument ? "Translate Family Document" : "Translate Document";
        using var transaction = new Transaction(group.Document, title);
        transaction.Start();

        try
        {
            foreach (var entity in group.TranslationEntities)
            {
                _currentEntity = entity;
                ProcessEntity();
            }

            var status = transaction.Commit();
            if (status == TransactionStatus.Committed) return true;

            MarkRolledBack(group, $"Revit did not commit the transaction (status: {status}).");
            return false;
        }
        catch (Exception exception)
        {
            if (transaction.GetStatus() == TransactionStatus.Started)
            {
                transaction.RollBack();
            }

            MarkRolledBack(group, exception.Message);
            return false;
        }
    }

    private static void MarkRolledBack(DocumentTranslationEntityGroup group, string reason)
    {
        var rolledBackEntities = group.TranslationEntities
            .Where(entity => entity.IsTranslated() && !entity.IllegalCharacter.HasValue);

        foreach (var entity in rolledBackEntities)
        {
            entity.UpdatedInModel = false;
            entity.RollbackReason = reason;
        }
    }

    private void ProcessEntity()
    {
        if (!_currentEntity.IsTranslated()) return;

        if (_currentEntity.NameHasIllegalCharacters())
        {
            _currentEntity.IllegalCharacter = _currentEntity.TranslatedText
                .FirstOrDefault(c => ValidationUtils.ForbiddenParameterSymbols.Contains(c));
            return;
        }

        switch (_currentEntity.Element)
        {
            case Parameter param:
                param.Set(_currentEntity.TranslatedText);
                break;

            case ScheduleField field:
                field.ColumnHeading = _currentEntity.TranslatedText;
                break;

            case TableSectionData tsd:
                tsd.SetCellText(_currentEntity.ScheduleCellCoordinates!.Row, _currentEntity.ScheduleCellCoordinates.Column, _currentEntity.TranslatedText);
                break;

            case TextElement textElement:
                textElement.Text = _currentEntity.TranslatedText;
                break;

            case Dimension dim:
                SetDimensionText(dim);
                break;

            case DimensionSegment dimSegment:
                SetDimensionSegmentText(dimSegment);
                break;

            case Element element:
                if (_currentEntity.TranslationDetails == TranslationDetails.ElementName)
                {
                    element.Name = _currentEntity.TranslatedText;
                }
                break;
        }

        _currentEntity.UpdatedInModel = true;
    }

    private void SetDimensionSegmentText(DimensionSegment dim)
    {
        switch (_currentEntity.TranslationDetails)
        {
            case TranslationDetails.DimensionAbove:
                dim.Above = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionBelow:
                dim.Below = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionPrefix:
                dim.Prefix = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionSuffix:
                dim.Suffix = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionOverride:
                dim.ValueOverride = _currentEntity.TranslatedText;
                break;
        }
    }

    private void SetDimensionText(Dimension dim)
    {
        switch (_currentEntity.TranslationDetails)
        {
            case TranslationDetails.DimensionAbove:
                dim.Above = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionBelow:
                dim.Below = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionPrefix:
                dim.Prefix = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionSuffix:
                dim.Suffix = _currentEntity.TranslatedText;
                break;

            case TranslationDetails.DimensionOverride:
                dim.ValueOverride = _currentEntity.TranslatedText;
                break;
        }
    }
}
