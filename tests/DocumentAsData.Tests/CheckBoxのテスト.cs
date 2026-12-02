using AwesomeAssertions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>チェックボックスの識別情報と、保存された状態・表示記号の読み書きを検証します。</summary>
public class CheckBoxのテスト
{
    /// <summary>未チェックのAgreementを持つ固定文書のパスです。</summary>
    static readonly string CheckBoxContentControlPath =
        Path.Combine("TestData", "チェックボックスのContent Control.docx");
    /// <summary>チェック済みの状態を読み取るための固定文書のパスです。</summary>
    static readonly string CheckedCheckBoxPath =
        Path.Combine("TestData", "チェック済みのチェックボックス.docx");
    /// <summary>チェックボックスの値をCustom XMLに連結した文書のパスです。</summary>
    static readonly string BoundCheckBoxPath =
        Path.Combine("TestData", "Custom XMLに連結されたチェックボックス.docx");

    /// <summary>列挙したチェックボックスが、開いた文書と同じインスタンスを参照することを確認します。</summary>
    [Fact]
    public void Documentプロパティはチェックボックスが属する文書を取得します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        document.CheckBoxes.Single().Document.Should().BeSameAs(document);
    }

    /// <summary>チェックボックスに付けたAgreementがTagとして読み取れることを確認します。</summary>
    [Fact]
    public void TagプロパティはチェックボックスのTagを取得します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        document.CheckBoxes.Single().Tag.Should().Be("Agreement");
    }

    /// <summary>文字列表現に種類名CheckBoxと、引用符で囲んだAgreementが含まれる書式を確認します。</summary>
    [Fact]
    public void ToStringは種類と引用符で囲んだTagを返します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);

        document.CheckBoxes.Single().ToString().Should().Be(
            "CheckBox { Tag = \"Agreement\" }");
    }

    /// <summary>未チェックの文書ではfalse、チェック済みの文書ではtrueを読み取ることを確認します。</summary>
    [Fact]
    public void IsCheckedプロパティはチェック状態を取得します()
    {
        var uncheckedFilePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        var checkedFilePath =
            TestDocument.CreateTemporaryCopy(CheckedCheckBoxPath);
        try
        {
            using var uncheckedDocument = Document.Open(uncheckedFilePath, true);
            using var checkedDocument = Document.Open(checkedFilePath, true);

            uncheckedDocument.CheckBoxes.Single().IsChecked.Should().BeFalse();
            checkedDocument.CheckBoxes.Single().IsChecked.Should().BeTrue();
        }
        finally
        {
            File.Delete(uncheckedFilePath);
            File.Delete(checkedFilePath);
        }
    }

    /// <summary>状態要素を持たない有効な文書を開き、チェックボックスがfalseを返すことを確認します。</summary>
    [Fact]
    public void チェック状態要素が省略されたチェックボックスは未チェックです()
    {
        // w14:checkbox内のw14:checkedを省略し、表示文字には未チェックの☐を保持しています。
        var filePath = Path.Combine("TestData", "チェック状態要素を省略したチェックボックス.docx");
        using (var source = WordprocessingDocument.Open(filePath, false))
        {
            new OpenXmlValidator(FileFormatVersions.Office2010)
                .Validate(source, TestCancellation.Token).Should().BeEmpty();
        }

        using var document = Document.Open(filePath, true);

        document.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    /// <summary>状態要素を省略した文書でも、チェック状態と表示記号を保存できることを確認します。</summary>
    [Fact]
    public void 状態要素のないチェックボックスをオンにして保存できます()
    {
        var filePath = Path.Combine("TestData", "チェック状態要素を省略したチェックボックス.docx");
        using var document = Document.Open(filePath, validate: true);
        using var output = new MemoryStream();

        document.CheckBoxes["Agreement"].IsChecked = true;
        document.SaveAs(output);

        output.Position = 0;
        using (var saved = Document.Open(output, validate: true))
        {
            saved.CheckBoxes["Agreement"].IsChecked.Should().BeTrue();
        }

        output.Position = 0;
        using var package = WordprocessingDocument.Open(output, false);
        new OpenXmlValidator(FileFormatVersions.Office2010)
            .Validate(package, TestCancellation.Token).Should().BeEmpty();
        package.RequiredDocument.Descendants<Wordprocessing.Text>().Single().Text.Should().Be("☒");
    }

    /// <summary>状態要素があり値だけを省略した有効な文書では、チェックボックスがtrueを返すことを確認します。</summary>
    [Fact]
    public void チェック状態要素の値属性が省略されたチェックボックスはチェック済みです()
    {
        // w14:checkedは存在し、w14:valだけを省略しています。表示文字はチェック済みの☒です。
        var filePath = Path.Combine("TestData", "チェック状態の値属性を省略したチェックボックス.docx");
        using (var source = WordprocessingDocument.Open(filePath, false))
        {
            new OpenXmlValidator(FileFormatVersions.Office2010)
                .Validate(source, TestCancellation.Token).Should().BeEmpty();
        }

        using var document = Document.Open(filePath, true);

        document.CheckBoxes["Agreement"].IsChecked.Should().BeTrue();
    }

    /// <summary>Custom XMLに連結されたチェックボックスを読み取るとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結されたチェックボックスの状態は読み取りません()
    {
        // w:sdtPrのw:dataBindingがCustom XMLを指すため、表示側の状態だけを信用しません。
        using var document = Document.Open(BoundCheckBoxPath, true);
        var tested = document.CheckBoxes["Agreement"];

        var action = () => _ = tested.IsChecked;

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>同じチェックボックスをオン、オフの順に切り替え、それぞれの状態を読み戻せることを確認します。</summary>
    [Fact]
    public void IsCheckedプロパティはチェック状態を設定します()
    {
        var filePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);
        var tested = document.CheckBoxes.Single();

        tested.IsChecked = true;
        tested.IsChecked.Should().BeTrue();

        tested.IsChecked = false;
        tested.IsChecked.Should().BeFalse();
    }

    /// <summary>チェック済み記号の値が省略されていても、オンにすると状態がtrueになり、保存先に既定の☒が残ることを確認します。</summary>
    [Fact]
    public void チェック済み表示記号の値属性が省略されていてもチェック状態と既定の表示文字を設定します()
    {
        // 既存の未チェック文書からw14:checkedStateのw14:valだけを省略した固定DOCXです。
        // CheckedStateの仕様ではvalは省略可能で、チェック済みの既定文字はU+2612です。
        // https://learn.microsoft.com/en-us/dotnet/api/documentformat.openxml.office2010.word.checkedstate
        var sourcePath = TestDocument.CreateTemporaryCopy(
            Path.Combine("TestData", "チェック済み表示記号の値属性を省略したチェックボックス.docx"));
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var source = WordprocessingDocument.Open(sourcePath, false))
            {
                new OpenXmlValidator(FileFormatVersions.Office2010)
                    .Validate(source, TestCancellation.Token).Should().BeEmpty();
            }

            using (var document = Document.Open(sourcePath, true))
            {
                document.CheckBoxes["Agreement"].IsChecked = true;

                document.CheckBoxes["Agreement"].IsChecked.Should().BeTrue();
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // 状態のw14:checkedと表示文字のw:tは別なので、保存後の文字も確認します。
            saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Single().Text.Should().Be("☒");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }

    /// <summary>チェックを外したときに、文書の指定または既定の未チェック記号を使うことを確認します。</summary>
    /// <param name="symbol">未チェック記号の指定方法。</param>
    /// <param name="expectedText">保存後に表示する未チェック記号。</param>
    [Theory]
    [InlineData("値を省略", "☐")]
    [InlineData("要素を省略", "☐")]
    [InlineData("明示", "□")]
    public void チェックを外すと未チェックの状態と表示記号を保存できます(string symbol, string expectedText)
    {
        using var input = CreateCheckedFixture(symbol);
        using var document = Document.Open(input, validate: true);
        using var output = new MemoryStream();

        document.CheckBoxes["Agreement"].IsChecked = false;
        document.SaveAs(output);

        output.Position = 0;
        using (var saved = Document.Open(output, validate: true))
        {
            saved.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
        }

        output.Position = 0;
        using var package = WordprocessingDocument.Open(output, false);
        package.RequiredDocument.Descendants<Wordprocessing.Text>().Single().Text.Should().Be(expectedText);
    }

    /// <summary>チェック済みの文書で、未チェック記号の指定を変更します。</summary>
    /// <param name="symbol">未チェック記号の指定方法。</param>
    /// <returns>先頭から読み込めるDOCXストリーム。</returns>
    static MemoryStream CreateCheckedFixture(string symbol)
    {
        using var input = TestDocument.CreateMemoryStream(CheckedCheckBoxPath);
        using (var package = WordprocessingDocument.Open(input, true))
        {
            var uncheckedState =
                package.RequiredDocument.Descendants<DocumentFormat.OpenXml.Office2010.Word.UncheckedState>().Single();
            switch (symbol)
            {
                case "値を省略":
                    uncheckedState.Val = null;
                    break;
                case "要素を省略":
                    uncheckedState.Remove();
                    break;
                case "明示":
                    uncheckedState.Val = "25A1";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(symbol));
            }
        }

        return new(input.ToArray());
    }

    /// <summary>Custom XMLに連結されたチェックボックスの状態を変更するとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void CustomXMLに連結されたチェックボックスの状態は書き込みません()
    {
        var filePath = TestDocument.CreateTemporaryCopy(BoundCheckBoxPath);
        using var temporaryFile = new TemporaryFile(filePath);
        using var document = Document.Open(filePath, true);
        var tested = document.CheckBoxes["Agreement"];

        var action = () => tested.IsChecked = true;

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>未チェックの項目をオンにして保存すると、表示文字が文書で指定された☒に変わることを確認します。</summary>
    [Fact]
    public void IsCheckedプロパティはチェック済みの表示文字を設定します()
    {
        var sourcePath =
            TestDocument.CreateTemporaryCopy(CheckBoxContentControlPath);
        var outputPath = TestDocument.CreateOutputPath();
        try
        {
            using (var document = Document.Open(sourcePath, true))
            {
                document.CheckBoxes.Single().IsChecked = true;
                document.SaveAs(outputPath);
            }

            using var saved = WordprocessingDocument.Open(outputPath, false);
            // Wordのチェック状態はw14:checked、表示文字はw:tに別々に保持されます。
            // この文書のw14:checkedStateに指定されたU+2612をw:tへ反映し、
            // Wordで開いたときにもチェック済みとして表示されることを確認します。
            saved.RequiredDocument
                .Descendants<Wordprocessing.Text>()
                .Single().Text.Should().Be("☒");
        }
        finally
        {
            File.Delete(sourcePath);
            File.Delete(outputPath);
        }
    }
}
