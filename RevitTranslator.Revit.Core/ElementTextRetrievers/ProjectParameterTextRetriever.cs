using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.ElementTextRetrievers;

public class ProjectParameterTextRetriever : BaseElementTextRetriever
{
    private readonly Document _document;

    public ProjectParameterTextRetriever(Document document)
    {
        _document = document;
        Process(document);
    }

    protected override sealed void Process(object Object)
    {
        if (Object is not Document document) return;
        // Family documents have no project information.
        if (document.IsFamilyDocument) return;

        var projectInfo = document.ProjectInformation;

        ProcessProjectInfoProperty(projectInfo.Address, TranslationDetails.ProjectInfoAddress);
        ProcessProjectInfoProperty(projectInfo.Author, TranslationDetails.ProjectInfoAuthor);
        ProcessProjectInfoProperty(projectInfo.BuildingName, TranslationDetails.ProjectInfoBuildingName);
        ProcessProjectInfoProperty(projectInfo.ClientName, TranslationDetails.ProjectInfoClientName);
        ProcessProjectInfoProperty(projectInfo.IssueDate, TranslationDetails.ProjectInfoIssueDate);
        ProcessProjectInfoProperty(projectInfo.Name, TranslationDetails.ProjectInfoName);
        ProcessProjectInfoProperty(projectInfo.Number, TranslationDetails.ProjectInfoNumber);
        ProcessProjectInfoProperty(projectInfo.OrganizationDescription, TranslationDetails.ProjectInfoOrganizationDescription);
        ProcessProjectInfoProperty(projectInfo.OrganizationName, TranslationDetails.ProjectInfoOrganizationName);
        ProcessProjectInfoProperty(projectInfo.Status, TranslationDetails.ProjectInfoStatus);
    }

    private void ProcessProjectInfoProperty(string propertyText, TranslationDetails details)
    {
        if (!propertyText.HasText()) return;

        var unit = new TranslationEntity
        {
            Element = _document,
            OriginalText = propertyText,
            TranslationDetails = details,
            Address = TextAddressFactory.ForProjectInformation(_document, details, propertyText),
        };

        AddUnitToList(unit);
    }
}
