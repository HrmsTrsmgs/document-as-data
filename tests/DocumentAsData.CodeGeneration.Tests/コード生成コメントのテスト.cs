using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 生成型とそのメンバーに付く XML コメントの内容と、文書由来の名前を埋め込んだコメントの妥当性を検証します。
/// </summary>
public sealed class コード生成コメントのテスト
{
    /// <summary>
    /// 文書の基本構造から型やメンバーを生成するための固定テンプレート。
    /// </summary>
    const string BasicStructureDocumentFilePath =
        @"TestData\コード生成\BasicStructure.docx";
    /// <summary>
    /// 名前付きの差し込みフィールドを持つ固定テンプレート。
    /// </summary>
    const string MergeFieldsDocumentFilePath =
        @"TestData\コード生成\MERGEFIELD.docx";
    /// <summary>
    /// Tag で特定した文字列を読み書きする固定テンプレート。
    /// </summary>
    const string TextContentControlDocumentFilePath =
        @"TestData\コード生成\文字列ContentControl.docx";
    /// <summary>
    /// チェック状態を真偽値として取得できる固定テンプレート。
    /// </summary>
    const string CheckBoxDocumentFilePath =
        @"TestData\コード生成\チェック済みCheckBox.docx";
    /// <summary>
    /// 日付選択項目をオフセット付き日時として扱う固定テンプレート。
    /// </summary>
    const string DatePickerDocumentFilePath =
        @"TestData\コード生成\日付選択ContentControl.docx";

    /// <summary>
    /// Tag が R&amp;D のチェックボックスで、生成型のチェック状態を読め、コメントを解析すると元の Tag が得られることを確かめます。
    /// </summary>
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

    /// <summary>日付選択の元TagをXMLコメントと生成プロパティの両方で使えることを確かめます。</summary>
    [Fact]
    public void アンパサンドを含む日付選択のTagから正しいXMLコメントを生成します()
    {
        const string tag = "A&B";
        using var files = new TemporaryDocumentFiles();
        var filePath = files.NewFilePath();
        CopyDatePickerWithTag(filePath, tag);
        var sources =
            GeneratedCodeInspection.GenerateSources(
                filePath,
                options =>
                {
                    options.NameMappings[Path.GetFileNameWithoutExtension(filePath)] = "Dated";
                    options.NameMappings[tag] = "Delivery";
                });

        GetDiagnosticsWithDocumentationComments(sources).Should().BeEmpty();
        foreach (var type in new[] { "DatedDocument", "DatedData" })
        {
            sources.TypeDeclaration(type).PropertyDeclaration("Delivery").SummaryText()
                .Should().Be("DatePicker「A&B」の日時を取得または設定します。");
        }

        using var document =
            GeneratedCodeInspection.AssemblyFrom(sources).GeneratedType("DatedDocument")
                .InvokeStaticMethod<Document>("Open", filePath);
        dynamic documentAccessor = document;
        DateTimeOffset value = documentAccessor.Delivery;
        value.Should().Be(new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>固定の日付選択文書を、指定した日付欄のTagで複製します。</summary>
    /// <param name="filePath">複製先のDOCXパス。</param>
    /// <param name="tag">日付欄に設定するTag。</param>
    static void CopyDatePickerWithTag(string filePath, string tag)
    {
        File.Copy(DatePickerDocumentFilePath, filePath);
        using var package = WordprocessingDocument.Open(filePath, true);
        var body = package.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException();
        body.Descendants<Wordprocessing.Tag>().Single().Val = tag;
    }

    /// <summary>
    /// 文書名と Tag の双方に含まれるアンパサンドが XML を壊さず、宣言の説明に元の名前が残ることを確かめます。
    /// </summary>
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

    /// <summary>
    /// Tag が A&lt;B の文字列項目で、XML の診断が出ず、説明から元の Tag を読み取れることを確かめます。
    /// </summary>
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

    /// <summary>
    /// 文書型の説明が、型付きで扱う元の Word 文書を名前で示すことを確かめます。
    /// </summary>
    [Fact]
    public void Document型のコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureDocument")
            .SummaryText()
            .Should().Be("Word文書「BasicStructure」を型付きで表します。");
    }

    /// <summary>
    /// データ型の説明が、その型で保持する Word 文書の名前を示すことを確かめます。
    /// </summary>
    [Fact]
    public void Data型のコメントを生成します()
    {
        GeneratedCodeInspection
            .GenerateSources(BasicStructureDocumentFilePath)
            .TypeDeclaration("BasicStructureData")
            .SummaryText()
            .Should().Be("Word文書「BasicStructure」のデータを表します。");
    }

    /// <summary>
    /// ファイルパスを受け取る Open の説明で、型付きで開く対象を識別できることを確かめます。
    /// </summary>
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

    /// <summary>
    /// Stream を受け取る Open に、入力ストリーム上の文書を開く説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// Read の説明から、読み込みの単位が文書全体と分かることを確かめます。
    /// </summary>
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

    /// <summary>
    /// Replace の説明が、文書全体のデータを置き換える操作を示すことを確かめます。
    /// </summary>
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

    /// <summary>
    /// データ型の文字列プロパティの説明で、元の文字列項目を名前で識別できることを確かめます。
    /// </summary>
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

    /// <summary>
    /// データ型の真偽値プロパティに、対応するチェックボックスとチェック状態の説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// データ型の日時プロパティに、対応する日付選択項目と日時の説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// 文書型の文字列プロパティに、元の差し込みフィールド名と読み書きの説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// 文書型の文字列プロパティに、文字列 Content Control の Tag と読み書きの説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// 文書型の真偽値プロパティに、対象の Tag とチェック状態の読み書きの説明が付くことを確かめます。
    /// </summary>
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

    /// <summary>
    /// 文書型の日時プロパティに、対象の Tag と日時の読み書きの説明が付くことを確かめます。
    /// </summary>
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
    /// <param name="sources">XML コメントを含む生成ソースの一覧。</param>
    /// <returns>各ソースの構文解析で得た警告とエラー。</returns>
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
