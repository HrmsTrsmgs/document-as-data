using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 文書由来の名前と名前変換辞書から C# の識別子を作る際の衝突・不正名の診断を検証します。
/// </summary>
public sealed class コード生成診断のテスト
{
    /// <summary>
    /// 二つの差し込みフィールド名が同じ C# 識別子に変換される文書。
    /// </summary>
    const string MergeFieldNameCollisionDocumentFilePath =
        @"TestData\コード生成\MERGEFIELD名衝突.docx";
    /// <summary>
    /// 異なる種類の項目が同じ生成プロパティ名を要求する文書。
    /// </summary>
    const string DifferentItemTypeNameCollisionDocumentFilePath =
        @"TestData\コード生成\異種項目名衝突.docx";
    /// <summary>
    /// ファイル名が区切り文字だけで、型名の本体を生成できない文書。
    /// </summary>
    const string InvalidDocumentNameFilePath =
        @"TestData\コード生成\---.docx";
    /// <summary>
    /// チェックボックスと日付選択の生成名が重なる文書。
    /// </summary>
    const string CheckBoxAndDatePickerNameCollisionDocumentFilePath =
        @"TestData\コード生成\CheckBoxとDatePickerの名前衝突.docx";

    /// <summary>
    /// customer_id と customer-id が同じ CustomerId に変換されると、診断に両方の元名が含まれることを確かめます。
    /// </summary>
    [Fact]
    public void 自動変換後に同じMERGEFIELDプロパティ名となる場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(MergeFieldNameCollisionDocumentFilePath)
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "CustomerId",
                    ["customer_id", "customer-id"]));
    }

    /// <summary>
    /// 識別子が衝突したとき、生成ソースに自動連番付きの CustomerId2 が現れないことを確かめます。
    /// </summary>
    [Fact]
    public void MERGEFIELDプロパティ名の衝突を自動的な連番追加では解消しません()
    {
        GeneratedCodeInspection
            .GenerateSources(MergeFieldNameCollisionDocumentFilePath)
            .Should().NotContain(
                source => source.Contains(
                    "CustomerId2",
                    StringComparison.Ordinal));
    }

    /// <summary>
    /// 辞書で衝突する差し込みフィールドに別々の生成名を割り当てると、エラーが解消することを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで生成名を変更するとMERGEFIELDプロパティ名の衝突を解消できます()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                MergeFieldNameCollisionDocumentFilePath,
                options =>
                    options.NameMappings["customer-id"] = "CustomerIdDash")
            .Should().BeEmpty();
    }

    /// <summary>
    /// 顧客名の生成名を Read にすると、読み込みメソッドとの衝突が元名付きで報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Document型のReadメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Read")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "Read",
                    ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を Open にすると、文書を開くメソッドとの衝突が元名付きで報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Document型のOpenメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Open")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "Open",
                    ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を Replace にすると、置換メソッドとの衝突が元名付きで報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Document型のReplaceメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Replace")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "Replace",
                    ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を Save にすると、継承した上書き保存メソッドとの衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのSaveメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Save")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "Save", ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を SaveAs にすると、継承した別名保存メソッドとの衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのSaveAsメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "SaveAs")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "SaveAs", ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を Close にすると、継承した文書を閉じるメソッドとの衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのCloseメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Close")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "Close", ["customerName"]));
    }

    /// <summary>
    /// 顧客名の生成名を Dispose にすると、継承した解放メソッドとの衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのDisposeメソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "Dispose")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "Dispose", ["customerName"]));
    }

    /// <summary>
    /// 差し込みフィールドにコレクション名 MergeFields を割り当てると、元のフィールド名とともに衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのMergeFieldsコレクションと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "MergeFields")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "MergeFields",
                    ["customerName"]));
    }

    /// <summary>
    /// 文字列項目にコレクション名 ContentControls を割り当てると、元の Tag とともに衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのContentControlsコレクションと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\文字列ContentControl.docx",
                options => options.NameMappings["CustomerName"] = "ContentControls")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "ContentControls",
                    ["CustomerName"]));
    }

    /// <summary>
    /// 同意欄にコレクション名 CheckBoxes を割り当てると、元の Tag とともに衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのCheckBoxesコレクションと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\チェック済みCheckBox.docx",
                options => options.NameMappings["Agreement"] = "CheckBoxes")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "CheckBoxes", ["Agreement"]));
    }

    /// <summary>
    /// 配送日にコレクション名 DatePickers を割り当てると、元の Tag とともに衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名がDocumentのDatePickersコレクションと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\日付選択ContentControl.docx",
                options => options.NameMappings["DeliveryDate"] = "DatePickers")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "DatePickers", ["DeliveryDate"]));
    }

    /// <summary>
    /// 項目名が生成型の ValidateRequiredItems と重なると、予約された検証メソッド名との衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Document型の項目検証メソッドと衝突した場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "ValidateRequiredItems")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "ValidateRequiredItems", ["customerName"]));
    }

    /// <summary>
    /// 項目名がその項目を公開する文書型名と一致すると、元名を含むエラーになることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Document型名と同じ場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "CustomerDataDocument")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "CustomerDataDocument", ["customerName"]));
    }

    /// <summary>
    /// 項目名が文書全体のデータ型名と一致すると、元名を含むエラーになることを確かめます。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が生成Data型名と同じ場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "CustomerDataData")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "CustomerDataData", ["customerName"]));
    }

    /// <summary>
    /// 辞書で文書名を Order に変えた後も、変更後の型名と生成プロパティ名の衝突を診断できることを確かめます。
    /// </summary>
    /// <param name="propertyName">辞書で項目に割り当てる、衝突を検証する生成プロパティ名。</param>
    [Theory]
    [InlineData("OrderDocument")]
    [InlineData("OrderData")]
    public void NameMappingsで変更した生成型名とプロパティ名が同じ場合にもエラーを診断します(string propertyName)
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings = new()
                {
                    ["customerData"] = "Order",
                    ["customerName"] = propertyName
                })
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, propertyName, ["customerName"]));
    }

    /// <summary>
    /// 種類が異なる文書項目が CustomerId に変換されたとき、同じ文書型に属する両方の元名が診断に残ることを確かめます。
    /// </summary>
    [Fact]
    public void 同じ生成Document型内の異なる種類のプロパティ名が衝突した場合にも診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(DifferentItemTypeNameCollisionDocumentFilePath)
            .Should().Contain(it => it.IsError
                && it.GeneratedName == "CustomerId"
                && it.SourceNames.Contains("customer_id")
                && it.SourceNames.Contains("customer-id"));
    }

    /// <summary>
    /// 同じ明細のコードと商品名に ItemName を割り当てると、両方の元名を含むエラーになることを確かめます。
    /// </summary>
    [Fact]
    public void 明細内のMERGEFIELDと文字列ContentControlの生成プロパティ名が衝突するとエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingKinds.docx",
                options => options.NameMappings["Code"] = "ItemName")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "ItemName",
                    ["Code", "ItemName"]));
    }

    /// <summary>
    /// 同じ明細の同意欄と商品名に ItemName を割り当てると、両方の元名を含むエラーになることを確かめます。
    /// </summary>
    [Fact]
    public void 明細内のCheckBoxと文字列ContentControlの生成プロパティ名が衝突するとエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingKinds.docx",
                options => options.NameMappings["Agreement"] = "ItemName")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "ItemName",
                    ["ItemName", "Agreement"]));
    }

    /// <summary>
    /// 同じ明細の配送日と商品名に ItemName を割り当てると、両方の元名を含むエラーになることを確かめます。
    /// </summary>
    [Fact]
    public void 明細内のDatePickerと文字列ContentControlの生成プロパティ名が衝突するとエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingKinds.docx",
                options => options.NameMappings["DeliveryDate"] = "ItemName")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "ItemName",
                    ["ItemName", "DeliveryDate"]));
    }

    /// <summary>
    /// 明細データ型 ItemsData の名前を明細プロパティに割り当てると、元の項目名が診断されることを確かめます。
    /// </summary>
    [Fact]
    public void 明細内の生成プロパティ名が明細データ型名と同じ場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingTemplate.docx",
                options => options.NameMappings["ItemName"] = "ItemsData")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "ItemsData", ["ItemName"]));
    }

    /// <summary>
    /// 二つの明細項目が型名と衝突すると、診断の元名に文字列 Tag、差し込みフィールド名の順で並ぶことを確かめます。
    /// </summary>
    [Fact]
    public void 明細型名と衝突する元名は文字列ContentControlとMERGEFIELDの順に診断へ含めます()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingKinds.docx",
                options => options.NameMappings = new()
                {
                    ["ItemName"] = "ItemsData",
                    ["Code"] = "ItemsData"
                })
            .Should().Contain(it => it.IsError
                && it.GeneratedName == "ItemsData"
                && it.SourceNames.SequenceEqual(new[] { "ItemName", "Code" }));
    }

    /// <summary>
    /// 複数の明細で同じ文字列 Tag を使っても、繰り返し項目の定義を重複と判定しないことを確かめます。
    /// </summary>
    [Fact]
    public void 異なる明細に同じTagがあっても生成名の衝突と診断しません()
    {
        // Itemsの二つの明細には、それぞれItemNameが一つずつあります。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingItems.docx")
            .Should().BeEmpty();
    }

    /// <summary>
    /// 各明細で繰り返される差し込みフィールド Code が、生成名の衝突として報告されないことを確かめます。
    /// </summary>
    [Fact]
    public void 異なる明細の同名MERGEFIELDを生成名の衝突と診断しません()
    {
        // 二つの明細には、それぞれCodeというMERGEFIELDが一つずつあります。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingKinds.docx")
            .Should().NotContain(it => it.GeneratedName == "Code");
    }

    /// <summary>
    /// 各明細で繰り返されるチェックボックス Agreement が、生成名の衝突として報告されないことを確かめます。
    /// </summary>
    [Fact]
    public void 異なる明細の同名CheckBoxを生成名の衝突と診断しません()
    {
        // 二つの明細には、それぞれAgreementというCheckBoxが一つずつあります。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingKinds.docx")
            .Should().NotContain(it => it.GeneratedName == "Agreement");
    }

    /// <summary>
    /// 各明細で繰り返される日付項目 DeliveryDate が、生成名の衝突として報告されないことを確かめます。
    /// </summary>
    [Fact]
    public void 異なる明細の同名DatePickerを生成名の衝突と診断しません()
    {
        // 二つの明細には、それぞれDeliveryDateというDatePickerが一つずつあります。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingKinds.docx")
            .Should().NotContain(it => it.GeneratedName == "DeliveryDate");
    }

    /// <summary>
    /// 通常項目と明細内の同名項目は別の生成先を持つため、衝突の診断が出ないことを確かめます。
    /// </summary>
    [Fact]
    public void 通常項目と明細内項目が同名でも生成名の衝突と診断しません()
    {
        // 外側のItemNameと、Items内の各明細のItemNameは別の生成データ型に属します。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingOutside.docx")
            .Should().BeEmpty();
    }

    /// <summary>
    /// セクション名が繰り返しセクションのコレクション名 RepeatingSections と重なると、元の Tag が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 繰り返しセクションの生成プロパティ名が既存メンバー名と衝突すると診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingTemplate.docx",
                options => options.NameMappings["Items"] = "RepeatingSections")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "RepeatingSections", ["Items"]));
    }

    /// <summary>
    /// 同じ文書型に公開するセクションと通常項目が同じ生成名を取ると、診断に両方の元名が含まれることを確かめます。
    /// </summary>
    [Fact]
    public void 繰り返しセクションと通常項目の生成プロパティ名が衝突すると診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingOutside.docx",
                options => options.NameMappings["Items"] = "ItemName")
            .Should().Contain(it => it.IsError
                && it.GeneratedName == "ItemName"
                && it.SourceNames.Contains("Items")
                && it.SourceNames.Contains("ItemName"));
    }

    /// <summary>
    /// 二つのセクションの明細データ型名が ItemsData に重なると、両方のセクション名が診断されることを確かめます。
    /// </summary>
    [Fact]
    public void 異なるセクションの明細データ型名が衝突すると診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingSections.docx",
                options => options.NameMappings["Options"] = "Items")
            .Should().Contain(it => it.IsError
                && it.GeneratedName == "ItemsData"
                && it.SourceNames.Contains("Items")
                && it.SourceNames.Contains("Options"));
    }

    /// <summary>
    /// 一方の明細データ型名が別セクションのプロパティ名に重なると、型名と双方のセクション名が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 明細データ型名と別のセクションの生成プロパティ名が衝突すると診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\repeatingSections.docx",
                options => options.NameMappings["Options"] = "ItemsData")
            .Should().Contain(it => it.IsError
                && it.GeneratedName == "ItemsData"
                && it.SourceNames.Contains("Items")
                && it.SourceNames.Contains("Options"));
    }

    /// <summary>
    /// 二つのセクションから異なる明細データ型名を作れる文書では、エラーが出ないことを確かめます。
    /// </summary>
    [Fact]
    public void 異なる明細データ型名を生成する二つのセクションは衝突と診断しません()
    {
        // 固定文書にはItemsとOptionsという二つの繰り返しセクションがあります。
        GeneratedCodeInspection
            .GenerateDiagnostics(@"TestData\コード生成\repeatingSections.docx")
            .Should().BeEmpty();
    }

    /// <summary>
    /// 三つの文書項目を SharedValue に割り当てると、三つの元名を一件のエラーとして受け取れることを確かめます。
    /// </summary>
    [Fact]
    public void 同じ生成名に三つ以上の文書項目が対応した場合にすべての元名を一つの診断へ含めます()
    {
        // 固定文書にはCustomerName・Address・Telephoneの単純MERGEFIELDが一つずつあります。
        // 元の名前は重複しておらず、生成名の割り当てによって初めて3項目が衝突します。
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\3項目のMERGEFIELD.docx",
                options => options.NameMappings = new()
                {
                    ["CustomerName"] = "SharedValue",
                    ["Address"] = "SharedValue",
                    ["Telephone"] = "SharedValue"
                })
            .Should().ContainSingle()
            .Which.Should().BeEquivalentTo(
                new CodeGenerationDiagnostic(
                    true,
                    "SharedValue",
                    ["CustomerName", "Address", "Telephone"]));
    }

    /// <summary>
    /// ファイル名の本体が区切り文字だけの場合、空の生成名と元の名前が診断されることを確かめます。
    /// </summary>
    [Fact]
    public void 区切り文字だけの文書名はCSharp識別子を生成できないため診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(InvalidDocumentNameFilePath)
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "",
                    ["---"],
                    "---"));
    }

    /// <summary>
    /// チェックボックスと日付選択の Tag が同じ識別子 DataItem に変換されると、両方が診断に含まれることを確かめます。
    /// </summary>
    [Fact]
    public void CheckBoxとDatePickerの生成プロパティ名が衝突した場合にも診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                CheckBoxAndDatePickerNameCollisionDocumentFilePath)
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(
                    true,
                    "DataItem",
                    ["data_item", "data-item"]));
    }

    /// <summary>
    /// 辞書で空文字列を割り当てたとき、空の生成名と元の項目名がエラーに含まれることを確かめます。
    /// </summary>
    [Fact]
    public void NameMappingsで生成プロパティ名を空にした場合にエラーを診断します()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = "")
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "", ["customerName"]));
    }

    /// <summary>
    /// 書式文字の有無だけが異なる辞書名を、C# 上は同一の SharedValue として診断することを確かめます。
    /// </summary>
    [Fact]
    public void 書式文字だけが異なる生成プロパティ名も同じ識別子として診断します()
    {
        // U+200CはC#の識別子の比較では無視される書式文字です。
        // 文字列としては異なる名前でも、生成した二つのプロパティは衝突します。
        GeneratedCodeInspection
            .GenerateDiagnostics(
                MergeFieldNameCollisionDocumentFilePath,
                options => options.NameMappings = new()
                {
                    ["customer_id"] = "Shared\u200CValue",
                    ["customer-id"] = "SharedValue"
                })
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "SharedValue", ["customer_id", "customer-id"]));
    }

    /// <summary>
    /// 先頭の @ だけが異なる辞書名を、C# 上は同一の SharedValue として診断することを確かめます。
    /// </summary>
    [Fact]
    public void 先頭のアットマークだけが異なる生成プロパティ名も同じ識別子として診断します()
    {
        // C#の識別子の先頭に付ける@は、識別子名自体には含まれません。
        GeneratedCodeInspection
            .GenerateDiagnostics(
                MergeFieldNameCollisionDocumentFilePath,
                options => options.NameMappings = new()
                {
                    ["customer_id"] = "@SharedValue",
                    ["customer-id"] = "SharedValue"
                })
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "SharedValue", ["customer_id", "customer-id"]));
    }

    // 識別子の同一性に関する残りのレビュー用メモ。
    // プロパティ同士の@・書式文字の比較は上の有効テストで確認済みです。
    // 以下は比較相手と非衝突の境界で分類し、項目種別×表記の直積にはしません。
    // 異種項目の集約は既存テストで確認済みで、Excel固有のSheet・Table・行データの区別はありません。

    // 1. 予約メンバーとの比較：予約名を全列挙せず、Readを代表にします。
    /// <summary>
    /// 書式文字やエスケープを含む表記でも、読み込みメソッドと同じ識別子なら Read として衝突が報告されることを確かめます。
    /// </summary>
    /// <param name="propertyName">辞書で項目に割り当てる、衝突を検証する生成プロパティ名。</param>
    [Theory]
    [InlineData("@Read")]
    [InlineData("Re\u200Cad")]
    public void 表記が異なってもReadと同じ識別子になる生成プロパティ名は診断します(string propertyName)
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings["customerName"] = propertyName)
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "Read", ["customerName"]));
    }

    // 2. 生成型名との比較：型名側にも書式文字がある場合を確認します。
    // DocumentとDataの両方へプロパティを生成するので、比較相手はこの二つです。
    /// <summary>
    /// 文書名に書式文字が入っていても、同じ識別子になる文書型・データ型と項目名の衝突を検出することを確かめます。
    /// </summary>
    /// <param name="propertyName">辞書で項目に割り当てる、衝突を検証する生成プロパティ名。</param>
    [Theory]
    [InlineData("OrderDocument")]
    [InlineData("OrderData")]
    public void 書式文字を除くと生成型名と同じになるプロパティ名は診断します(string propertyName)
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings = new()
                {
                    ["customerData"] = "Or\u200Cder",
                    ["customerName"] = propertyName
                })
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, propertyName, ["customerName"]));
    }

    /// <summary>
    /// 辞書に @Order と指定した文書名から作る型と OrderDocument プロパティの衝突が報告されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成Document型名にエスケープ表記があっても同じ識別子のプロパティを診断します()
    {
        // @OrderDocumentとOrderDocumentは、C#では同じ型名です。
        // プロパティ側ではなく、比較相手の生成型名に@を付けます。
        GeneratedCodeInspection
            .GenerateDiagnostics(
                @"TestData\コード生成\customerData.docx",
                options => options.NameMappings = new()
                {
                    ["customerData"] = "@Order",
                    ["customerName"] = "OrderDocument"
                })
            .Should().ContainEquivalentOf(
                new CodeGenerationDiagnostic(true, "OrderDocument", ["customerName"]));
    }

    // 3. 非衝突の境界：文字の大小は区別し、利用者が衝突を解消できることを確認します。
    /// <summary>
    /// 大文字と小文字で区別できる SharedValue と sharedValue は、別々の生成名として受理されることを確かめます。
    /// </summary>
    [Fact]
    public void 大文字小文字だけが異なる生成プロパティ名は衝突にはなりません()
    {
        GeneratedCodeInspection
            .GenerateDiagnostics(
                MergeFieldNameCollisionDocumentFilePath,
                options => options.NameMappings = new()
                {
                    ["customer_id"] = "SharedValue",
                    ["customer-id"] = "sharedValue"
                })
            .Should().BeEmpty();
    }

    /// <summary>
    /// 書式文字を含む名前と重なる側に別の生成名を与えると、衝突の診断が消えることを確かめます。
    /// </summary>
    [Fact]
    public void 書式文字を含む生成名との衝突をNameMappingsで解消できます()
    {
        // 書式文字入りの名前は残し、もう一方だけを別の識別子に変更します。
        GeneratedCodeInspection
            .GenerateDiagnostics(
                MergeFieldNameCollisionDocumentFilePath,
                options => options.NameMappings = new()
                {
                    ["customer_id"] = "Shared\u200CValue",
                    ["customer-id"] = "OtherValue"
                })
            .Should().BeEmpty();
    }
}
