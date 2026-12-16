using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.ElementTextRetrievers;

public class DimensionTextRetriever : BaseElementTextRetriever
{
    private readonly Dimension _dimension;
    private readonly bool _isSingleSegment;

    public DimensionTextRetriever(Dimension dimension)
    {
        _dimension = dimension;
        _isSingleSegment = _dimension.HasOneSegment();
        Process(dimension);
    }

    protected override sealed void Process(object Object)
    {
        if (Object is not Dimension dim) return;

        if (_isSingleSegment)
        {
            ProcessDimension(dim, null);
        }
        else
        {
            var segments = _dimension.Segments;
            for (var segmentIndex = 0; segmentIndex < segments.Size; segmentIndex++)
            {
                ProcessDimension(segments.get_Item(segmentIndex), segmentIndex);
            }
        }
    }

    private void ProcessDimension(object dimensionObject, int? segmentIndex)
    {
        ProcessDimensionOverride(dimensionObject, segmentIndex, TranslationDetails.DimensionAbove);
        ProcessDimensionOverride(dimensionObject, segmentIndex, TranslationDetails.DimensionBelow);
        ProcessDimensionOverride(dimensionObject, segmentIndex, TranslationDetails.DimensionPrefix);
        ProcessDimensionOverride(dimensionObject, segmentIndex, TranslationDetails.DimensionSuffix);
        ProcessDimensionOverride(dimensionObject, segmentIndex, TranslationDetails.DimensionOverride);
    }

    private void ProcessDimensionOverride(object dimensionObject, int? segmentIndex, TranslationDetails details)
    {
        var value = ExtractDimensionText(dimensionObject, details);
        if (!value.HasText()) return;

        var unit = new TranslationEntity();

        if (_isSingleSegment)
        {
            unit.Element = _dimension;
        }
        else
        {
            var dim = (DimensionSegment)dimensionObject;
            unit.Element = dim;
            unit.ParentElementId = _dimension.Id;
        }

        unit.ElementId = _dimension.Id;
        unit.Document = _dimension.Document;
        unit.OriginalText = value;
        unit.TranslationDetails = details;
        unit.Address = TextAddressFactory.ForDimension(_dimension, segmentIndex, details, value);

        AddUnitToList(unit);
    }

    private string ExtractDimensionText(object dimension, TranslationDetails details)
    {
        string value;
        object dimensionObject;

        if (_isSingleSegment)
        {
            dimensionObject = (Dimension)dimension;

            value = details switch
            {
                TranslationDetails.DimensionAbove => ((Dimension)dimensionObject).Above,
                TranslationDetails.DimensionBelow => ((Dimension)dimensionObject).Below,
                TranslationDetails.DimensionPrefix => ((Dimension)dimensionObject).Prefix,
                TranslationDetails.DimensionSuffix => ((Dimension)dimensionObject).Suffix,
                TranslationDetails.DimensionOverride => ((Dimension)dimensionObject).ValueOverride,
                _ => string.Empty
            };
        }
        else
        {
            dimensionObject = (DimensionSegment)dimension;

            value = details switch
            {
                TranslationDetails.DimensionAbove => ((DimensionSegment)dimensionObject).Above,
                TranslationDetails.DimensionBelow => ((DimensionSegment)dimensionObject).Below,
                TranslationDetails.DimensionPrefix => ((DimensionSegment)dimensionObject).Prefix,
                TranslationDetails.DimensionSuffix => ((DimensionSegment)dimensionObject).Suffix,
                TranslationDetails.DimensionOverride => ((DimensionSegment)dimensionObject).ValueOverride,
                _ => string.Empty
            };
        }

        return value;
    }

    protected override void AddUnitToList(TranslationEntity entity)
    {
        if (entity.Element is DimensionSegment)
        {
            entity.ParentElementId = _dimension.Id;
        }

        base.AddUnitToList(entity);
    }
}
