using DocumentFormat.OpenXml.Packaging;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

/// <summary>テストで指定したTagを持つ日付選択文書を用意します。</summary>
static class DatePickerTestDocument
{
    /// <summary>固定文書をコピーし、一つの日付欄のTagを置き換えます。</summary>
    /// <param name="templatePath">日付欄を一つ持つ固定文書。</param>
    /// <param name="filePath">コピー先のパス。</param>
    /// <param name="tag">文書に設定するTag。</param>
    internal static void CopyWithTag(string templatePath, string filePath, string tag)
    {
        File.Copy(templatePath, filePath);
        using var package = WordprocessingDocument.Open(filePath, true);
        var body = package.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException();
        body.Descendants<Wordprocessing.Tag>().Single().Val = tag;
    }
}
