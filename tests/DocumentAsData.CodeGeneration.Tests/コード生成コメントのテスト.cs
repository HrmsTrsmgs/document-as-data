using FluentAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

public sealed class コード生成コメントのテスト
{
    const string BasicStructureDocumentFilePath =
        @"TestData\コード生成\BasicStructure.docx";
    const string MergeFieldsDocumentFilePath =
        @"TestData\コード生成\MERGEFIELD.docx";
    const string TextContentControlDocumentFilePath =
        @"TestData\コード生成\文字列ContentControl.docx";
    const string CheckBoxDocumentFilePath =
        @"TestData\コード生成\チェック済みCheckBox.docx";
    const string DatePickerDocumentFilePath =
        @"TestData\コード生成\日付選択ContentControl.docx";

    [Fact]
    public void アンパサンドを含むCheckBoxのTagから正しいXMLコメントを生成します()
    {
        // チェック済みCheckBoxの固定データを基に、TagをR&Dへ変更しています。
        var filePath = @"TestData\コード生成\AmpersandCheckBox.docx";
        var sources = GeneratedCodeInspection.GenerateSources(
            filePath,
            options => options.NameMappings["R&D"] = "Research");

        using var document = GeneratedCodeInspection.AssemblyFrom(sources)
            .GeneratedType("AmpersandCheckBoxDocument")
            .InvokeStaticMethod<Document>("Open", filePath);
        dynamic documentAccessor = document;
        bool isChecked = documentAccessor.Research;
        isChecked.Should().BeTrue();

        GetDiagnosticsWithDocumentationComments(sources).Should().BeEmpty();

        sources.TypeDeclaration("AmpersandCheckBoxDocument")
            .PropertyDeclaration("Research")
            .SummaryText().Should().Be("CheckBox「R&D」のチェック状態を取得または設定します。");
        sources.TypeDeclaration("AmpersandCheckBoxData")
            .PropertyDeclaration("Research")
            .SummaryText().Should().Be("CheckBox「R&D」のチェック状態を取得または設定します。");
    }

    [Fact]
    public void アンパサンドを含むDatePickerのTagから正しいXMLコメントを生成します()
    {
        var sources = GeneratedCodeInspection.GenerateSources(
            @"TestData\コード生成\DateCase.docx",
            options => options.NameMappings["A&B"] = "Date");

        GetDiagnosticsWithDocumentationComments(sources).Should().BeEmpty();

        sources.TypeDeclaration("DateCaseDocument")
            .PropertyDeclaration("Date")
            .SummaryText().Should().Be("DatePicker「A&B」の日時を取得または設定します。");
        sources.TypeDeclaration("DateCaseData")
            .PropertyDeclaration("Date")
            .SummaryText().Should().Be("DatePicker「A&B」の日時を取得または設定します。");
    }

    [Fact]
    public void 文書名とTagにアンパサンドを含んでも正しいXMLコメントを生成します()
    {
        // 文書名もTagもR&Dです。DOCX内のTagはXML上でR&amp;Dと保存しています。
        // C#の文字列に埋め込めても、XMLコメント内の&は別途エスケープが必要です。
        // 通常のコンパイル補助はコメント警告を検出しないため、ここでは明示的に診断します。
        var sources = GeneratedCodeInspection.GenerateSources(
            @"TestData\コード生成\R&D.docx",
            options => options.NameMappings["R&D"] = "Research");

        GetDiagnosticsWithDocumentationComments(sources).Should().BeEmpty();

        sources.TypeDeclaration("ResearchDocument")
            .SummaryText().Should().Be("Word文書「R&D」を型付きで表します。");
        sources.TypeDeclaration("ResearchDocument")
            .PropertyDeclaration("Research")
            .SummaryText().Should().Be("文字列Content Control「R&D」の文字列を取得または設定します。");
    }

    [Fact]
    public void 小なり記号を含む文字列ContentControlのTagから正しいXMLコメントを生成します()
    {
        // R&D.docxを基に、TagをA<Bへ変更しています。
        var sources = GeneratedCodeInspection.GenerateSources(
            @"TestData\コード生成\LessThanTag.docx",
            options => options.NameMappings["A<B"] = "Comparison");

        GetDiagnosticsWithDocumentationComments(sources).Should().BeEmpty();

        sources.TypeDeclaration("LessThanTagDocument")
            .PropertyDeclaration("Comparison")
            .SummaryText().Should().Be("文字列Content Control「A<B」の文字列を取得または設定します。");
        sources.TypeDeclaration("LessThanTagData")
            .PropertyDeclaration("Comparison")
            .SummaryText().Should().Be("文書項目「A<B」の文字列を取得または設定します。");
    }

    [Fact]
    public void Document型のコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .SummaryText()
            .Should().Be("Word文書「BasicStructure」を型付きで表します。");
    }

    [Fact]
    public void Data型のコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureData")
            .SummaryText()
            .Should().Be("Word文書「BasicStructure」のデータを表します。");
    }

    [Fact]
    public void ファイルパスから開くOpenメソッドのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .MethodDeclaration("Open", "string")
            .SummaryText()
            .Should().Be("指定したファイルパスのWord文書を型付きで開きます。");
    }

    [Fact]
    public void Streamから開くOpenメソッドのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .MethodDeclaration("Open", "Stream")
            .SummaryText()
            .Should().Be("指定したStream上のWord文書を型付きで開きます。");
    }

    [Fact]
    public void Readメソッドのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .MethodDeclaration("Read")
            .SummaryText()
            .Should().Be("Word文書全体のデータを読み込みます。");
    }

    [Fact]
    public void Replaceメソッドのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .MethodDeclaration("Replace", "global::Generated.BasicStructureData")
            .SummaryText()
            .Should().Be("Word文書全体のデータを置換します。");
    }

    [Fact]
    public void Data型の文字列プロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(MergeFieldsDocumentFilePath)
            .TypeDeclaration("MergefieldData")
            .PropertyDeclaration("CustomerName")
            .SummaryText()
            .Should().Be(
                "文書項目「CustomerName」の文字列を取得または設定します。");
    }

    [Fact]
    public void Data型のCheckBoxプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(CheckBoxDocumentFilePath)
            .TypeDeclaration("チェック済みCheckBoxData")
            .PropertyDeclaration("Agreement")
            .SummaryText()
            .Should().Be(
                "CheckBox「Agreement」のチェック状態を取得または設定します。");
    }

    [Fact]
    public void Data型のDatePickerプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(DatePickerDocumentFilePath)
            .TypeDeclaration("日付選択ContentControlData")
            .PropertyDeclaration("DeliveryDate")
            .SummaryText()
            .Should().Be(
                "DatePicker「DeliveryDate」の日時を取得または設定します。");
    }

    [Fact]
    public void MERGEFIELDプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(MergeFieldsDocumentFilePath)
            .TypeDeclaration("MergefieldDocument")
            .PropertyDeclaration("CustomerName")
            .SummaryText()
            .Should().Be(
                "MERGEFIELD「CustomerName」の文字列を取得または設定します。");
    }

    [Fact]
    public void 文字列ContentControlプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(TextContentControlDocumentFilePath)
            .TypeDeclaration("文字列ContentControlDocument")
            .PropertyDeclaration("CustomerName")
            .SummaryText()
            .Should().Be(
                "文字列Content Control「CustomerName」の文字列を取得または設定します。");
    }

    [Fact]
    public void CheckBoxプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(CheckBoxDocumentFilePath)
            .TypeDeclaration("チェック済みCheckBoxDocument")
            .PropertyDeclaration("Agreement")
            .SummaryText()
            .Should().Be(
                "CheckBox「Agreement」のチェック状態を取得または設定します。");
    }

    [Fact]
    public void DatePickerプロパティのコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(DatePickerDocumentFilePath)
            .TypeDeclaration("日付選択ContentControlDocument")
            .PropertyDeclaration("DeliveryDate")
            .SummaryText()
            .Should().Be(
                "DatePicker「DeliveryDate」の日時を取得または設定します。");
    }

    /// <summary>
    /// XMLドキュメントコメントの診断を有効にして、生成ソースの警告とエラーを取得します。
    /// </summary>
    static IEnumerable<Diagnostic> GetDiagnosticsWithDocumentationComments(IEnumerable<string> sources) =>
        from source in sources
        from diagnostic in
            CSharpSyntaxTree.ParseText(
                source,
                new CSharpParseOptions(documentationMode: DocumentationMode.Diagnose))
                .GetDiagnostics()
        where diagnostic.Severity is DiagnosticSeverity.Warning or DiagnosticSeverity.Error
        select diagnostic;
}
