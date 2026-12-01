using FluentAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

public sealed class コード生成名前付き項目のテスト : IDisposable
{
    const string MergeFieldsDocumentFilePath =
        @"TestData\コード生成\MERGEFIELD.docx";
    const string BackslashMergeFieldNameDocumentFilePath =
        @"TestData\コード生成\バックスラッシュを含むMERGEFIELD名.docx";
    const string TextContentControlDocumentFilePath =
        @"TestData\コード生成\文字列ContentControl.docx";
    const string SpecialCharacterTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTag.docx";
    const string CheckBoxDocumentFilePath =
        @"TestData\コード生成\チェック済みCheckBox.docx";
    const string SpecialCharacterCheckBoxTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTagのCheckBox.docx";
    const string DatePickerDocumentFilePath =
        @"TestData\コード生成\日付選択ContentControl.docx";
    const string SpecialCharacterDatePickerTagDocumentFilePath =
        @"TestData\コード生成\引用符とバックスラッシュを含むTagのDatePicker.docx";

    readonly TemporaryDocumentFiles temporaryFiles = new();

    static Type CompileDocumentType(string filePath, string typeName) =>
        GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(filePath))
            .GeneratedType(typeName);

    static Document OpenGeneratedDocument(string filePath, string typeName) =>
        CompileDocumentType(filePath, typeName)
            .InvokeStaticMethod<Document>("Open", filePath);

    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名文字列ContentControlを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のItemNameがあり、どれかを勝手に選びません。
        using var document = OpenGeneratedDocument(
            @"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Read();
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名文字列ContentControlを区別せず重複として拒否します()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutside.docx"));
        using var document = assembly.GeneratedType("RepeatingOutsideDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingOutside.docx");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        var data = Activator.CreateInstance(assembly.GeneratedType("RepeatingOutsideData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.ItemName = "変更後の商品名";
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Replace(dataAccessor);
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名MERGEFIELDを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のCodeがあり、どれかを勝手に選びません。
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Read();
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名MERGEFIELDを区別せず重複として拒否します()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideMergeField.docx"));
        using var document = assembly.GeneratedType("RepeatingOutsideMergeFieldDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingOutsideMergeField.docx");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        var data = Activator.CreateInstance(assembly.GeneratedType("RepeatingOutsideMergeFieldData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.Code = "変更後のコード";
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Replace(dataAccessor);
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名CheckBoxを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のAgreementがあり、どれかを勝手に選びません。
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Read();
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名CheckBoxを区別せず重複として拒否します()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideCheckBox.docx"));
        using var document = assembly.GeneratedType("RepeatingOutsideCheckBoxDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingOutsideCheckBox.docx");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        var data = Activator.CreateInstance(assembly.GeneratedType("RepeatingOutsideCheckBoxData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.Agreement = false;
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Replace(dataAccessor);
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReadは通常項目と明細内の同名DatePickerを区別せず重複として拒否します()
    {
        // 個別の生成プロパティとは異なり、Readは文書全体から対応付けます。
        // 通常項目1件と明細2件に同名のDeliveryDateがあり、どれかを勝手に選びません。
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Read();
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成DataのReplaceは通常項目と明細内の同名DatePickerを区別せず重複として拒否します()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideDatePicker.docx"));
        using var document = assembly.GeneratedType("RepeatingOutsideDatePickerDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingOutsideDatePicker.docx");
        // Readも同名項目で失敗するため、書き込む生成Dataは独立して用意します。
        var data = Activator.CreateInstance(assembly.GeneratedType("RepeatingOutsideDatePickerData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.DeliveryDate = new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero);
        dynamic documentAccessor = document;
        var action = () =>
        {
            documentAccessor.Replace(dataAccessor);
        };

        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成された繰り返し項目は明細が1件でもコレクションとして読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A");
    }

    [Fact]
    public void 明細1件から生成した繰り返し項目で複数の明細を読み取れます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"))
            .GeneratedType("RepeatingTemplateDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingItems.docx");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    [Fact]
    public void 複数の明細から生成しても同じ項目名を文書全体の重複として扱いません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingItems.docx", "RepeatingItemsDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    [Fact]
    public void 生成された繰り返し項目へ明細データを書き込んで件数を変更できます()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            [
                .. GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"),
                """
                using System.Linq;
                namespace Generated;
                public static class UseRepeatingItems
                {
                    public static string[] Replace(RepeatingTemplateDocument document)
                    {
                        document.Items.Replace([
                            new() { ItemName = "商品C" },
                            new() { ItemName = "商品D" }
                        ]);
                        return document.ContentControls.Select(it => it.Text).ToArray();
                    }
                }
                """
            ]);
        using var document = assembly.GeneratedType("RepeatingTemplateDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingTemplate.docx");

        assembly.GeneratedType("UseRepeatingItems").InvokeStaticMethod<string[]>("Replace", document)
            .Should().Equal("商品C", "商品D");
    }

    [Fact(Skip = "繰り返し書き込み先の欠落 01: 後続のRedとして保留。既定のReplaceで欠けたセクションを事前検出するときに解除。")]
    public void 生成されたDocument型のReplaceは既定でセクションが欠けていれば存在するセクションも変更しません()
    {
        var filePath = @"TestData\コード生成\repeatingTemplate.docx";
        var documentType = CompileDocumentType(filePath, "RepeatingTemplateDocument");
        using var source = new MemoryStream(File.ReadAllBytes(filePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);
        var data = new
        {
            Items = new[] { new { ItemName = "変更後の商品" } },
            Options = new[] { new { OptionName = "変更後のオプション" } }
        };

        var replace = () => tested.Replace(data);

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Options*");
        tested.RepeatingSections["Items"].Items[0].ContentControls["ItemName"].Text.Should().Be("商品A");
    }

    [Fact(Skip = "繰り返し書き込み先の欠落 02: 後続のRedとして保留。欠落を許すReplaceで欠けたセクションを飛ばすときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと存在するセクションに書き込みます()
    {
        var documentType = CompileDocumentType(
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

        tested.RepeatingSections.Should().ContainSingle().Which.Items[0].ContentControls["ItemName"]
            .Text.Should().Be("変更後の商品");
    }

    [Fact(Skip = "繰り返し書き込み先の欠落 03: 後続のRedとして保留。既定のReplaceで明細内の欠落を事前検出するときに解除。")]
    public void 生成されたDocument型のReplaceは既定で一部の明細項目が欠けていればどの明細も変更しません()
    {
        // 生成型のOpenで必要なItemNameは両明細にあり、Replaceで指定するCodeだけが2件目にありません。
        var documentType = CompileDocumentType(
            @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx"));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);
        var data = new
        {
            Items = new[]
            {
                new { ItemName = "変更後の商品A", Code = "A002" },
                new { ItemName = "変更後の商品B", Code = "B002" }
            }
        };

        var replace = () => tested.Replace(data);

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Code*");
        var items = tested.RepeatingSections["Items"].Items;
        items.Select(it => it.ContentControls["ItemName"].Text).Should().Equal("商品A", "商品B");
        items[0].MergeFields["Code"].Text.Should().Be("A001");
    }

    [Fact(Skip = "繰り返し書き込み先の欠落 04: 後続のRedとして保留。欠落を許すReplaceで明細内の欠けた項目を飛ばすときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと明細ごとに存在する項目へ書き込みます()
    {
        var documentType = CompileDocumentType(
            @"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        using var source = new MemoryStream(File.ReadAllBytes(@"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx"));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);
        var data = new
        {
            Items = new[]
            {
                new { ItemName = "変更後の商品A", Code = "A002" },
                new { ItemName = "変更後の商品B", Code = "B002" }
            }
        };

        tested.Replace(data);

        var items = tested.RepeatingSections["Items"].Items;
        items.Select(it => it.ContentControls["ItemName"].Text).Should().Equal("変更後の商品A", "変更後の商品B");
        items[0].MergeFields["Code"].Text.Should().Be("A002");
        items[1].MergeFields.Should().BeEmpty();
    }

    [Fact]
    public void 生成された通常項目と明細内の項目は同じ名前でも別々に読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        (documentAccessor.ItemName as object).Should().Be("文書全体の商品名");
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    [Fact]
    public void 生成された通常項目への書き込みは同名の明細内項目を変更しません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");
        dynamic documentAccessor = document;

        documentAccessor.ItemName = "変更後の商品名";

        (documentAccessor.ItemName as object).Should().Be("変更後の商品名");
        IEnumerable<dynamic> items = documentAccessor.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    [Fact]
    public void 生成された通常MERGEFIELDは明細内の同名項目ではなく通常項目を読み取れます()
    {
        // 固定データは明細2件を通常項目より先に置き、それぞれ異なる値を持たせています。
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");
        dynamic documentAccessor = document;

        (documentAccessor.Code as object).Should().Be("文書全体のコード");
    }

    [Fact]
    public void 生成された通常MERGEFIELDへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");
        dynamic documentAccessor = document;

        documentAccessor.Code = "変更後のコード";

        // 生成getterには依存せず、文書順（明細2件、通常項目）に全ての値を確認します。
        document.MergeFields.Select(it => it.Text).Should().Equal("A001", "B001", "変更後のコード");
    }

    [Fact]
    public void 生成された通常CheckBoxは明細内の同名項目ではなく通常項目を読み取れます()
    {
        // 最初の明細はfalse、通常項目はtrueなので、文書順の先頭を選ぶだけでは一致しません。
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");
        dynamic documentAccessor = document;

        (documentAccessor.Agreement as object).Should().Be(true);
    }

    [Fact]
    public void 生成された通常CheckBoxへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");
        dynamic documentAccessor = document;

        documentAccessor.Agreement = false;

        // 明細2件はfalse・trueを保ち、その後にある通常項目だけfalseへ変わります。
        document.CheckBoxes.Select(it => it.IsChecked).Should().Equal(false, true, false);
    }

    [Fact]
    public void 生成された通常DatePickerは明細内の同名項目ではなく通常項目を読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");
        dynamic documentAccessor = document;

        (documentAccessor.DeliveryDate as object).Should().Be(new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void 生成された通常DatePickerへの書き込みは同名の明細内項目を変更しません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");
        dynamic documentAccessor = document;

        documentAccessor.DeliveryDate = new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero);

        // 文書順に明細2件と通常項目を確認します。
        document.DatePickers.Select(it => it.SelectedDateTime)
            .Should().Equal(
                new DateTimeOffset(2026, 9, 26, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 9, 27, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void 生成された通常MERGEFIELDは明細内の同名項目を除いて通常の文字列ContentControlで代用して読み取れます()
    {
        // 生成元はMERGEFIELDだけ。実行時は通常項目を文字列Content Controlに置き換え、
        // 明細内には元の種類と代替の種類を同名で残しています。両方の検索で明細を除外する必要があります。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingFallbackContentControl.docx");
        dynamic documentAccessor = document;

        (documentAccessor.CustomerName as object).Should().Be("通常の文字列Content Control");
    }

    [Fact]
    public void 生成された通常MERGEFIELDを文字列ContentControlで代用して書き込んでも同名の明細内項目を変更しません()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingFallbackContentControl.docx");
        dynamic documentAccessor = document;

        documentAccessor.CustomerName = "変更後の通常項目";

        // 文字列Content Controlは明細、通常項目の順です。MERGEFIELDは明細内にだけあります。
        document.ContentControls.Select(it => it.Text).Should().Equal("明細の文字列Content Control", "変更後の通常項目");
        document.MergeFields.Select(it => it.Text).Should().Equal("明細のMERGEFIELD");
    }

    [Fact]
    public void 生成された通常文字列ContentControlは明細内の同名項目を除いて通常のMERGEFIELDで代用して読み取れます()
    {
        // 逆向きの代用です。明細内に同名の文字列Content ControlとMERGEFIELDが残っています。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingFallbackMergeField.docx");
        dynamic documentAccessor = document;

        (documentAccessor.CustomerName as object).Should().Be("通常のMERGEFIELD");
    }

    [Fact]
    public void 生成された通常文字列ContentControlをMERGEFIELDで代用して書き込んでも同名の明細内項目を変更しません()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", @"TestData\コード生成\repeatingFallbackMergeField.docx");
        dynamic documentAccessor = document;

        documentAccessor.CustomerName = "変更後の通常項目";

        // MERGEFIELDは明細、通常項目の順です。文字列Content Controlは明細内にだけあります。
        document.MergeFields.Select(it => it.Text).Should().Equal("明細のMERGEFIELD", "変更後の通常項目");
        document.ContentControls.Select(it => it.Text).Should().Equal("明細の文字列Content Control");
    }

    [Fact]
    public void 生成された明細データの変更はReplaceするまで文書へ反映されません()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;
        var data = items.Single();

        data.ItemName = "変更後";

        document.ContentControls["ItemName"].Text.Should().Be("商品A");
    }

    [Fact]
    public void 生成された明細データでMERGEFIELDの文字列を読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.Code as object).Should().Equal("A001", "B001");
    }

    [Fact]
    public void 生成された明細データでチェック状態を読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.Agreement as object).Should().Equal(true, true);
    }

    [Fact]
    public void 生成された明細データで日時を読み取れます()
    {
        using var document = OpenGeneratedDocument(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.DeliveryDate as object).Should().Equal(
            new DateTimeOffset(2026, 9, 26, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 9, 27, 0, 0, 0, TimeSpan.Zero));
    }

    public void Dispose()
    {
        temporaryFiles.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void 生成されたDocument型のMERGEFIELDプロパティから文字列を直接読み取れます()
    {
        using var document = OpenGeneratedDocument(MergeFieldsDocumentFilePath, "MergefieldDocument");

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlから文字列を読み取れます()
    {
        // 生成元はCustomerNameだけを持つMERGEFIELD文書、開く文書は同名の文字列Content Controlです。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>(
                "Open",
                TextContentControlDocumentFilePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlよりMERGEFIELDを優先して読み取ります()
    {
        // 生成元はCustomerNameが1件、開く文書には同名のMERGEFIELDと文字列Content Controlが各1件あります。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>(
                "Open",
                @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("MERGEFIELDの値");
    }

    [Fact]
    public void バックスラッシュを含む名前から生成したMERGEFIELDプロパティで文字列を読み取れます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    BackslashMergeFieldNameDocumentFilePath,
                    options =>
                        options.NameMappings[
                            @"C:\temp customer"] = "SpecialValue"))
            .GeneratedType("バックスラッシュを含むMERGEFIELD名Document")
            .InvokeStaticMethod<Document>(
                "Open",
                BackslashMergeFieldNameDocumentFilePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.SpecialValue;

        tested.Should().Be("株式会社○○");
    }

    [Fact]
    public void 改行を含む名前から生成したMERGEFIELDプロパティで文字列を読み取れます()
    {
        // 既存の固定DOCXをリンクして使用します。名前中のLFは表示用の改行ではなく、
        // w:instrText内で引用符に囲まれた名前Customer\nNameの一部です。
        // 生成コードをコンパイルし、元の名前のまま文書を開いて読み取れることを確認します。
        var filePath = @"TestData\コード生成\名前に改行を含むMERGEFIELD.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\nName"] = "CustomerName"))
            .GeneratedType("名前に改行を含むMERGEFIELDDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    [Fact]
    public void LFを含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // w:tagのval内の文字参照&#10;は、名前の一部であるLFです。
        // 表示内容の改行ではありません。生成コメントと文字列リテラルを壊さず、
        // 元のTagで項目へ到達できることを、生成コードのコンパイルと実行で確認します。
        var filePath = @"TestData\コード生成\LFを含むTagの文字列ContentControl.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\nName"] = "CustomerName"))
            .GeneratedType("LFを含むTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void U2028を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // LF入りの固定DOCXを基に、Tagの文字参照だけをUnicode行区切りの&#x2028;へ変更しています。
        var filePath = @"TestData\コード生成\U2028を含むTagの文字列ContentControl.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\u2028Name"] = "CustomerName"))
            .GeneratedType("U2028を含むTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void U2029を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // U2028入りの固定DOCXを基に、Tagの文字参照だけをUnicode段落区切りの&#x2029;へ変更しています。
        var filePath = @"TestData\コード生成\U2029を含むTagの文字列ContentControl.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\u2029Name"] = "CustomerName"))
            .GeneratedType("U2029を含むTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void U0085を含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // U2028入りの固定DOCXを基に、Tagの文字参照だけを&#x0085;へ変更しています。
        var filePath = @"TestData\コード生成\U0085を含むTagの文字列ContentControl.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\u0085Name"] = "CustomerName"))
            .GeneratedType("U0085を含むTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void LFを含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        // w:tagのvalにLFを含みます。CheckBoxには文字列Content Controlとは別の
        // Document/Dataプロパティの生成処理があるため、その経路を確認します。
        var filePath = @"TestData\コード生成\LFを含むTagのCheckBox.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\nName"] = "Agreement"))
            .GeneratedType("LFを含むTagのCheckBoxDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        bool tested = documentAccessor.Agreement;

        tested.Should().BeTrue();
    }

    [Fact]
    public void CRを含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        // 既存のLF入りCheckBoxの固定データを基に、Tagの文字参照をCRへ変更しています。
        var filePath = @"TestData\コード生成\CRを含むTagのCheckBox.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Agree\rment"] = "Agreement"))
            .GeneratedType("CRを含むTagのCheckBoxDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        bool tested = documentAccessor.Agreement;

        tested.Should().BeTrue();
    }

    [Fact]
    public void LFを含むTagから生成したDatePickerプロパティで日時を読み取れます()
    {
        // w:tagのvalにLFを含みます。日付の表示形式ではなく、
        // DatePickerのDocument/DataプロパティへTagを埋め込む経路を確認します。
        var filePath = @"TestData\コード生成\LFを含むTagのDatePicker.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\nName"] = "DeliveryDate"))
            .GeneratedType("LFを含むTagのDatePickerDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        DateTimeOffset tested = documentAccessor.DeliveryDate;

        tested.Should().Be(new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void CRを含むTagから生成した文字列ContentControlプロパティで文字列を読み取れます()
    {
        // w:tagのvalの文字参照&#13;はCRです。LFとは異なり、
        // 現状は生成コメントだけでなくC#の文字列リテラルにも生の改行が入ります。
        var filePath = @"TestData\コード生成\CRを含むTagの文字列ContentControl.docx";
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    filePath,
                    options => options.NameMappings["Customer\rName"] = "CustomerName"))
            .GeneratedType("CRを含むTagの文字列ContentControlDocument")
            .InvokeStaticMethod<Document>("Open", filePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型のMERGEFIELDプロパティへ文字列を直接書き込めます()
    {
        var savedPath = temporaryFiles.NewFilePath();

        using (var document = OpenGeneratedDocument(MergeFieldsDocumentFilePath, "MergefieldDocument"))
        {
            dynamic documentAccessor = document;

            documentAccessor.CustomerName = "生成後";
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.MergeFields["CustomerName"].Text.Should().Be("生成後");
    }

    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlへ文字列を書き込めます()
    {
        // 生成元はMERGEFIELDですが、開く文書では同名の文字列Content Controlです。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>(
                "Open",
                TextContentControlDocumentFilePath);

        dynamic documentAccessor = document;
        documentAccessor.CustomerName = "生成後";

        document.ContentControls["CustomerName"].Text.Should().Be("生成後");
    }

    [Fact]
    public void MERGEFIELDから生成したプロパティは同名の文字列ContentControlを変更せずMERGEFIELDへ書き込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\単一項目.docx"))
            .GeneratedType("単一項目Document")
            .InvokeStaticMethod<Document>(
                "Open",
                @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        // CustomerNameの両種類が各1件ありますが、生成元と同じMERGEFIELDだけを書き換えます。
        dynamic documentAccessor = document;
        documentAccessor.CustomerName = "変更後";

        document.MergeFields["CustomerName"].Text.Should().Be("変更後");
        document.ContentControls["CustomerName"].Text.Should().Be("Content Controlの値");
    }

    [Fact]
    public void 生成されたDocument型の文字列ContentControlプロパティから文字列を直接読み取れます()
    {
        using var document = OpenGeneratedDocument(TextContentControlDocumentFilePath, "文字列ContentControlDocument");

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDから文字列を読み取れます()
    {
        // 生成元はTagがCustomerNameの文字列Content Controlですが、開く文書では同名のMERGEFIELDです。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                MergeFieldsDocumentFilePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("株式会社○○");
    }

    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDより文字列ContentControlを優先して読み取ります()
    {
        // 生成元はCustomerNameが1件、開く文書には同名のMERGEFIELDと文字列Content Controlが各1件あります。
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        dynamic documentAccessor = document;
        string tested = documentAccessor.CustomerName;

        tested.Should().Be("Content Controlの値");
    }

    [Fact]
    public void 特殊文字を含むTagから生成したプロパティで文字列を読み取れます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    SpecialCharacterTagDocumentFilePath,
                    options =>
                        options.NameMappings[
                            @"C:\temp\""document"] = "SpecialValue"))
            .GeneratedType("引用符とバックスラッシュを含むTagDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                SpecialCharacterTagDocumentFilePath);

        dynamic documentAccessor = document;
        string tested = documentAccessor.SpecialValue;

        tested.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型の文字列ContentControlプロパティへ文字列を直接書き込めます()
    {
        var savedPath = temporaryFiles.NewFilePath();

        using (var document = OpenGeneratedDocument(TextContentControlDocumentFilePath, "文字列ContentControlDocument"))
        {
            dynamic documentAccessor = document;

            documentAccessor.CustomerName = "生成後";
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.ContentControls["CustomerName"].Text.Should().Be("生成後");
    }

    [Fact]
    public void 生成されたDocument型のReplaceは既定で項目欠落時にどの書き込み先も変更しません()
    {
        var generatedAssembly =
            GeneratedCodeInspection.AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(TextContentControlDocumentFilePath));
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
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);

        var replace = () => tested.Replace(new { CustomerName = "変更後の氏名", Agreement = true });

        replace.Should().Throw<DocumentMappingException>();
        tested.ContentControls["CustomerName"].Text.Should().Be("山田太郎");
    }

    [Fact]
    public void 生成されたDocument型のReplaceは既定で通常DatePickerが欠けていれば文字列も変更しません()
    {
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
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
        var documentType = CompileDocumentType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        tested.Replace(new { CustomerName = "変更後の氏名", Agreement = true });

        tested.ContentControls["CustomerName"].Text.Should().Be("変更後の氏名");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと欠けた通常DatePickerを飛ばして文字列を書き込みます()
    {
        var documentType = CompileDocumentType(DatePickerDocumentFilePath, "日付選択ContentControlDocument");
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
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source);

        var replace = () => tested.Replace(new { Address = "変更後の住所" });

        replace.Should().Throw<DocumentMappingException>().WithMessage("*Address*");
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許してもデータに対応しない項目を保持します()
    {
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(MergeFieldsDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        tested.Replace(new { CustomerName = "変更後の氏名" });

        tested.MergeFields["CustomerName"].Text.Should().Be("変更後の氏名");
        tested.MergeFields["Address"].Text.Should().Be("東京都");
    }

    [Fact(Skip = "項目の互換性 02: 後続のRedとして保留。欠落を許すReplaceで書き込み先の種類違いを検証するときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても書き込み先の種類が異なる場合は失敗します()
    {
        var documentType = CompileDocumentType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        using var source = new MemoryStream(File.ReadAllBytes(CheckBoxDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var replace = () => tested.Replace(new { Agreement = "チェック状態ではない値" });

        replace.Should().Throw<DocumentMappingException>();
    }

    [Fact(Skip = "項目の互換性 03: 後続のRedとして保留。欠落を許すReplaceで書き込み先の曖昧さを検証するときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても書き込み先の候補が複数ある場合は失敗します()
    {
        var assembly = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(TextContentControlDocumentFilePath));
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
    [Fact(Skip = "項目の互換性 04: 後続のRedとして保留。欠落を許すReplaceでboolの書き込み先と同名の別種類項目を検出するときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても同名の文字列項目にチェック状態を指定すると失敗します()
    {
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
        using var source = new MemoryStream(File.ReadAllBytes(TextContentControlDocumentFilePath));
        const bool allowMissingTargets = true;
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var replace = () => tested.Replace(new { CustomerName = true });

        replace.Should().Throw<DocumentMappingException>();
    }

    /// <summary>
    /// 欠落を許して開いた文書で、日付の書き込み先と同名の文字列項目がある場合を検証します。
    /// </summary>
    [Fact(Skip = "項目の互換性 05: 後続のRedとして保留。欠落を許すReplaceでDateTimeOffsetの書き込み先と同名の別種類項目を検出するときに解除。")]
    public void 生成されたDocument型のReplaceはOpenで欠落を許しても同名の文字列項目に日付を指定すると失敗します()
    {
        var documentType = CompileDocumentType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");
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
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                MergeFieldsDocumentFilePath);

        dynamic documentAccessor = document;
        documentAccessor.CustomerName = "生成後";

        document.MergeFields["CustomerName"].Text.Should().Be("生成後");
    }

    [Fact]
    public void 文字列ContentControlから生成したプロパティは同名のMERGEFIELDを変更せず文字列ContentControlへ書き込みます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                @"TestData\コード生成\同名のMERGEFIELDとContent Control.docx");

        // CustomerNameの両種類が各1件ありますが、生成元と同じ文字列Content Controlだけを書き換えます。
        dynamic documentAccessor = document;
        documentAccessor.CustomerName = "変更後";

        document.ContentControls["CustomerName"].Text.Should().Be("変更後");
        document.MergeFields["CustomerName"].Text.Should().Be("MERGEFIELDの値");
    }

    [Fact]
    public void 生成されたDocument型のCheckBoxプロパティからチェック状態を直接読み取れます()
    {
        using var document = OpenGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        dynamic documentAccessor = document;
        bool tested = documentAccessor.Agreement;

        tested.Should().BeTrue();
    }

    [Fact]
    public void 生成されたDocument型のReadでCheckBoxを文書データとして読み取れます()
    {
        using var document = OpenGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        dynamic documentAccessor = document;
        var data = documentAccessor.Read();
        bool tested = data.Agreement;

        tested.Should().BeTrue();
    }

    [Fact]
    public void 特殊文字を含むTagから生成したCheckBoxプロパティでチェック状態を読み取れます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    SpecialCharacterCheckBoxTagDocumentFilePath,
                    options =>
                        options.NameMappings[
                            @"C:\temp\""agreement"] = "SpecialAgreement"))
            .GeneratedType("引用符とバックスラッシュを含むTagのCheckBoxDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                SpecialCharacterCheckBoxTagDocumentFilePath);

        dynamic documentAccessor = document;
        bool tested = documentAccessor.SpecialAgreement;

        tested.Should().BeTrue();
    }

    [Fact]
    public void 生成されたDocument型のCheckBoxプロパティへチェック状態を直接書き込めます()
    {
        var savedPath = temporaryFiles.NewFilePath();

        using (var document = OpenGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument"))
        {
            dynamic documentAccessor = document;

            documentAccessor.Agreement = false;
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);

        tested.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    [Fact]
    public void 生成されたDocument型のReplaceで文書データをCheckBoxへ書き込めます()
    {
        using var document = OpenGeneratedDocument(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");
        dynamic documentAccessor = document;
        var data = documentAccessor.Read();

        data.Agreement = false;
        documentAccessor.Replace(data);

        document.CheckBoxes["Agreement"].IsChecked.Should().BeFalse();
    }

    [Fact]
    public void 生成されたDocument型のDatePickerプロパティから日時を直接読み取れます()
    {
        using var document = OpenGeneratedDocument(DatePickerDocumentFilePath, "日付選択ContentControlDocument");

        dynamic documentAccessor = document;
        DateTimeOffset tested = documentAccessor.DeliveryDate;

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

    [Fact]
    public void 特殊文字を含むTagから生成したDatePickerプロパティで日時を読み取れます()
    {
        using var document = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    SpecialCharacterDatePickerTagDocumentFilePath,
                    options =>
                        options.NameMappings[
                            @"C:\temp\""delivery"] = "SpecialDeliveryDate"))
            .GeneratedType("引用符とバックスラッシュを含むTagのDatePickerDocument")
            .InvokeStaticMethod<Document>(
                "Open",
                SpecialCharacterDatePickerTagDocumentFilePath);

        dynamic documentAccessor = document;
        DateTimeOffset tested = documentAccessor.SpecialDeliveryDate;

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

    [Fact]
    public void 生成されたDocument型のDatePickerプロパティへ日時を直接書き込めます()
    {
        var savedPath = temporaryFiles.NewFilePath();
        var value = new DateTimeOffset(
            2026,
            12,
            31,
            0,
            0,
            0,
            TimeSpan.FromHours(9));

        using (var document = OpenGeneratedDocument(DatePickerDocumentFilePath, "日付選択ContentControlDocument"))
        {
            dynamic documentAccessor = document;

            documentAccessor.DeliveryDate = value;
            document.SaveAs(savedPath);
        }

        using var tested = Document.Open(savedPath);
        var actual = tested.DatePickers["DeliveryDate"].SelectedDateTime;

        actual.Should().Be(value);
        actual.Offset.Should().Be(value.Offset);
    }
}
