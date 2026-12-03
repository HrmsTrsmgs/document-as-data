using System.Reflection;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;
using static Marimo.DocumentAsData.CodeGeneration.Test.テスト補助.GeneratedCodeInspection;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 辞書で名前を変更しても生成型のプロパティと元の文書項目が読み書きで対応することを検証します。
/// </summary>
public sealed class コード生成名前設定のテスト
{
    /// <summary>
    /// 辞書で顧客名の生成プロパティ名を変更するための固定文書。
    /// </summary>
    const string CustomerDataDocumentFilePath =
        @"TestData\コード生成\customerData.docx";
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
    /// 繰り返し明細内の商品名を Read に割り当てても診断が出ず、そのプロパティから商品名を読めることを確かめます。
    /// </summary>
    [Fact]
    public void 明細データのプロパティ名にReadを使用できます()
    {
        static void Configure(CodeGenerationOptions options) => options.NameMappings["ItemName"] = "Read";

        DocumentWrapperGenerator.GenerateDiagnostics(@"TestData\コード生成\repeatingTemplate.docx", Configure)
            .Should().BeEmpty();

        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\repeatingTemplate.docx",
                "RepeatingTemplateDocument",
                configure: Configure);
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.Read as object).Should().Equal("商品A");
    }

    /// <summary>
    /// セクションと明細項目の両方を辞書で改名したとき、新しい各プロパティを経由して元の商品名を読めることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは繰り返しセクションと明細データのプロパティ名へ適用されます()
    {
        using var document = ArrangeForNameMappingsは繰り返しセクションと明細データのプロパティ名へ適用されます(sectionName: "Lines", itemName: "ProductName");

        IEnumerable<dynamic> items = document.Generated.Lines;

        items.Select(it => it.ProductName as object).Should().Equal("商品A");
    }

    /// <summary>セクションとその明細のプロパティに新しい名前を割り当てた文書を用意します。</summary>
    /// <param name="sectionName">繰り返しセクションに割り当てる生成名。</param>
    /// <param name="itemName">明細項目に割り当てる生成名。</param>
    /// <returns>指定の名前で繰り返し明細を取得できる文書。</returns>
    static Document ArrangeForNameMappingsは繰り返しセクションと明細データのプロパティ名へ適用されます(string sectionName, string itemName) =>
        ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingTemplate.docx",
            "RepeatingTemplateDocument",
            configure: options =>
            {
                options.NameMappings["Items"] = sectionName;
                options.NameMappings["ItemName"] = itemName;
            });

    /// <summary>
    /// 辞書で改名した明細プロパティを使って商品名を置き換え、元の Tag の値に反映されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した明細データのプロパティから元のTagへ書き込めます()
    {
        var (assembly, opened) =
            ArrangeForNameMappingsで変更した明細データのプロパティから元のTagへ書き込めます(
                options => options.NameMappings["ItemName"] = "ProductName");
        using var document = opened;

        assembly.GeneratedType("UseMappedRepeatingItems").InvokeStaticMethod<string[]>("Replace", document, "商品C")
            .Should().Equal("商品C");
    }

    /// <summary>型付き明細を置換する利用側コードと、テンプレートの生成コードをまとめてコンパイルします。</summary>
    /// <param name="configure">書き込み先の生成プロパティ名を設定する処理。</param>
    /// <returns>置換操作を含む生成アセンブリと、開いた型付き文書。</returns>
    static (Assembly Assembly, Document Document) ArrangeForNameMappingsで変更した明細データのプロパティから元のTagへ書き込めます(
        Action<CodeGenerationOptions> configure)
    {
        var assembly =
            GeneratedSourceCompiler.Compile(
                [
                    .. DocumentWrapperGenerator.GenerateSources(
                        @"TestData\コード生成\repeatingTemplate.docx",
                        configure),
                    """
                    using System.Linq;
                    namespace Generated;
                    public static class UseMappedRepeatingItems
                    {
                        public static string[] Replace(RepeatingTemplateDocument document, string productName)
                        {
                            document.Items.Replace([new() { ProductName = productName }]);
                            return document.ContentControls.Select(it => it.Text).ToArray();
                        }
                    }
                    """
                ]);
        var document =
            assembly.GeneratedType("RepeatingTemplateDocument")
                .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingTemplate.docx");
        return (assembly, document);
    }

    /// <summary>
    /// C# が識別子で無視する書式文字を含む Tag でも、文書データに元の文字列を読み込めることを確かめます。
    /// </summary>
    [Fact]
    public void 書式文字を含むTagから生成したDataプロパティへ文字列を読み込みます()
    {
        // TagはCustomer\u200CNameです。U+200Cは不可視の書式文字で、
        // C#ソースの識別子に含めてもコンパイル後の名前では無視されます。
        // 見た目や生成ソースだけでなく、Readから元のTagへ対応できることを確認します。
        const string filePath = @"TestData\コード生成\書式文字を含むTag.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "書式文字を含むTagDocument");

        dynamic tested = document.Generated.Read();

        (tested.CustomerName as object)
            .Should().BeOfType<string>()
            .Which.Should().Be("山田太郎");
    }

    /// <summary>
    /// Read が元の差し込みフィールドの文字列を、辞書で改名したデータプロパティに格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへMERGEFIELDの文字列を読み込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                CustomerDataDocumentFilePath,
                "CustomerDataDocument",
                configure: options => options.NameMappings["customerName"] = "ClientName");
        dynamic tested = document.Generated.Read();

        (tested.ClientName as object)
            .Should().BeOfType<string>()
            .Which.Should().Be("株式会社○○");
    }

    /// <summary>
    /// 改名したデータプロパティを Replace に渡すと、元名の差し込みフィールドへ書き戻ることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティからMERGEFIELDへ文字列を書き込みます()
    {
        using var generated = ArrangeForNameMappingsで変更した生成DataプロパティからMERGEFIELDへ文字列を書き込みます("customerName", "ClientName");
        generated.Data.ClientName = "変更後";

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.MergeFields["customerName"].Text.Should().Be("変更後");
    }

    /// <summary>顧客名を改名し、文書データの住所を元の値で用意します。</summary>
    /// <param name="originalName">文書内にある差し込みフィールド名。</param>
    /// <param name="generatedName">顧客名プロパティへ割り当てる生成名。</param>
    /// <returns>書き込み対象の文書と、既定の住所を設定したデータ。</returns>
    static GeneratedDocumentWithData ArrangeForNameMappingsで変更した生成DataプロパティからMERGEFIELDへ文字列を書き込みます(
        string originalName, string generatedName)
    {
        var generated = ArrangeGeneratedDocumentWithData(
            CustomerDataDocumentFilePath,
            "CustomerData",
            options => options.NameMappings[originalName] = generatedName);
        try
        {
            generated.Data.Address = "東京都";
            return generated;
        }
        catch
        {
            generated.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Read が元の文字列 Tag の値を、辞書で改名したデータプロパティに格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成Dataプロパティへ文字列ContentControlの文字列を読み込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath,
                "文字列ContentControlDocument",
                configure: options => options.NameMappings["CustomerName"] = "ClientName");
        dynamic tested = document.Generated.Read();

        (tested.ClientName as object)
            .Should().BeOfType<string>()
            .Which.Should().Be("山田太郎");
    }

    /// <summary>
    /// @ 付き Tag を辞書にそのまま指定しても、生成プロパティと文書データの双方から同じ値を読めることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsでアットマーク付きTagをそのまま指定しても文書全体のDataへ文字列を読み込みます()
    {
        const string filePath = @"TestData\コード生成\アットマーク付きTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "アットマーク付きTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["@CustomerName"] = "@CustomerName");
        (document.Generated.CustomerName as object).Should().Be("山田太郎");
        dynamic tested = document.Generated.Read();

        (tested.CustomerName as object)
            .Should().BeOfType<string>()
            .Which.Should().Be("山田太郎");
    }

    /// <summary>
    /// 改名したデータプロパティを Replace に渡すと、元の文字列 Tag の値が更新されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成Dataプロパティから文字列ContentControlへ文字列を書き込みます()
    {
        using var generated =
            ArrangeGeneratedDocumentWithData(TextContentControlDocumentFilePath, "文字列ContentControl",
                options => options.NameMappings["CustomerName"] = "ClientName");
        generated.Data.ClientName = "変更後";

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.ContentControls["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>
    /// Read がチェック済みの値を、辞書で改名したデータプロパティに bool として格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへCheckBoxのチェック状態を読み込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                CheckBoxDocumentFilePath,
                "チェック済みCheckBoxDocument",
                configure: options => options.NameMappings["Agreement"] = "Consent");
        dynamic tested = document.Generated.Read();

        (tested.Consent as object)
            .Should().BeOfType<bool>()
            .Which.Should().BeTrue();
    }

    /// <summary>
    /// 改名したデータプロパティからチェックを外すと、Replace が元の Tag のチェック状態を更新することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティからCheckBoxへチェック状態を書き込みます()
    {
        using var generated =
            ArrangeGeneratedDocumentWithData(CheckBoxDocumentFilePath, "チェック済みCheckBox",
                options => options.NameMappings["Agreement"] = "Consent");
        generated.Data.Consent = false;

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    /// <summary>
    /// Read が元の日付選択項目の値を、改名したデータプロパティに DateTimeOffset として格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへDatePickerの選択日時を読み込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                DatePickerDocumentFilePath,
                "日付選択ContentControlDocument",
                configure: options => options.NameMappings["DeliveryDate"] = "DueDate");
        dynamic tested = document.Generated.Read();

        (tested.DueDate as object)
            .Should().BeOfType<DateTimeOffset>()
            .Which.Should().Be(
                new DateTimeOffset(
                    2026,
                    9,
                    4,
                    0,
                    0,
                    0,
                    TimeSpan.Zero));
    }

    /// <summary>
    /// 改名したデータプロパティを Replace に渡すと、元の配送日に指定した日時とオフセットが書き戻ることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティからDatePickerへ選択日時を書き込みます()
    {
        var selectedDateTime = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));
        using var generated =
            ArrangeGeneratedDocumentWithData(DatePickerDocumentFilePath, "日付選択ContentControl",
                options => options.NameMappings["DeliveryDate"] = "DueDate");
        generated.Data.DueDate = selectedDateTime;

        generated.Document.Generated.Replace(generated.Data);

        var written = generated.Document.DatePickers["DeliveryDate"].SelectedDateTime;
        written.Should().Be(selectedDateTime);
        written.Offset.Should().Be(selectedDateTime.Offset);
    }
}
