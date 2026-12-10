using RevitTranslator.Revit.Core.ElementTextRetrievers;
using RevitTranslator.Revit.Core.Tests.Infrastructure;

namespace RevitTranslator.Revit.Core.Tests;

public sealed class SampleModelSafetyTests : SampleModelTest
{
    [Test]
    public async Task UpdateAndSave_ModelCopy_InstalledSampleIsUntouched()
    {
        var installedSample = new FileInfo(SampleModel.Path);
        var lengthBefore = installedSample.Length;
        var lastWriteBefore = installedSample.LastWriteTimeUtc;
        var note = (TextNote)Document.GetElement(SampleElements.TextNote);
        var group = ProjectGroup(new TextElementTextRetriever(note).ElementTranslationUnits);
        FakeTranslation.TranslateAll([group]);

        UpdateModel(group);
        Document.Save();

        installedSample.Refresh();
        using (Assert.Multiple())
        {
            await Assert.That(Document.PathName).IsNotEqualTo(SampleModel.Path);
            await Assert.That(installedSample.Length).IsEqualTo(lengthBefore);
            await Assert.That(installedSample.LastWriteTimeUtc).IsEqualTo(lastWriteBefore);
        }
    }
}
