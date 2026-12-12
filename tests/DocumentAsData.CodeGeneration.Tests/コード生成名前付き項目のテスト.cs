using System.Reflection;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;
using static Marimo.DocumentAsData.CodeGeneration.Test.テスト補助.GeneratedCodeInspection;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 生成したプロパティを経由する読み書きと、通常項目・繰り返し明細・同名項目の解決範囲を検証します。
/// </summary>
public sealed class コード生成名前付き項目のテスト : IDisposable
{
    /// <summary>
    /// 名前付きの差し込みフィールドを持つ固定テンプレート。
    /// </summary>
    const string MergeFieldsDocumentFilePath =
        @"TestData\コード生成\MERGEFIELD.docx";
    /// <summary>
    /// 名前にバックスラッシュを含む差し込みフィールドの固定文書。
    /// </summary>
    const string BackslashMergeFieldNameDocumentFilePath =
        @"TestData\コード生成\バックスラッシュを含むMERGEFIELD名.docx";
    /// <summary>
    /// Tag で特定した文字列を読み書きする固定テンプレート。
    /// </summary>
    const string TextContentControlDocumentFilePath =
        @"TestData\コード生成\文字列ContentControl.docx";
    /// <summary>
    /// 文字列項目の Tag に引用符とバックスラッシュを含む文書。
    /// </summary>
    const string SpecialCharacterTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTag.docx";
    /// <summary>
    /// チェック状態を真偽値として取得できる固定テンプレート。
    /// </summary>
    const string CheckBoxDocumentFilePath =
        @"TestData\コード生成\チェック済みCheckBox.docx";
    /// <summary>
    /// チェックボックスの Tag に引用符とバックスラッシュを含む文書。
    /// </summary>
    const string SpecialCharacterCheckBoxTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTagのCheckBox.docx";
    /// <summary>
    /// 日付選択項目をオフセット付き日時として扱う固定テンプレート。
    /// </summary>
    const string DatePickerDocumentFilePath =
        @"TestData\コード生成\日付選択ContentControl.docx";
    /// <summary>
    /// 日付選択項目の Tag に引用符とバックスラッシュを含む文書。
    /// </summary>
    const string SpecialCharacterDatePickerTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTagのDatePicker.docx";

    /// <summary>
    /// 書き込み確認用の文書を、ケース終了時にまとめて削除するための管理先。
    /// </summary>
    readonly TemporaryDocumentFiles temporaryFiles = new();

    /// <summary>アンパサンドを含むTagの元のチェック状態を、改名したプロパティで読み取ります。</summary>
    [Fact]
    public void アンパサンドを含むCheckBoxのTagに対応する生成プロパティでチェック状態を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\AmpersandCheckBox.docx",
                "AmpersandCheckBoxDocument",
                configure: options => options.NameMappings["R&D"] = "Research");

        bool tested = document.Generated.Research;

        tested.Should().BeTrue();
    }

    /// <summary>アンパサンドを含むTagの日付を、改名したプロパティで読み取ります。</summary>
    [Fact]
    public void アンパサンドを含む日付選択のTagに対応する生成プロパティで日時を読み取れます()
    {
        using var document = ArrangeForアンパサンドを含む日付選択のTagに対応する生成プロパティで日時を読み取れます("A&B", "Delivery");

        DateTimeOffset tested = document.Generated.Delivery;

        tested.Should().Be(new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>指定Tagを持つ日付文書を用意し、割り当てた生成名で開きます。</summary>
    /// <param name="tag">文書のDatePickerへ設定するTag。</param>
    /// <param name="propertyName">Tagを読み取るために付ける生成名。</param>
    /// <returns>生成した日付プロパティを持つ文書。</returns>
    Document ArrangeForアンパサンドを含む日付選択のTagに対応する生成プロパティで日時を読み取れます(string tag, string propertyName)
    {
        var filePath = DatePickerTestDocument.ArrangeWithTag(DatePickerDocumentFilePath, temporaryFiles, tag);
        return ArrangeGeneratedDocument(
            filePath,
            "DatedDocument",
            configure: ArrangeTemporaryDocumentMappings(filePath, "Dated", (tag, propertyName)));
    }

    /// <summary>
    /// 文書全体の Read では通常と明細で文字列 Tag が重なると、読み込み先を一意に決められず InvalidOperationException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名文字列ContentControlを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のItemNameがあり、どれかを勝手に選びません。
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");
        var action =
            () =>
            {
                document.Generated.Read();
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 同じ文字列 Tag が通常と明細にある文書を Replace に渡すと、書き込み先の重複が例外になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名文字列ContentControlを区別せず重複として拒否します()
    {
        using var generated = ArrangeGeneratedDocumentWithData(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutside");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        generated.Data.ItemName = "変更後の商品名";
        var action =
            () =>
            {
                generated.Document.Generated.Replace(generated.Data);
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細に同名の差し込みフィールドがあると、文書全体の Read が重複を例外として報告することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名MERGEFIELDを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のCodeがあり、どれかを勝手に選びません。
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");
        var action =
            () =>
            {
                document.Generated.Read();
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細に同名の差し込みフィールドがあると、文書全体の Replace が書き込み先の重複を拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名MERGEFIELDを区別せず重複として拒否します()
    {
        using var generated = ArrangeGeneratedDocumentWithData(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeField");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        generated.Data.Code = "変更後のコード";
        var action =
            () =>
            {
                generated.Document.Generated.Replace(generated.Data);
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細でチェックボックスの Tag が重なると、文書全体の Read が重複を例外として報告することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名CheckBoxを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のAgreementがあり、どれかを勝手に選びません。
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");
        var action =
            () =>
            {
                document.Generated.Read();
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細でチェックボックスの Tag が重なると、文書全体の Replace が書き込み先の重複を拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名CheckBoxを区別せず重複として拒否します()
    {
        using var generated = ArrangeGeneratedDocumentWithData(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBox");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        generated.Data.Agreement = false;
        var action =
            () =>
            {
                generated.Document.Generated.Replace(generated.Data);
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細で日付選択項目の Tag が重なると、文書全体の Read が重複を例外として報告することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名DatePickerを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のDeliveryDateがあり、どれかを勝手に選びません。
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");
        var action =
            () =>
            {
                document.Generated.Read();
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 通常と明細で日付選択項目の Tag が重なると、文書全体の Replace が書き込み先の重複を拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名DatePickerを区別せず重複として拒否します()
    {
        using var generated = ArrangeGeneratedDocumentWithData(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePicker");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        generated.Data.DeliveryDate = new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero);
        var action =
            () =>
            {
                generated.Document.Generated.Replace(generated.Data);
            };

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 明細が一件の文書でも、生成したセクションのコレクションから商品名を列挙できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された繰り返し項目は明細が1件でもコレクションとして読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A");
    }

    /// <summary>
    /// 一件の明細を持つテンプレートから生成した文書型で、開いた文書の二件の商品名を順に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 明細1件から生成した繰り返し項目で複数の明細を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument", documentPath: @"TestData\コード生成\repeatingItems.docx");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 二件の明細で繰り返される商品名を含むテンプレートから生成しても、それぞれの値を個別に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 複数の明細から生成しても同じ項目名を文書全体の重複として扱いません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingItems.docx", "RepeatingItemsDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 繰り返し項目に新しい明細を渡すと、置き換えた件数と順序で商品名を取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された繰り返し項目へ明細データを書き込んで件数を変更できます()
    {
        var (assembly, opened) =
            ArrangeFor生成された繰り返し項目へ明細データを書き込んで件数を変更できます();
        using var document = opened;

        assembly.GeneratedType("UseRepeatingItems").InvokeStaticMethod<string[]>("Replace", document, "商品C", "商品D")
            .Should().Equal("商品C", "商品D");
    }

    /// <summary>型付き明細を置換する利用側コードと、テンプレートの生成コードをまとめてコンパイルします。</summary>
    /// <returns>置換操作を含む生成アセンブリと、開いた型付き文書。</returns>
    static (Assembly Assembly, Document Document) ArrangeFor生成された繰り返し項目へ明細データを書き込んで件数を変更できます()
    {
        var assembly =
            GeneratedSourceCompiler.Compile(
                [
                    .. DocumentWrapperGenerator.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"),
                    """
                    using System.Linq;
                    namespace Generated;
                    public static class UseRepeatingItems
                    {
                        public static string[] Replace(RepeatingTemplateDocument document, string firstName, string secondName)
                        {
                            document.Items.Replace([
                                new() { ItemName = firstName },
                                new() { ItemName = secondName }
                            ]);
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

    [Fact]
    public void 生成されたDocument型のReplaceは既定でセクションが欠けていれば存在するセクションも変更しません()
    {
        var filePath = @"TestData\コード生成\repeatingTemplate.docx";
        var documentType = ArrangeDocumentType(filePath, "RepeatingTemplateDocument");
        using var source = new MemoryStream(File.ReadAllBytes(filePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);
        var data = new
        {
            Items = new[] { new { ItemName = "変更後の商品" } },
            Options = new[] { new { OptionName = "変更後のオプション" } }
        };

        var replace = () => tested.Replace(data);

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Options*");
        tested.RepeatingSections["Items"].Items.First().ContentControls["ItemName"].Text.Should().Be("商品A");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと存在するセクションに書き込みます()
    {
        var documentType = ArrangeDocumentType(
            @"TestData\コード生成\repeatingSections.docx", "RepeatingSectionsDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\repeatingTemplate.docx"));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);
        var data = new
        {
            Items = new[] { new { ItemName = "変更後の商品" } },
            Options = new[] { new { OptionName = "変更後のオプション" } }
        };

        tested.Replace(data);

        tested.RepeatingSections.Should().ContainSingle().Which.Items.Single().ContentControls["ItemName"]
            .Text.Should().Be("変更後の商品");
    }

    /// <summary>
    /// 欠落を許して開いた文書で、文字列の書き込み先と同名の繰り返しセクションがある場合を検証します。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても同名の繰り返しセクションに文字列を指定すると失敗します()
    {
        var filePath = @"TestData\コード生成\repeatingTemplate.docx";
        var documentType = ArrangeDocumentType(filePath, "RepeatingTemplateDocument");
        using var source = new MemoryStream(File.ReadAllBytes(filePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var replace = () => tested.Replace(new { Items = "文字列" });

        replace.Should().Throw<DocumentMappingException>();
    }

    /// <summary>
    /// 既定で開いた生成文書の繰り返しセクションでは、明細項目の欠落を更新前に検出します。
    /// </summary>
    [Fact]
    public void 生成されたDocument型の繰り返しセクションのReplaceは既定で一部の明細項目が欠けていればどの明細も変更しません()
    {
        // 生成型のOpenで必要なItemNameは両明細にあり、Replaceで指定するCodeだけが2件目にありません。
        var documentType = ArrangeDocumentType(
            @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx"));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);
        var data = new[]
        {
            new { ItemName = "変更後の商品A", Code = "A002" },
            new { ItemName = "変更後の商品B", Code = "B002" }
        };

        var replace = () => tested.RepeatingSections["Items"].Replace(data);

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Code*");
        var items = tested.RepeatingSections["Items"].Items;
        items.Select(it => it.ContentControls["ItemName"].Text).Should().Equal("商品A", "商品B");
        items.First().MergeFields["Code"].Text.Should().Be("A001");
    }

    /// <summary>
    /// 欠落を許して開いた生成文書の繰り返しセクションでは、各明細に存在する項目を更新します。
    /// </summary>
    [Fact]
    public void 生成されたDocument型の繰り返しセクションのReplaceはOpenで欠落を許すと明細ごとに存在する項目へ書き込みます()
    {
        var documentType = ArrangeDocumentType(
            @"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx"));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);
        var data = new[]
        {
            new { ItemName = "変更後の商品A", Code = "A002" },
            new { ItemName = "変更後の商品B", Code = "B002" }
        };

        tested.RepeatingSections["Items"].Replace(data);

        var items = tested.RepeatingSections["Items"].Items;
        items.Select(it => it.ContentControls["ItemName"].Text).Should().Equal("変更後の商品A", "変更後の商品B");
        items.First().MergeFields["Code"].Text.Should().Be("A002");
        items.Last().MergeFields.Should().BeEmpty();
    }

    /// <summary>
    /// 同じ商品名 Tag を持っていても、文書型のプロパティと各明細のプロパティがそれぞれの値を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常項目と明細内の項目は同じ名前でも別々に読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        (document.Generated.ItemName as object).Should().Be("文書全体の商品名");
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 文書型の商品名だけを変更すると、各明細の商品名が元のまま保たれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常項目への書き込みは同名の明細内項目を変更しません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");

        document.Generated.ItemName = "変更後の商品名";

        (document.Generated.ItemName as object).Should().Be("変更後の商品名");
        IEnumerable<dynamic> items = document.Generated.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 明細と通常の差し込みフィールドに同じ Code があるとき、文書型の Code が通常欄の文字列を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常MERGEFIELDは明細内の同名項目ではなく通常項目を読み取れます()
    {
        // 固定データは明細2件を通常項目より先に置き、それぞれ異なる値を持たせています。
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");

        (document.Generated.Code as object).Should().Be("文書全体のコード");
    }

    /// <summary>
    /// 文書型の Code を更新しても、明細内の A001 と B001 が上書きされないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常MERGEFIELDへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");

        document.Generated.Code = "変更後のコード";

        // 生成getterには依存せず、文書順（明細2件、通常項目）に全ての値を確認します。
        document.MergeFields.Select(it => it.Text).Should().Equal("A001", "B001", "変更後のコード");
    }

    /// <summary>
    /// 明細と通常欄で同じ Tag を使っていても、文書型の同意欄が通常のチェック状態を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常CheckBoxは明細内の同名項目ではなく通常項目を読み取れます()
    {
        // 最初の明細はfalse、通常項目はtrueなので、文書順の先頭を選ぶだけでは一致しません。
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");

        (document.Generated.Agreement as object).Should().Be(true);
    }

    /// <summary>
    /// 文書型の同意欄からチェックを外しても、同じ Tag を持つ明細の状態が保たれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常CheckBoxへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");

        document.Generated.Agreement = false;

        // 明細2件はfalse・trueを保ち、その後にある通常項目だけfalseへ変わります。
        document.CheckBoxes.Select(it => it.IsChecked).Should().Equal(false, true, false);
    }

    /// <summary>
    /// 明細と通常欄で同じ配送日 Tag を使っていても、文書型の配送日が通常欄の日時を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常DatePickerは明細内の同名項目ではなく通常項目を読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");

        (document.Generated.DeliveryDate as object).Should().Be(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>
    /// 文書型の配送日を更新しても、同じ Tag を持つ明細の配送日が保たれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常DatePickerへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");

        document.Generated.DeliveryDate = new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero);

        // 文書順に明細2件と通常項目を確認します。
        document.DatePickers.Select(it => it.SelectedDateTime)
            .Should().Equal(
                new DateTimeOffset(2026, 9, 26, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 9, 27, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>
    /// 通常の差し込みフィールドが文字列 Content Control に置き換わっていても、文書型から通常欄の値を解決できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常MERGEFIELDは明細内の同名項目を除いて通常の文字列ContentControlで代用して読み取れます()
    {
        // 生成元はMERGEFIELDだけ。実行時は通常項目を文字列Content Controlに置き換え、
        // 明細内には元の種類と代替の種類を同名で残しています。両方の検索で明細を除外する必要があります。
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx", "単一項目Document", documentPath: @"TestData\コード生成\repeatingFallbackContentControl.docx");

        (document.Generated.CustomerName as object).Should().Be("通常の文字列Content Control");
    }

    /// <summary>
    /// 代用先の通常の文字列 Content Control に書き込んでも、明細にある同名項目の値が保たれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常MERGEFIELDを文字列ContentControlで代用して書き込んでも同名の明細内項目を変更しません()
    {
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx", "単一項目Document", documentPath: @"TestData\コード生成\repeatingFallbackContentControl.docx");

        document.Generated.CustomerName = "変更後の通常項目";

        // 文字列Content Controlは明細、通常項目の順です。MERGEFIELDは明細内にだけあります。
        document.ContentControls.Select(it => it.Text).Should().Equal("明細の文字列Content Control", "変更後の通常項目");
        document.MergeFields.Select(it => it.Text).Should().Equal("明細のMERGEFIELD");
    }

    /// <summary>
    /// 通常の文字列 Content Control が差し込みフィールドに置き換わっていても、文書型から通常欄の値を解決できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常文字列ContentControlは明細内の同名項目を除いて通常のMERGEFIELDで代用して読み取れます()
    {
        // 逆向きの代用です。明細内に同名の文字列Content ControlとMERGEFIELDが残っています。
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath, "文字列ContentControlDocument", documentPath: @"TestData\コード生成\repeatingFallbackMergeField.docx");

        (document.Generated.CustomerName as object).Should().Be("通常のMERGEFIELD");
    }

    /// <summary>
    /// 代用先の通常の差し込みフィールドへ書き込んでも、明細にある同名項目の値が保たれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された通常文字列ContentControlをMERGEFIELDで代用して書き込んでも同名の明細内項目を変更しません()
    {
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath, "文字列ContentControlDocument", documentPath: @"TestData\コード生成\repeatingFallbackMergeField.docx");

        document.Generated.CustomerName = "変更後の通常項目";

        // MERGEFIELDは明細、通常項目の順です。文字列Content Controlは明細内にだけあります。
        document.MergeFields.Select(it => it.Text).Should().Equal("明細のMERGEFIELD", "変更後の通常項目");
        document.ContentControls.Select(it => it.Text).Should().Equal("明細の文字列Content Control");
    }

    /// <summary>
    /// 読み取った明細データの商品名を編集した段階では、文書に保持した元の商品名が変わらないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成された明細データの変更はReplaceするまで文書へ反映されません()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        IEnumerable<dynamic> items = document.Generated.Items;
        var data = items.Single();

        data.ItemName = "変更後";

        document.ContentControls["ItemName"].Text.Should().Be("商品A");
    }

    /// <summary>
    /// 各明細のコードを、文書内の差し込みフィールドと同じ順序で A001、B001 と読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された明細データでMERGEFIELDの文字列を読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.Code as object).Should().Equal("A001", "B001");
    }

    /// <summary>
    /// 各明細の同意欄を、その明細のチェック状態として順に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された明細データでチェック状態を読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.Agreement as object).Should().Equal(false, true);
    }

    /// <summary>
    /// 各明細の配送日を、日付選択項目に対応する日時として順に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成された明細データで日時を読み取れます()
    {
        using var document = ArrangeGeneratedDocument(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.DeliveryDate as object).Should().Equal(
            new DateTimeOffset(2026, 9, 26, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 9, 27, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>
    /// 書き込み確認に使用した一時文書をテスト終了時に削除します。
    /// </summary>
    public void Dispose()
    {
        temporaryFiles.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 文書型の顧客名プロパティから、差し込みフィールドにある会社名を直接読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のMERGEFIELDプロパティから文字列を直接読み取れます()
    {
        using var document = ArrangeGeneratedDocument(MergeFieldsDocumentFilePath, "MergefieldDocument");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    /// <summary>
    /// 生成元の差し込みフィールドが同名の文字列 Content Control に置き換わっても、顧客名を読めることを確かめます。
    /// </summary>
    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlから文字列を読み取れます()
    {
        // 生成元はCustomerNameだけを持つMERGEFIELD文書、開く文書は同名の文字列Content Controlです。
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx",
                "単一項目Document",
                documentPath: TextContentControlDocumentFilePath);

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// 両方の文字列項目がある場合、差し込みフィールドから生成したプロパティがフィールド側の値を返すことを確かめます。
    /// </summary>
    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlよりMERGEFIELDを優先して読み取ります()
    {
        // 生成元はCustomerNameが1件、開く文書には同名のMERGEFIELDと文字列Content Controlが各1件あります。
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx",
                "単一項目Document",
                documentPath: @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("MERGEFIELDの値");
    }

    /// <summary>
    /// バックスラッシュのあるフィールド名でも、生成プロパティから元のフィールドの会社名を取り出せることを確かめます。
    /// </summary>
    [Fact]
    public void バックスラッシュを含む名前から生成したMERGEFIELDプロパティで文字列を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                BackslashMergeFieldNameDocumentFilePath,
                "バックスラッシュを含むMERGEFIELD名Document",
                configure: options => options.NameMappings[@"C:\temp customer"] = "SpecialValue");

        string tested = document.Generated.SpecialValue;

        tested.Should().Be("株式会社○○");
    }

    /// <summary>
    /// 改行のあるフィールド名でも、生成プロパティから元のフィールドの会社名を取り出せることを確かめます。
    /// </summary>
    [Fact]
    public void 改行を含む名前から生成したMERGEFIELDプロパティで文字列を読み取れます()
    {
        // 既存の固定DOCXをリンクして使用します。名前中のLFは表示用の改行ではなく、
        // w:instrText内で引用符に囲まれた名前Customer\nNameの一部です。
        // 生成コードをコンパイルし、元の名前のまま文書を開いて読み取れることを確認します。
        var filePath = @"TestData\コード生成\名前に改行を含むMERGEFIELD.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "名前に改行を含むMERGEFIELDDocument",
                configure: options => options.NameMappings["Customer\nName"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    /// <summary>
    /// Tag に LF がある文字列項目で、生成コードのプロパティが元の顧客名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void LFを含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // w:tagのval内の文字参照&#10;は、名前の一部であるLFです。
        // 表示内容の改行ではありません。生成コメントと文字列リテラルを壊さず、
        // 元のTagで項目へ到達できることを、生成コードのコンパイルと実行で確認します。
        var filePath = @"TestData\コード生成\LFを含むTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "LFを含むTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["Customer\nName"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// Tag に Unicode 行区切り U+2028 がある文字列項目で、生成コードのプロパティが元の顧客名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void U2028を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // LF入りの固定DOCXを基に、Tagの文字参照だけをUnicode行区切りの&#x2028;へ変更しています。
        var filePath = @"TestData\コード生成\U2028を含むTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "U2028を含むTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["Customer\u2028Name"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// Tag に Unicode 段落区切り U+2029 がある文字列項目で、生成コードのプロパティが元の顧客名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void U2029を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // U2028入りの固定DOCXを基に、Tagの文字参照だけをUnicode段落区切りの&#x2029;へ変更しています。
        var filePath = @"TestData\コード生成\U2029を含むTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "U2029を含むTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["Customer\u2029Name"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// Tag に U+0085 がある文字列項目で、生成コードのプロパティが元の顧客名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void U0085を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // U2028入りの固定DOCXを基に、Tagの文字参照だけを&#x0085;へ変更しています。
        var filePath = @"TestData\コード生成\U0085を含むTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "U0085を含むTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["Customer\u0085Name"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// Tag に LF があるチェックボックスで、生成プロパティから元のチェック状態を読めることを確かめます。
    /// </summary>
    [Fact]
    public void LFを含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        // w:tagのvalにLFを含みます。CheckBoxには文字列Content Controlとは別の
        // Document/Dataプロパティの生成処理があるため、その経路を確認します。
        var filePath = @"TestData\コード生成\LFを含むTagのCheckBox.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "LFを含むTagのCheckBoxDocument",
                configure: options => options.NameMappings["Customer\nName"] = "Agreement");

        bool tested = document.Generated.Agreement;

        tested.Should().BeTrue();
    }

    /// <summary>
    /// Tag に CR があるチェックボックスで、生成プロパティから元のチェック状態を読めることを確かめます。
    /// </summary>
    [Fact]
    public void CRを含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        // 既存のLF入りCheckBoxの固定データを基に、Tagの文字参照をCRへ変更しています。
        var filePath = @"TestData\コード生成\CRを含むTagのCheckBox.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "CRを含むTagのCheckBoxDocument",
                configure: options => options.NameMappings["Agree\rment"] = "Agreement");

        bool tested = document.Generated.Agreement;

        tested.Should().BeTrue();
    }

    /// <summary>
    /// Tag に LF がある日付選択項目で、生成プロパティから元の配送日時を読めることを確かめます。
    /// </summary>
    [Fact]
    public void LFを含むTagから生成したDatePickerプロパティで日時を読み取れます()
    {
        // w:tagのvalにLFを含みます。日付の表示形式ではなく、
        // DatePickerのDocument/DataプロパティへTagを埋め込む経路を確認します。
        var filePath = @"TestData\コード生成\LFを含むTagのDatePicker.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "LFを含むTagのDatePickerDocument",
                configure: options => options.NameMappings["Customer\nName"] = "DeliveryDate");

        DateTimeOffset tested = document.Generated.DeliveryDate;

        tested.Should().Be(new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>
    /// Tag に CR がある文字列項目で、生成コードのプロパティが元の顧客名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void CRを含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // w:tagのvalの文字参照&#13;はCRです。LFとは異なり、
        // 生成するC#ではCRをエスケープし、実行時にはCRを含む元のTagで検索します。
        var filePath = @"TestData\コード生成\CRを含むTagの文字列ContentControl.docx";
        using var document =
            ArrangeGeneratedDocument(
                filePath,
                "CRを含むTagの文字列ContentControlDocument",
                configure: options => options.NameMappings["Customer\rName"] = "CustomerName");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// 文書型の顧客名に文字列を代入すると、対応する差し込みフィールドの表示結果が更新されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のMERGEFIELDプロパティへ文字列を直接書き込めます()
    {
        var (document, savedPath) = ArrangeDocumentForSaving(MergeFieldsDocumentFilePath, "MergefieldDocument");
        using (document)
        {
            document.Generated.CustomerName = "生成後";
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.MergeFields["CustomerName"].Text.Should().Be("生成後");
    }

    /// <summary>
    /// 生成元の差し込みフィールドが存在しない場合、顧客名への代入が同名の文字列 Content Control に反映されることを確かめます。
    /// </summary>
    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlへ文字列を書き込めます()
    {
        // 生成元はMERGEFIELDですが、開く文書では同名の文字列Content Controlです。
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx",
                "単一項目Document",
                documentPath: TextContentControlDocumentFilePath);

        document.Generated.CustomerName = "生成後";

        document.ContentControls["CustomerName"].Text.Should().Be("生成後");
    }

    /// <summary>
    /// 両種類が存在する場合、差し込みフィールドから生成したプロパティへの代入でフィールド側だけが更新されることを確かめます。
    /// </summary>
    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlを変更せずMERGEFIELDへ書き込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                @"TestData\コード生成\単一項目.docx",
                "単一項目Document",
                documentPath: @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        // CustomerNameの両種類が各1件ありますが、生成元と同じMERGEFIELDだけを書き換えます。
        document.Generated.CustomerName = "変更後";

        document.MergeFields["CustomerName"].Text.Should().Be("変更後");
        document.ContentControls["CustomerName"].Text.Should().Be("Content Controlの値");
    }

    /// <summary>
    /// 文書型の顧客名プロパティから、文字列 Content Control に入力した氏名を直接読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型の文字列ContentControlプロパティから文字列を直接読み取れます()
    {
        using var document = ArrangeGeneratedDocument(TextContentControlDocumentFilePath, "文字列ContentControlDocument");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// 文字列 Content Control が同名の差し込みフィールドに置き換わっても、生成プロパティから会社名を読めることを確かめます。
    /// </summary>
    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDから文字列を読み取れます()
    {
        // 生成元はTagがCustomerNameの文字列Content Controlですが、開く文書では同名のMERGEFIELDです。
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath,
                "文字列ContentControlDocument",
                documentPath: MergeFieldsDocumentFilePath);

        string tested = document.Generated.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    /// <summary>
    /// 両方の文字列項目がある場合、文字列 Tag から生成したプロパティが Content Control 側の値を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDより文字列ContentControlを優先して読み取ります()
    {
        // 生成元はCustomerNameが1件、開く文書には同名のMERGEFIELDと文字列Content Controlが各1件あります。
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath,
                "文字列ContentControlDocument",
                documentPath: @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        string tested = document.Generated.CustomerName;

        tested.Should().Be("Content Controlの値");
    }

    /// <summary>
    /// Tag に引用符やバックスラッシュがあっても、生成プロパティが元の文字列 Content Control の氏名を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 特殊文字を含むTagから生成したプロパティで文字列を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                SpecialCharacterTagDocumentFilePath,
                "引用符とバックスラッシュを含むTagDocument",
                configure: options => options.NameMappings[@"C:\temp\""document"] = "SpecialValue");

        string tested = document.Generated.SpecialValue;

        tested.Should().Be("山田太郎");
    }

    /// <summary>
    /// 文書型の文字列プロパティに代入すると、元の顧客名 Tag の値が更新されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型の文字列ContentControlプロパティへ文字列を直接書き込めます()
    {
        var (document, savedPath) = ArrangeDocumentForSaving(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using (document)
        {
            document.Generated.CustomerName = "生成後";
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.ContentControls["CustomerName"].Text.Should().Be("生成後");
    }

    /// <summary>
    /// 生成元の文字列 Content Control が存在しない場合、プロパティへの代入が同名の差し込みフィールドに反映されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceは既定で項目欠落時にどの書き込み先も変更しません()
    {
        var generatedAssembly =
            CompileTemplate(TextContentControlDocumentFilePath);
        var documentType = generatedAssembly.GeneratedType("文字列ContentControlDocument");
        var filePath = temporaryFiles.NewFilePath();
        File.Copy(TextContentControlDocumentFilePath, filePath);
        using var tested = documentType.InvokeStaticMethod<Document>("Open", filePath);

        var replace = () =>
            tested.Replace(new { CustomerName = "変更後の氏名", 存在しない項目 = "変更後の値" });

        replace.Should().ThrowExactly<DocumentMappingException>();
        tested.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型のReplaceは既定で通常CheckBoxが欠けていれば文字列も変更しません()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);

        var replace = () => tested.Replace(new { CustomerName = "変更後の氏名", Agreement = true });

        replace.Should().Throw<DocumentMappingException>();
        tested.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型のReplaceは既定で通常DatePickerが欠けていれば文字列も変更しません()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);
        var data = new
        {
            CustomerName = "変更後の氏名",
            DeliveryDate = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero)
        };

        var replace = () => tested.Replace(data);

        replace.Should().Throw<DocumentMappingException>();
        tested.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと欠けた通常CheckBoxを飛ばして文字列を書き込みます()
    {
        var documentType = ArrangeDocumentType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        tested.Replace(new { CustomerName = "変更後の氏名", Agreement = true });

        tested.ContentControls["CustomerName"].Text.Should().Be("変更後の氏名");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと欠けた通常DatePickerを飛ばして文字列を書き込みます()
    {
        var documentType = ArrangeDocumentType(DatePickerDocumentFilePath, "日付選択ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        tested.Replace(new
        {
            CustomerName = "変更後の氏名",
            DeliveryDate = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero)
        });

        tested.ContentControls["CustomerName"].Text.Should().Be("変更後の氏名");
    }

    [Fact]
    public void 生成されたDocument型のReplaceは既定で欠けた文字列項目の名前を例外メッセージで確認できます()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);

        var replace = () => tested.Replace(new { Address = "変更後の住所" });

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Address*");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許してもデータに対応しない項目を保持します()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(MergeFieldsDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        tested.Replace(new { CustomerName = "変更後の氏名" });

        tested.MergeFields["CustomerName"].Text.Should().Be("変更後の氏名");
        tested.MergeFields["Address"].Text.Should().Be("東京都");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても書き込み先の種類が異なる場合は失敗します()
    {
        var documentType = ArrangeDocumentType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        using var source = new MemoryStream(File.ReadAllBytes(CheckBoxDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var replace = () => tested.Replace(new { Agreement = "チェック状態ではない値" });

        replace.Should().Throw<DocumentMappingException>();
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても書き込み先の候補が複数ある場合は失敗します()
    {
        var assembly = CompileTemplate(TextContentControlDocumentFilePath);
        var documentType = assembly.GeneratedType("文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\同名のMERGEFIELDとContent Control.docx"));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);
        var data = Activator.CreateInstance(assembly.GeneratedType("文字列ContentControlData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.CustomerName = "変更後の氏名";
        dynamic documentAccessor = tested;

        var replace = () => { documentAccessor.Replace(dataAccessor); };

        replace.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// 欠落を許して開いた文書で、チェック状態の書き込み先と同名の文字列項目がある場合を検証します。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても同名の文字列項目にチェック状態を指定すると失敗します()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var replace = () => tested.Replace(new { CustomerName = true });

        replace.Should().Throw<DocumentMappingException>();
    }

    /// <summary>
    /// 欠落を許して開いた文書で、日付の書き込み先と同名の文字列項目がある場合を検証します。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても同名の文字列項目に日付を指定すると失敗します()
    {
        var documentType = ArrangeDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);
        var date = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);

        var replace = () => tested.Replace(new { CustomerName = date });

        replace.Should().Throw<DocumentMappingException>();
    }

    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDへ文字列を書き込めます()
    {
        // 生成元は文字列Content Controlですが、開く文書では同名のMERGEFIELDです。
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath,
                "文字列ContentControlDocument",
                documentPath: MergeFieldsDocumentFilePath);

        document.Generated.CustomerName = "生成後";

        document.MergeFields["CustomerName"].Text.Should().Be("生成後");
    }

    /// <summary>
    /// 両種類が存在する場合、文字列 Tag から生成したプロパティへの代入で Content Control 側だけが更新されることを確かめます。
    /// </summary>
    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDを変更せず文字列ContentControlへ書き込みます()
    {
        using var document =
            ArrangeGeneratedDocument(
                TextContentControlDocumentFilePath,
                "文字列ContentControlDocument",
                documentPath: @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        // CustomerNameの両種類が各1件ありますが、生成元と同じ文字列Content Controlだけを書き換えます。
        document.Generated.CustomerName = "変更後";

        document.ContentControls["CustomerName"].Text.Should().Be("変更後");
        document.MergeFields["CustomerName"].Text.Should().Be("MERGEFIELDの値");
    }

    /// <summary>
    /// 文書型の同意欄から、元のチェックボックスのチェック状態を真偽値として取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のCheckBoxプロパティからチェック状態を直接読み取れます()
    {
        using var document = ArrangeGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        bool tested = document.Generated.Agreement;

        tested.Should().BeTrue();
    }

    /// <summary>
    /// 文書全体を Read した結果に、元のチェックボックスのチェック済み状態が格納されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReadでCheckBoxを文書データとして読み取れます()
    {
        using var document = ArrangeGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        var data = document.Generated.Read();
        bool tested = data.Agreement;

        tested.Should().BeTrue();
    }

    /// <summary>
    /// 引用符やバックスラッシュを含む Tag でも、生成プロパティを通じてチェック状態を取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 特殊文字を含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                SpecialCharacterCheckBoxTagDocumentFilePath,
                "引用符とバックスラッシュを含むTagのCheckBoxDocument",
                configure: options => options.NameMappings[@"C:\temp\""agreement"] = "SpecialAgreement");

        bool tested = document.Generated.SpecialAgreement;

        tested.Should().BeTrue();
    }

    /// <summary>
    /// 文書型の同意欄に false を代入すると、元のチェックボックスのチェックが外れることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のCheckBoxプロパティへチェック状態を直接書き込めます()
    {
        var (document, savedPath) = ArrangeDocumentForSaving(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        using (document)
        {
            document.Generated.Agreement = false;
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    /// <summary>
    /// 文書データの同意欄を false にして Replace を呼ぶと、元のチェックボックスのチェックが外れることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceで文書データをCheckBoxへ書き込めます()
    {
        using var generated = ArrangeGeneratedDocumentWithData(CheckBoxDocumentFilePath, "チェック済みCheckBox");
        generated.Data.Agreement = false;

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    /// <summary>
    /// 文書型の配送日プロパティから、元の日付選択項目の日時を直接読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のDatePickerプロパティから日時を直接読み取れます()
    {
        using var document = ArrangeGeneratedDocument(DatePickerDocumentFilePath, "日付選択ContentControlDocument");

        DateTimeOffset tested = document.Generated.DeliveryDate;

        tested.Should().Be(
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
    /// 引用符やバックスラッシュを含む Tag でも、生成プロパティから日付選択項目の日時を取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 特殊文字を含むTagから生成したDatePickerプロパティで日時を読み取れます()
    {
        using var document =
            ArrangeGeneratedDocument(
                SpecialCharacterDatePickerTagDocumentFilePath,
                "引用符とバックスラッシュを含むTagのDatePickerDocument",
                configure: options => options.NameMappings[@"C:\temp\""delivery"] = "SpecialDeliveryDate");

        DateTimeOffset tested = document.Generated.SpecialDeliveryDate;

        tested.Should().Be(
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
    /// 文書型の配送日に代入すると、元の項目に日時と指定したオフセットが保持されることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のDatePickerプロパティへ日時を直接書き込めます()
    {
        var value = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(9));

        var (document, savedPath) = ArrangeDocumentForSaving(DatePickerDocumentFilePath, "日付選択ContentControlDocument");
        using (document)
        {
            document.Generated.DeliveryDate = value;
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);
        var actual = tested.DatePickers["DeliveryDate"].SelectedDateTime;

        actual.Should().Be(value);
        actual.Offset.Should().Be(value.Offset);
    }

    /// <summary>固定文書から生成した文書型を用意します。</summary>
    /// <param name="filePath">生成元の固定文書。</param>
    /// <param name="typeName">生成された文書型の名前。</param>
    /// <returns>検証に使用する生成文書型。</returns>
    static Type ArrangeDocumentType(string filePath, string typeName) =>
        CompileTemplate(filePath).GeneratedType(typeName);

    /// <summary>書き込み対象の文書と、別ファイルとして保存するパスを用意します。</summary>
    /// <param name="templatePath">生成元の文書。</param>
    /// <param name="typeName">操作する型付き文書の名前。</param>
    /// <returns>書き込み用の生成文書と、テスト終了時に削除する保存先パス。</returns>
    (Document Document, string SavedPath) ArrangeDocumentForSaving(string templatePath, string typeName)
    {
        var savedPath = temporaryFiles.NewFilePath();
        return (ArrangeGeneratedDocument(templatePath, typeName), savedPath);
    }
}
