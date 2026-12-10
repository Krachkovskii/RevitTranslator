namespace RevitTranslator.Revit.Core.Utils;

public static class TypeAndFamilyUtils
{
    /// <summary>
    /// Gets Family for this element, if available.
    /// </summary>
    /// <param name="element"></param>
    /// <returns>
    /// Family for this element, null if not available.
    /// </returns>
    private static Family? GetFamily(Element element)
    {
        if (element is not FamilyInstance instance) return null;
        // ReSharper disable once ConvertTypeCheckPatternToNullCheck
        if (instance.Symbol is not FamilySymbol symbol) return null;

        var family = symbol.Family;
        return family;
    }

    /// <summary>
    /// As per Revit API, this method gets an independent and modifiable copy of the Element's own document.
    /// Not to be confused with Family.Document property, which returns a document that hosts
    /// a family object, i.e. host document.
    /// </summary>
    /// <returns>
    /// Document that represents this family.
    /// </returns>
    public static Document GetFamilyDocument(Family family)
    {
        return family.Document.EditFamily(family);
    }

    /// <summary>
    /// Gets FamilyType for this element, if available.
    /// </summary>
    /// <param name="element"></param>
    /// <returns>
    /// ElementType for this element, null if not available.
    /// </returns>
    private static ElementType? GetElementType(Element element)
    {
        return element.Document.GetElement(element.GetTypeId()) as ElementType;
    }

    /// <summary>
    /// Loads modified family document back to host document
    /// </summary>
    /// <param name="familyDoc"></param>
    public static void LoadFamilyToActiveDocument(this Document familyDoc, Document hostDocument)
    {
        var loadOptions = new FamilyLoadOptions();
        familyDoc.LoadFamily(hostDocument, loadOptions);
    }

    public static HashSet<ElementType> GetUniqueTypes(this IEnumerable<Element> elements)
    {
        var set = new HashSet<ElementType>(ElementIdentityComparer.Instance);
        foreach (var element in elements)
        {
            var elementType = GetElementType(element);
            if (elementType is null) continue;

            set.Add(elementType);
        }

        return set;
    }

    public static HashSet<Family> GetUniqueFamilies(this IEnumerable<Element> elements)
    {
        var set = new HashSet<Family>(ElementIdentityComparer.Instance);

        foreach (var element in elements)
        {
            var family = GetFamily(element);
            if (family is null) continue;

            set.Add(family);
        }

        return set;
    }
}
