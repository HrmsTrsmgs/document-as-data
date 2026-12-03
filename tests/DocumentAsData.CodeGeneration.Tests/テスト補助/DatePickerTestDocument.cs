using DocumentFormat.OpenXml.Packaging;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

/// <summary>テストで指定したTagを持つ日付選択文書を用意します。</summary>
static class DatePickerTestDocument
{
    /// <summary>固定文書をコピーし、一つの日付欄のTagを置き換えます。</summary>
    /// <param name="templatePath">日付欄を一つ持つ固定文書。</param>
    /// <param name="files">一時文書を保持する所有者。</param>
    /// <param name="tag">文書に設定するTag。</param>
    /// <returns>指定した Tag を持つ一時文書のパス。</returns>
    internal static string ArrangeWithTag(string templatePath, TemporaryDocumentFiles files, string tag)
    {
        var filePath = files.NewFilePath();
        File.Copy(templatePath, filePath);
        using var package = WordprocessingDocument.Open(filePath, true);
        var body = package.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException();
        body.Descendants<Wordprocessing.Tag>().Single().Val = tag;
        return filePath;
    }
}
