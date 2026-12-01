using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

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
    /// 文書名と文書内の項目に同じ元名を使う固定文書。
    /// </summary>
    const string SharedNameDocumentFilePath =
        @"TestData\コード生成\顧客.docx";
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
        GeneratedCodeInspection.GenerateDiagnostics(
                @"TestData\コード生成\repeatingTemplate.docx",
                options => options.NameMappings["ItemName"] = "Read")
            .Should().BeEmpty();

        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(
                @"TestData\コード生成\repeatingTemplate.docx",
                options => options.NameMappings["ItemName"] = "Read"))
            .GeneratedType("RepeatingTemplateDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingTemplate.docx");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.Read as object).Should().Equal("商品A");
    }

    /// <summary>
    /// セクションと明細項目の両方を辞書で改名したとき、新しい各プロパティを経由して元の商品名を読めることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは繰り返しセクションと明細データのプロパティ名へ適用されます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(
                @"TestData\コード生成\repeatingTemplate.docx",
                options =>
                {
                    options.NameMappings["Items"] = "Lines";
                    options.NameMappings["ItemName"] = "ProductName";
                }))
            .GeneratedType("RepeatingTemplateDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingTemplate.docx");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Lines;

        items.Select(it => it.ProductName as object).Should().Equal("商品A");
    }

    /// <summary>
    /// 辞書で改名した明細プロパティを使って商品名を置き換え、元の Tag の値に反映されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した明細データのプロパティから元のTagへ書き込めます()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            [
                .. GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\repeatingTemplate.docx",
                    options => options.NameMappings["ItemName"] = "ProductName"),
                """
                using System.Linq;
                namespace Generated;
                public static class UseMappedRepeatingItems
                {
                    public static string[] Replace(RepeatingTemplateDocument document)
                    {
                        document.Items.Replace([new() { ProductName = "商品C" }]);
                        return document.ContentControls.Select(it => it.Text).ToArray();
                    }
                }
                """
            ]);
        using var document = assembly.GeneratedType("RepeatingTemplateDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingTemplate.docx");

        assembly.GeneratedType("UseMappedRepeatingItems").InvokeStaticMethod<string[]>("Replace", document)
            .Should().Equal("商品C");
    }

    /// <summary>
    /// 同じ明細で重複する名前があると、生成時に ItemName のエラーとして報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成時に同じ明細内で重複した名前は診断します()
    {
        GeneratedCodeInspection.GenerateDiagnostics(@"TestData\コード生成\repeatingDuplicateItem.docx")
            .Should().Contain(it => it.IsError && it.GeneratedName == "ItemName");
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
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(filePath))
            .GeneratedType("書式文字を含むTagDocument")
            .InvokeStaticMethod<Document>("Open", filePath);
        dynamic documentAccessor = document;

        dynamic tested = documentAccessor.Read();

        (tested.CustomerName as object)
            .Should().BeOfType<string>()
            .Which.Should().Be("山田太郎");
    }

    /// <summary>
    /// 元名から自動変換される名前より、辞書に指定した生成名が優先されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは自動名前変換より優先されます()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CustomerDataDocumentFilePath,
                    options =>
                        options.NameMappings["customerName"] = "ClientName"))
            .GeneratedType("CustomerDataDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 名前変換辞書をまとめて代入しても、指定した名前のプロパティが生成されることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは辞書を代入して設定できます()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CustomerDataDocumentFilePath,
                    options =>
                        options.NameMappings = new()
                        {
                            ["customerName"] = "ClientName"
                        }))
            .GeneratedType("CustomerDataDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 同じ辞書キーを文書名と項目名に使うと、種類を指定せず両方の生成名を変更できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは対象種類を指定せず同じ元名へ適用されます()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(
                SharedNameDocumentFilePath,
                options => options.NameMappings["顧客"] = "Customer"));

        var generatedType = assembly.GeneratedType("CustomerDocument");

        generatedType.GetProperty("Customer").Should().NotBeNull();
    }

    /// <summary>
    /// 文字列 Content Control の Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsは文字列ContentControlのTagへ適用されます()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath,
                    options =>
                        options.NameMappings["CustomerName"] = "ClientName"))
            .GeneratedType("文字列ContentControlDocument")
            .GetProperty("ClientName")
            .Should().NotBeNull();
    }

    /// <summary>
    /// チェックボックスの Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsはCheckBoxのTagへ適用されます()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath,
                    options =>
                        options.NameMappings["Agreement"] = "Consent"))
            .GeneratedType("チェック済みCheckBoxDocument")
            .GetProperty("Consent")
            .Should().NotBeNull();
    }

    /// <summary>
    /// 日付選択項目の Tag に辞書を適用して、指定したプロパティ名で公開できることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsはDatePickerのTagへ適用されます()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath,
                    options =>
                        options.NameMappings["DeliveryDate"] = "DueDate"))
            .GeneratedType("日付選択ContentControlDocument")
            .GetProperty("DueDate")
            .Should().NotBeNull();
    }

    /// <summary>
    /// Read が元の差し込みフィールドの文字列を、辞書で改名したデータプロパティに格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへMERGEFIELDの文字列を読み込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CustomerDataDocumentFilePath,
                    options =>
                        options.NameMappings["customerName"] = "ClientName"))
            .GeneratedType("CustomerDataDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                CustomerDataDocumentFilePath);
        dynamic documentAccessor = document;
        dynamic tested = documentAccessor.Read();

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
        using var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CustomerDataDocumentFilePath,
                    options =>
                        options.NameMappings["customerName"] = "ClientName"))
            .GeneratedType("CustomerDataDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                CustomerDataDocumentFilePath);
        dynamic documentAccessor = tested;
        dynamic data = documentAccessor.Read();
        data.ClientName = "変更後";

        documentAccessor.Replace(data);

        tested.MergeFields["customerName"].Text.Should().Be("変更後");
    }

    /// <summary>
    /// Read が元の文字列 Tag の値を、辞書で改名したデータプロパティに格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成Dataプロパティへ文字列ContentControlの文字列を読み込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath,
                    options =>
                        options.NameMappings["CustomerName"] = "ClientName"))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                TextContentControlDocumentFilePath);
        dynamic documentAccessor = document;
        dynamic tested = documentAccessor.Read();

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
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["@CustomerName"] = "@CustomerName"))
            .GeneratedType("アットマーク付きTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);
        dynamic documentAccessor = document;
        (documentAccessor.CustomerName as object).Should().Be("山田太郎");
        dynamic tested = documentAccessor.Read();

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
        using var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath,
                    options =>
                        options.NameMappings["CustomerName"] = "ClientName"))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                TextContentControlDocumentFilePath);
        dynamic documentAccessor = tested;
        dynamic data = documentAccessor.Read();
        data.ClientName = "変更後";

        documentAccessor.Replace(data);

        tested.ContentControls["CustomerName"].Text.Should().Be("変更後");
    }

    /// <summary>
    /// Read がチェック済みの値を、辞書で改名したデータプロパティに bool として格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへCheckBoxのチェック状態を読み込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath,
                    options =>
                        options.NameMappings["Agreement"] = "Consent"))
            .GeneratedType("チェック済みCheckBoxDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                CheckBoxDocumentFilePath);
        dynamic documentAccessor = document;
        dynamic tested = documentAccessor.Read();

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
        using var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath,
                    options =>
                        options.NameMappings["Agreement"] = "Consent"))
            .GeneratedType("チェック済みCheckBoxDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                CheckBoxDocumentFilePath);
        dynamic documentAccessor = tested;
        dynamic data = documentAccessor.Read();
        data.Consent = false;

        documentAccessor.Replace(data);

        tested.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    /// <summary>
    /// Read が元の日付選択項目の値を、改名したデータプロパティに DateTimeOffset として格納することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで変更した生成DataプロパティへDatePickerの選択日時を読み込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath,
                    options =>
                        options.NameMappings["DeliveryDate"] = "DueDate"))
            .GeneratedType("日付選択ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                DatePickerDocumentFilePath);
        dynamic documentAccessor = document;
        dynamic tested = documentAccessor.Read();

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
        var selectedDateTime = new DateTimeOffset(
            2026,
            12,
            31,
            0,
            0,
            0,
            TimeSpan.FromHours(9));
        using var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath,
                    options =>
                        options.NameMappings["DeliveryDate"] = "DueDate"))
            .GeneratedType("日付選択ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                DatePickerDocumentFilePath);
        dynamic documentAccessor = tested;
        dynamic data = documentAccessor.Read();
        data.DueDate = selectedDateTime;

        documentAccessor.Replace(data);

        var written = tested.DatePickers["DeliveryDate"].SelectedDateTime;
        written.Should().Be(selectedDateTime);
        written.Offset.Should().Be(selectedDateTime.Offset);
    }
}
