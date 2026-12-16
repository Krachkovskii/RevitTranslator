using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.ElementTextRetrievers;

public class FamilyTextRetriever : BaseElementTextRetriever
{
    // this list can be further extended
    private readonly List<Type> _usableTypesInFamily = [
        typeof(TextElement)
    ];

    private readonly Family _family;
    private readonly Document _familyDoc = null!;
    private readonly bool _isFamilyDocOpenedHere;

    public FamilyTextRetriever(Family family)
    {
        _family = family;
        if (!family.IsEditable) return;

        // EditFamily returns the family document if it is already open, e.g. in the editor:
        // only a document that this retriever opened may be closed again.
        var application = family.Document.Application;
        var openDocumentCount = application.Documents.Size;
        _familyDoc = TypeAndFamilyUtils.GetFamilyDocument(family);
        _isFamilyDocOpenedHere = application.Documents.Size > openDocumentCount;

        Process(family);
    }

    /// <summary>
    /// EntityGroup associated with this family document.
    /// </summary>
    public DocumentTranslationEntityGroup? EntityGroup { get; private set; }

    protected override sealed void Process(object Object)
    {
        if (Object is not Family) return;

        var elements = RetrieveFamilyElements();
        // family with no elements to process doesn't to be processed any further
        if (elements.Count == 0)
        {
            CloseFamilyDocIfOpenedHere();
            return;
        }

        EntityGroup = new DocumentTranslationEntityGroup(_familyDoc, _isFamilyDocOpenedHere);
        foreach (var element in elements)
        {
            ProcessFamilyElement(element);
        }

        AddUnitsToGroup();
    }

    private void CloseFamilyDocIfOpenedHere()
    {
        if (!_isFamilyDocOpenedHere) return;

        _familyDoc.Close(false);
    }

    private List<Element> RetrieveFamilyElements()
    {
        var collector = new FilteredElementCollector(_familyDoc);
        collector.WhereElementIsNotElementType();
        collector.WherePasses(new ElementMulticlassFilter(_usableTypesInFamily));

        return collector.ToList();
    }

    private void ProcessFamilyElement(Element element)
    {
        switch (element)
        {
            case TextElement note:
                using (var noteRetriever = new TextElementTextRetriever(note))
                {
                    foreach (var unit in noteRetriever.ElementTranslationUnits)
                    {
                        // The text element's address is relative to the family document: reach it from the project.
                        unit.Address = unit.Address?.InFamily(_family);
                        AddUnitToList(unit);
                    }
                }
                break;
        }
    }

    private void AddUnitsToGroup()
    {
        foreach (var unit in ElementTranslationUnits)
        {
            EntityGroup?.TranslationEntities.Add(unit);
        }
    }
}
