namespace RevitTranslator.Revit.Core.Utils;

/// <summary>
/// Compares elements by document and <see cref="ElementId"/>.
/// <see cref="Document.GetElement(ElementId)"/> returns a new wrapper object on every call,
/// and Revit elements compare by reference, so sets of elements need this comparer to stay unique.
/// A <see cref="ScheduleSheetInstance"/> is equal to its <see cref="ViewSchedule"/>.
/// </summary>
public sealed class ElementIdentityComparer : IEqualityComparer<Element>
{
    public static ElementIdentityComparer Instance { get; } = new();

    private ElementIdentityComparer()
    {
    }

    public bool Equals(Element? first, Element? second)
    {
        if (ReferenceEquals(first, second)) return true;
        if (first is null || second is null) return false;

        return GetIdentityId(first) == GetIdentityId(second)
               && first.Document.Equals(second.Document);
    }

    public int GetHashCode(Element element) => GetIdentityId(element).GetHashCode();

    /// <summary>
    /// Gets the id under which an element is considered unique within its document.
    /// A schedule placed on a sheet is identified by its schedule, so that the schedule
    /// is processed once, however many of its views or sheet instances are selected.
    /// </summary>
    private static ElementId GetIdentityId(Element element)
    {
        return element switch
        {
            ScheduleSheetInstance scheduleInstance => scheduleInstance.ScheduleId,
            _ => element.Id
        };
    }
}
