using System.Text.Json;
using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Enums;
using RevitTranslator.Revit.Core.Models;
using RevitTranslator.Revit.Core.Services;
using RevitTranslator.Revit.Core.Tests.Infrastructure;
using RevitTranslator.Revit.Core.Utils;

namespace RevitTranslator.Revit.Core.Tests;

/// <summary>
/// A family file (RFA) as the main document: its text can be addressed, unlike that of a family loaded in a project (#87).
/// </summary>
public sealed class FamilyFileTests : SampleModelTest
{
    private string? _folder;
    private Document? _familyFile;

    [After(Test)]
    public void DeleteFamilyFile()
    {
        CloseFamilyFile();
        if (_folder is null) return;

        Directory.Delete(_folder, true);
    }

    [Test]
    public async Task Text_IsFoundByItsSavedAddress_AfterFileIsReopened()
    {
        var path = SaveFamilyFile();
        var entities = RetrieveTexts(OpenFamilyFile(path)).AllEntities();
        var json = JsonSerializer.Serialize(entities.Select(entity => entity.Address));
        CloseFamilyFile();

        var reopenedFile = OpenFamilyFile(path);

        var addresses = JsonSerializer.Deserialize<List<TextAddress>>(json)!;
        var textAddresses = addresses.Where(address => address.Kind == TextKind.TextElement).ToList();
        await Assert.That(textAddresses.Count).IsEqualTo(SampleElements.TaggedFamilyTextCount);
        foreach (var address in textAddresses)
        {
            var textElement = reopenedFile.GetElement(address.ElementUniqueId) as TextElement;
            await Assert.That(textElement?.Text).IsEqualTo(address.SourceText);
        }
    }

    [Test]
    public async Task Update_TranslatesTheFile_AndAddressesStillPointAtTheText()
    {
        var path = SaveFamilyFile();
        var familyFile = OpenFamilyFile(path);
        var groups = RetrieveTexts(familyFile);
        var textEntities = groups.AllEntities().Where(entity => entity.Element is TextElement).ToList();
        foreach (var entity in textEntities)
        {
            entity.TranslatedText = FakeTranslation.Translate(entity.OriginalText);
        }

        var expectedTexts = textEntities.ToDictionary(entity => entity.Address!.ElementUniqueId, entity => entity.TranslatedText);

        new ModelUpdaterService(new FakeTranslationProgressMonitor(), new FakeRevitContextProvider(familyFile)).Update(groups);

        await Assert.That(textEntities.All(entity => entity.UpdatedInModel)).IsTrue();
        familyFile.Save();
        CloseFamilyFile();
        var reopenedFile = OpenFamilyFile(path);
        await Assert.That(expectedTexts.Count).IsEqualTo(SampleElements.TaggedFamilyTextCount);
        foreach (var expected in expectedTexts)
        {
            var textElement = reopenedFile.GetElement(expected.Key) as TextElement;
            await Assert.That(Normalize(textElement?.Text)).IsEqualTo(expected.Value);
        }
    }

    [Test]
    public async Task ProjectInformation_OfFamilyFile_IsEmpty()
    {
        var familyFile = OpenFamilyFile(SaveFamilyFile());

        var retriever = new ProjectParameterTextRetriever(familyFile);

        await Assert.That(retriever.ElementTranslationUnits.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Fingerprint_IsTheSameAfterFileIsReopened()
    {
        var path = SaveFamilyFile();
        var before = DocumentFingerprintFactory.Create(OpenFamilyFile(path));
        CloseFamilyFile();

        var after = DocumentFingerprintFactory.Create(OpenFamilyFile(path));

        await Assert.That(after).IsEqualTo(before);
        await Assert.That(JsonSerializer.Deserialize<DocumentFingerprint>(JsonSerializer.Serialize(before))).IsEqualTo(before);
        await Assert.That(before.Title).IsEqualTo(Path.GetFileNameWithoutExtension(path));
        await Assert.That(before.IsFamily).IsTrue();
        await Assert.That(before.FamilyCategoryId).IsNotNull();
#if REVIT2023
        await Assert.That(before.CreationGuid).IsNull();
#else
        await Assert.That(before.CreationGuid).IsNotNull();
#endif
    }

    [Test]
    public async Task Fingerprint_OfProject_IsNotAFamily()
    {
        var fingerprint = DocumentFingerprintFactory.Create(Document);

        await Assert.That(fingerprint.IsFamily).IsFalse();
        await Assert.That(fingerprint.FamilyCategoryId).IsNull();
    }

    private static List<DocumentTranslationEntityGroup> RetrieveTexts(Document familyFile)
    {
        var texts = new FilteredElementCollector(familyFile)
            .WhereElementIsNotElementType()
            .WherePasses(new ElementMulticlassFilter([typeof(TextElement)]))
            .ToArray();

        return new MultiElementTextRetriever(new FakeRevitContextProvider(familyFile)).CreateEntities(texts, true, out _);
    }

    /// <summary>
    /// Saves the sample family to a file of its own, the way a user would keep it in a library.
    /// </summary>
    private string SaveFamilyFile()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"RevitTranslatorTests_{Path.GetRandomFileName()}");
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "Sample family.rfa");

        var familyDocument = Document.EditFamily((Family)Document.GetElement(SampleElements.TaggedFamily));
        familyDocument.SaveAs(path);
        familyDocument.Close(false);

        return path;
    }

    private Document OpenFamilyFile(string path)
    {
        _familyFile = Application.OpenDocumentFile(path);
        return _familyFile;
    }

    private void CloseFamilyFile()
    {
        if (_familyFile is { IsValidObject: true })
        {
            _familyFile.Close(false);
        }

        _familyFile = null;
    }
}
