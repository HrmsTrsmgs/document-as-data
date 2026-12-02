using System.Reflection;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 生成したアセンブリの型とメソッドの契約、および型付き文書を開く際のテンプレート項目の検証を確かめます。
/// </summary>
public sealed class コード生成型構造のテスト
{
    /// <summary>
    /// 文書の基本構造から型やメンバーを生成するための固定テンプレート。
    /// </summary>
    const string BasicStructureDocumentFilePath = @"TestData\コード生成\BasicStructure.docx";
    /// <summary>
    /// 複数種類の名前付き項目をまとめて扱う固定テンプレート。
    /// </summary>
    const string IntegratedDocumentFilePath = @"TestData\コード生成\統合.docx";
    /// <summary>
    /// 文書データ型の文字列プロパティを生成する差し込みフィールド付きテンプレート。
    /// </summary>
    const string MergeFieldDocumentFilePath = @"TestData\コード生成\MERGEFIELD.docx";
    const string SingleMergeFieldDocumentFilePath = @"TestData\コード生成\単一項目.docx";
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
    /// 通常項目に同名の項目が残っていても、セクション自体の不足が DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は同名項目が通常項目に残っていても必要なセクションがなければOpenに失敗します()
    {
        // ItemNameは存在し、Itemsセクションだけがありません。項目名の不足による失敗と区別します。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"))
            .GeneratedType("RepeatingTemplateDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\Itemsセクションだけ不足しItemNameは通常項目に存在.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 明細に同名 Tag があっても、通常の文字列項目が不足した文書を Open が拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は明細内に同名が残っていても通常の文字列ContentControlが不足するとOpenに失敗します()
    {
        // 生成元の通常項目ItemNameだけを除いた文書です。Itemsと各明細の同名項目は残っています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutside.docx"))
            .GeneratedType("RepeatingOutsideDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\通常の文字列ContentControlだけ不足し同名は明細内に存在.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 明細の同名フィールドでは、生成型が要求する通常の差し込みフィールドを補えないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は明細内に同名が残っていても通常のMERGEFIELDが不足するとOpenに失敗します()
    {
        // 生成元の通常項目Codeだけを除いた文書です。Itemsと各明細の同名項目は残っています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideMergeField.docx"))
            .GeneratedType("RepeatingOutsideMergeFieldDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\通常のMERGEFIELDだけ不足し同名は明細内に存在.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 明細のチェックボックスだけが残ったとき、Open が通常項目の不足を検出することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は明細内に同名が残っていても通常のCheckBoxが不足するとOpenに失敗します()
    {
        // 生成元の通常項目Agreementだけを除いた文書です。Itemsと各明細の同名項目は残っています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideCheckBox.docx"))
            .GeneratedType("RepeatingOutsideCheckBoxDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\通常のCheckBoxだけ不足し同名は明細内に存在.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 明細の日付選択項目だけが残ったとき、Open が通常項目の不足を検出することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は明細内に同名が残っていても通常のDatePickerが不足するとOpenに失敗します()
    {
        // 生成元の通常項目DeliveryDateだけを除いた文書です。Itemsと各明細の同名項目は残っています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingOutsideDatePicker.docx"))
            .GeneratedType("RepeatingOutsideDatePickerDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\通常のDatePickerだけ不足し同名は明細内に存在.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 最初の明細にコードがあっても、次の明細に必要な差し込みフィールドがなければ Open が失敗することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は2件目の明細だけMERGEFIELDが不足するとOpenに失敗します()
    {
        // Itemsの各明細には4種類の項目があります。2件目のMERGEFIELDだけを除いており、
        // 1件目に残る同名項目で文書全体の名前検査は通っても、明細単位で不足を検出します。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingKinds.docx"))
            .GeneratedType("RepeatingKindsDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 最初の明細にチェックボックスがあっても、次の明細で不足すると Open が失敗することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は2件目の明細だけCheckBoxが不足するとOpenに失敗します()
    {
        // Itemsの各明細には4種類の項目があります。2件目のCheckBoxだけを除いており、
        // 1件目に残る同名項目で文書全体の名前検査は通っても、明細単位で不足を検出します。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingKinds.docx"))
            .GeneratedType("RepeatingKindsDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\2件目の明細だけCheckBoxが不足.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 最初の明細に日付選択項目があっても、次の明細で不足すると Open が失敗することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は2件目の明細だけDatePickerが不足するとOpenに失敗します()
    {
        // Itemsの各明細には4種類の項目があります。2件目のDatePickerだけを除いており、
        // 1件目に残る同名項目で文書全体の名前検査は通っても、明細単位で不足を検出します。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingKinds.docx"))
            .GeneratedType("RepeatingKindsDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\2件目の明細だけDatePickerが不足.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 一方の明細の商品名だけが差し込みフィールドに置き換わっても、両方の商品名を順に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は一部の明細の文字列ContentControlをMERGEFIELDで代用してOpenできます()
    {
        // 生成元は各明細にItemName・Code・Agreement・DeliveryDateを持ちます。
        // 開く文書は2件目のItemNameだけ種類を置き換え、名前と値を維持しています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingKinds.docx"))
            .GeneratedType("RepeatingKindsDocument");

        using var document = generatedType.InvokeStaticMethod<Document>(
            "Open", @"TestData\コード生成\2件目のItemNameをMERGEFIELDで代用.docx");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 一方の明細のコードだけが文字列 Content Control に置き換わっても、両方のコードを順に読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は一部の明細のMERGEFIELDを文字列ContentControlで代用してOpenできます()
    {
        // 生成元は各明細にItemName・Code・Agreement・DeliveryDateを持ちます。
        // 開く文書は2件目のCodeだけ種類を置き換え、名前と値を維持しています。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingKinds.docx"))
            .GeneratedType("RepeatingKindsDocument");

        using var document = generatedType.InvokeStaticMethod<Document>(
            "Open", @"TestData\コード生成\2件目のCodeを文字列ContentControlで代用.docx");
        dynamic documentAccessor = document;
        IEnumerable<dynamic> items = documentAccessor.Items;

        items.Select(it => it.Code as object).Should().Equal("A001", "B001");
    }

    /// <summary>
    /// テンプレートで定義した繰り返しセクションを欠く文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要な繰り返しセクションが不足するとOpenに失敗します()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"))
            .GeneratedType("RepeatingTemplateDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>("Open", BasicStructureDocumentFilePath);
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// セクションが存在しても、一部の明細に必須の項目がなければ型付きで開けないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は一部の明細で必要な項目が不足するとOpenに失敗します()
    {
        // 生成元はItemNameを持つ1件の明細です。開く文書は2件で、2件目だけItemNameがありません。
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(@"TestData\コード生成\repeatingTemplate.docx"))
            .GeneratedType("RepeatingTemplateDocument");

        var action = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open", @"TestData\コード生成\repeatingMissingItem.docx");
        };

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// テンプレートのファイル名に対応した文書型が生成アセンブリに含まれることを確かめます。
    /// </summary>
    /// <param name="documentFilePath">型の生成元にする固定 Word 文書のパス。</param>
    /// <param name="generatedTypeName">生成アセンブリに含まれるはずの文書型名。</param>
    [Theory]
    [InlineData(BasicStructureDocumentFilePath, "BasicStructureDocument")]
    [InlineData(IntegratedDocumentFilePath, "統合Document")]
    public void 生成されたDocument型はWord文書ファイル名に対応する型名で生成します(
        string documentFilePath,
        string generatedTypeName)
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(documentFilePath))
            .DefinedTypes
            .Select(it => it.Name)
            .Should().Contain(generatedTypeName);
    }

    /// <summary>
    /// 生成した文書型を共通の Document 型として扱えることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型はDocumentを継承します()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    BasicStructureDocumentFilePath))
            .GeneratedType("BasicStructureDocument")
            .Should().BeAssignableTo<Document>();
    }

    /// <summary>
    /// 文書型とともに、テンプレート名に対応する文書全体のデータ型が生成されることを確かめます。
    /// </summary>
    [Fact]
    public void Word文書全体のデータを表す型を生成します()
    {
        GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    BasicStructureDocumentFilePath))
            .DefinedTypes
            .Select(it => it.Name)
            .Should().Contain("BasicStructureData");
    }

    /// <summary>
    /// 文字列項目から生成したデータ型の顧客名が string プロパティであることを確かめます。
    /// </summary>
    /// <param name="documentFilePath">型の生成元にする固定 Word 文書のパス。</param>
    /// <param name="dataTypeName">文字列プロパティを確認する生成データ型名。</param>
    [Theory]
    [InlineData(
        MergeFieldDocumentFilePath,
        "MergefieldData")]
    [InlineData(
        TextContentControlDocumentFilePath,
        "文字列ContentControlData")]
    public void 文字列項目を文書データ型のstringプロパティとして生成します(
        string documentFilePath,
        string dataTypeName)
    {
        var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(documentFilePath))
            .GeneratedType(dataTypeName)
            .GetProperty("CustomerName");

        tested.Should().NotBeNull();
        tested.PropertyType.Should().Be<string>();
    }

    /// <summary>
    /// チェックボックスから生成したデータ型の同意欄が bool プロパティであることを確かめます。
    /// </summary>
    [Fact]
    public void CheckBoxを文書データ型のboolプロパティとして生成します()
    {
        var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath))
            .GeneratedType("チェック済みCheckBoxData")
            .GetProperty("Agreement");

        tested.Should().NotBeNull();
        tested.PropertyType.Should().Be<bool>();
    }

    /// <summary>
    /// 日付選択項目から生成したデータ型の配送日が DateTimeOffset プロパティであることを確かめます。
    /// </summary>
    [Fact]
    public void DatePickerを文書データ型のDateTimeOffsetプロパティとして生成します()
    {
        var tested = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath))
            .GeneratedType("日付選択ContentControlData")
            .GetProperty("DeliveryDate");

        tested.Should().NotBeNull();
        tested.PropertyType.Should().Be<DateTimeOffset>();
    }

    /// <summary>
    /// 生成型に引数なしの非ジェネリックな Read があり、文書全体のデータ型を返すことを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は文書データ型を返すReadメソッドを公開します()
    {
        var generatedAssembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(
                BasicStructureDocumentFilePath));
        var dataType = generatedAssembly.GeneratedType("BasicStructureData");
        var tested = generatedAssembly
            .GeneratedType("BasicStructureDocument")
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly)
            .SingleOrDefault(it =>
                it.Name == "Read" &&
                it.GetParameters().IsEmpty());

        tested.Should().NotBeNull();
        tested.IsGenericMethod.Should().BeFalse();
        tested.ReturnType.Should().Be(dataType);
    }

    /// <summary>
    /// 明細型と文書データ型の名前が同じ場合にも、Read の戻り値が文書全体のデータ型になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReadは明細データ型が同名でも文書全体のデータ型を返します()
    {
        var generatedAssembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(
                @"TestData\コード生成\repeatingTemplate.docx",
                options => options.NameMappings["Items"] = "RepeatingTemplate"));
        var tested = generatedAssembly
            .GeneratedType("RepeatingTemplateDocument")
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly)
            .SingleOrDefault(it =>
                it.Name == "Read" &&
                it.GetParameters().IsEmpty());

        tested.Should().NotBeNull();
        tested.ReturnType.Should().Be(generatedAssembly.GeneratedType("RepeatingTemplateData"));
    }

    /// <summary>
    /// 生成型の Replace が文書全体のデータ型を引数に取り、戻り値を持たないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は文書データ型を受け取るReplaceメソッドを公開します()
    {
        var generatedAssembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(
                BasicStructureDocumentFilePath));
        var dataType = generatedAssembly.GeneratedType("BasicStructureData");
        var tested = generatedAssembly
            .GeneratedType("BasicStructureDocument")
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly)
            .SingleOrDefault(it =>
                it.Name == "Replace" &&
                it.GetParameters().Select(parameter => parameter.ParameterType)
                    .SequenceEqual([dataType]));

        tested.Should().NotBeNull();
        tested.ReturnType.Should().Be(typeof(void));
    }

    /// <summary>
    /// 明細型と文書データ型が同名でも、Replace の引数が文書全体のデータ型になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceは明細データ型が同名でも文書全体のデータ型を受け取ります()
    {
        var generatedAssembly = GeneratedSourceCompiler.Compile(
            [
                .. GeneratedCodeInspection.GenerateSources(
                    @"TestData\コード生成\repeatingTemplate.docx",
                    options => options.NameMappings["Items"] = "RepeatingTemplate"),
                """
                namespace Generated;

                public static class UseDocumentData
                {
                    public static void Replace(RepeatingTemplateDocument document, RepeatingTemplateData data)
                    {
                        document.Replace(data);
                    }
                }
                """
            ]);
        var tested = generatedAssembly.GeneratedType("RepeatingTemplateDocument")
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Single(it => it.Name == "Replace" && it.GetParameters().Length == 1);

        tested.GetParameters()[0].ParameterType.Should().Be(
            generatedAssembly.GeneratedType("RepeatingTemplateData"));
    }

    /// <summary>
    /// パスを受け取る静的な Open の戻り値が、生成した文書型自身であることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は型付きの静的Openと欠落許容のオーバーロードを公開します()
    {
        var documentType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    BasicStructureDocumentFilePath))
            .GeneratedType("BasicStructureDocument");
        var tested = documentType.GetMethod("Open", [typeof(string)]);

        tested.Should().NotBeNull();
        tested.IsStatic.Should().BeTrue();
        tested.ReturnType.Should().Be(documentType);

        var pathOptionName = documentType.GetMethod("Open", [typeof(string), typeof(bool)])?.GetParameters()[1].Name;
        var streamOptionName = documentType.GetMethod("Open", [typeof(Stream), typeof(bool)])?.GetParameters()[1].Name;
        pathOptionName.Should().Be("allowMissingTargets");
        streamOptionName.Should().Be("allowMissingTargets");
    }

    public static TheoryData<string, string[]> DocumentsWithMissingTemplateItems =>
        new()
        {
            { BasicStructureDocumentFilePath, [] },
            { SingleMergeFieldDocumentFilePath, ["CustomerName"] }
        };

    [Theory]
    [MemberData(nameof(DocumentsWithMissingTemplateItems))]
    public void 生成されたDocument型は必須項目が不足するファイルも項目検査を省いて開けます(
        string filePath, string[] expectedFieldNames)
    {
        var documentType = CompileMergeFieldDocumentType();
        const bool allowMissingTargets = true;

        using var tested = documentType.InvokeStaticMethod<Document>("Open", filePath, allowMissingTargets);

        tested.MergeFields.Select(it => it.Name).Should().Equal(expectedFieldNames);
    }

    [Theory]
    [MemberData(nameof(DocumentsWithMissingTemplateItems))]
    public void 生成されたDocument型は必須項目が不足するStreamも項目検査を省いて開けます(
        string filePath, string[] expectedFieldNames)
    {
        var documentType = CompileMergeFieldDocumentType();
        const bool allowMissingTargets = true;
        using var stream = new MemoryStream(File.ReadAllBytes(filePath));

        using var tested = documentType.InvokeStaticMethod<Document>("Open", stream, allowMissingTargets);

        tested.MergeFields.Select(it => it.Name).Should().Equal(expectedFieldNames);
    }

    /// <summary>欠落を許して開く場合も、同名で互換性のない項目を検出します。</summary>
    [Theory]
    [InlineData("AmpersandCheckBox.docx", "R&D.docx", "R&D")]
    [InlineData("LFを含むTagのCheckBox.docx", "名前に改行を含むMERGEFIELD.docx", "Customer\nName")]
    [InlineData("LFを含むTagの文字列ContentControl.docx", "LFを含むTagのCheckBox.docx", "Customer\nName")]
    [InlineData("LFを含むTagの文字列ContentControl.docx", "LFを含むTagのDatePicker.docx", "Customer\nName")]
    public void 生成されたDocument型は欠落を許しても同名の項目が互換性のない種類ならOpenに失敗します(
        string 生成元文書, string 開く文書, string 項目名)
    {
        var documentType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    Path.Combine(@"TestData\コード生成", 生成元文書),
                    options => options.NameMappings[項目名] = "Item"))
            .DefinedTypes.Single(type => type.IsSubclassOf(typeof(Document)));
        const bool allowMissingTargets = true;

        var open = () =>
        {
            using var document = documentType.InvokeStaticMethod<Document>(
                "Open", Path.Combine(@"TestData\コード生成", 開く文書), allowMissingTargets);
        };

        open.Should().Throw<TargetInvocationException>().WithInnerException<DocumentMappingException>();
    }

    [Fact]
    public void 生成されたDocument型はOpenで項目検査を省いてもReadに必要な項目が不足すると失敗します()
    {
        var documentType = CompileMergeFieldDocumentType();
        const bool allowMissingTargets = true;
        using var document = documentType.InvokeStaticMethod<Document>(
            "Open", SingleMergeFieldDocumentFilePath, allowMissingTargets);
        dynamic documentAccessor = document;

        var read = () => { documentAccessor.Read(); };

        read.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void 生成されたDocument型のReplaceはOpenで欠落を許すと存在する通常項目に書き込みます()
    {
        var assembly = GeneratedCodeInspection.AssemblyFrom(
            GeneratedCodeInspection.GenerateSources(MergeFieldDocumentFilePath));
        var documentType = assembly.GeneratedType("MergefieldDocument");
        const bool allowMissingTargets = true;
        using var source = new MemoryStream(File.ReadAllBytes(SingleMergeFieldDocumentFilePath));
        using var tested = documentType.InvokeStaticMethod<Document>("Open", source, allowMissingTargets);

        var data = Activator.CreateInstance(assembly.GeneratedType("MergefieldData"));
        data.Should().NotBeNull();
        dynamic dataAccessor = data;
        dataAccessor.CustomerName = "変更後の氏名";
        dataAccessor.Address = "変更後の住所";
        dynamic documentAccessor = tested;

        documentAccessor.Replace(dataAccessor);

        tested.MergeFields["CustomerName"].Text.Should().Be("変更後の氏名");
    }

    /// <summary>
    /// テンプレートで必要な差し込みフィールドがない文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なMERGEFIELDが不足した文書をOpenすると例外になります()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");

        // 生成元にはCustomerNameとAddressがあり、開く文書には名前付き項目がありません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションによる呼び出しでは、Openの例外がInnerExceptionに入ります。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 項目不足で Open が例外を返した後、同じファイルを排他的に開けることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は項目の検証でOpenに失敗するとファイルを解放します()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");
        using var temporaryFiles = new TemporaryDocumentFiles();
        var filePath = temporaryFiles.NewFilePath();
        File.Copy(BasicStructureDocumentFilePath, filePath);

        // OOXMLとしては正常なので本体のOpenは成功し、その後に生成型の項目検証が失敗します。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>("Open", filePath);
        };

        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
        FluentActions.Invoking(() =>
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }).Should().NotThrow();
    }

    /// <summary>
    /// 不足した差し込みフィールドの種類と、CustomerName・Address の両方が例外の説明に含まれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のOpenで不足したMERGEFIELDの名前と種類を例外メッセージで確認できます()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");

        // 生成元のCustomerNameとAddressがどちらも不足する文書を開きます。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションの外側の例外ではなく、Openが投げた例外のメッセージを確認します。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>()
            .Which.Message.Should().ContainAll("MERGEFIELD", "CustomerName", "Address");
    }

    /// <summary>
    /// 必須の文字列 Content Control がない文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要な文字列ContentControlが不足した文書をOpenすると例外になります()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument");

        // 生成元にはTagがCustomerNameの文字列Content Controlがあり、開く文書にはありません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションによる呼び出しでは、Openの例外がInnerExceptionに入ります。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 文字列項目が不足したとき、例外の説明に項目の種類と Tag の CustomerName が含まれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のOpenで不足した文字列ContentControlのTagと種類を例外メッセージで確認できます()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    TextContentControlDocumentFilePath))
            .GeneratedType("文字列ContentControlDocument");

        // 生成元のTagがCustomerNameの文字列Content Controlが不足する文書を開きます。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションの外側の例外ではなく、Openが投げた例外のメッセージを確認します。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>()
            .Which.Message.Should().ContainAll("文字列Content Control", "CustomerName");
    }

    /// <summary>
    /// 必須のチェックボックスがない文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なCheckBoxが不足した文書をOpenすると例外になります()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath))
            .GeneratedType("チェック済みCheckBoxDocument");

        // 生成元にはTagがAgreementのCheckBoxがあり、開く文書にはありません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションによる呼び出しでは、Openの例外がInnerExceptionに入ります。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// チェックボックスが不足したとき、例外の説明から種類と Agreement の Tag を識別できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のOpenで不足したCheckBoxのTagと種類を例外メッセージで確認できます()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    CheckBoxDocumentFilePath))
            .GeneratedType("チェック済みCheckBoxDocument");

        // 生成元のTagがAgreementのCheckBoxが不足する文書を開きます。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションの外側の例外ではなく、Openが投げた例外のメッセージを確認します。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>()
            .Which.Message.Should().ContainAll("CheckBox", "Agreement");
    }

    /// <summary>
    /// 必須の日付選択項目がない文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なDatePickerが不足した文書をOpenすると例外になります()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath))
            .GeneratedType("日付選択ContentControlDocument");

        // 生成元にはTagがDeliveryDateのDatePickerがあり、開く文書にはありません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションによる呼び出しでは、Openの例外がInnerExceptionに入ります。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 日付選択項目が不足したとき、例外の説明から種類と DeliveryDate の Tag を識別できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のOpenで不足したDatePickerのTagと種類を例外メッセージで確認できます()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    DatePickerDocumentFilePath))
            .GeneratedType("日付選択ContentControlDocument");

        // 生成元のTagがDeliveryDateのDatePickerが不足する文書を開きます。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                BasicStructureDocumentFilePath);
        };

        // リフレクションの外側の例外ではなく、Openが投げた例外のメッセージを確認します。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>()
            .Which.Message.Should().ContainAll("DatePicker", "DeliveryDate");
    }

    /// <summary>
    /// 生成型の Stream 用 Open から、その文書型のインスタンスを取得できることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型はStreamから開けます()
    {
        using var stream = new MemoryStream();
        stream.Write(File.ReadAllBytes(BasicStructureDocumentFilePath));
        stream.Position = 0;
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    BasicStructureDocumentFilePath))
            .GeneratedType("BasicStructureDocument");

        using var tested =
            generatedType.InvokeStaticMethod<Document>("Open", stream);

        tested.GetType().Should().Be(generatedType);
    }

    /// <summary>
    /// 入力ストリームから読んだ値を置き換えて出力ストリームに保存し、再度開いて変更を読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型はStreamだけでReadとReplaceと保存ができます()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");
        using var source = new MemoryStream(File.ReadAllBytes(MergeFieldDocumentFilePath));
        using var document = generatedType.InvokeStaticMethod<Document>("Open", source);
        using var output = new MemoryStream();
        dynamic documentAccessor = document;
        var data = documentAccessor.Read();
        data.CustomerName = "変更後";

        documentAccessor.Replace(data);
        documentAccessor.SaveAs(output);

        output.Position = 0;
        using var saved = generatedType.InvokeStaticMethod<Document>("Open", output);
        dynamic savedAccessor = saved;
        (savedAccessor.Read().CustomerName as object).Should().Be("変更後");
    }

    /// <summary>
    /// パス入力と同様に、必要な差し込みフィールドがない Stream を型付き Open が拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なMERGEFIELDが不足したStreamをOpenすると例外になります()
    {
        using var stream = new MemoryStream();
        stream.Write(File.ReadAllBytes(BasicStructureDocumentFilePath));
        stream.Position = 0;
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(
                    MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");

        // 生成元にはCustomerNameとAddressがあり、Stream上の文書には名前付き項目がありません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>(
                "Open",
                stream);
        };

        // リフレクションによる呼び出しでは、Openの例外がInnerExceptionに入ります。
        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// 必須項目の検証に失敗した後も、入力に渡した Stream を呼び出し側で読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は項目の検証でOpenに失敗しても呼び出し側のStreamを閉じません()
    {
        var generatedType = GeneratedCodeInspection
            .AssemblyFrom(
                GeneratedCodeInspection.GenerateSources(MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");
        using var stream = new MemoryStream(File.ReadAllBytes(BasicStructureDocumentFilePath));

        // 本体で文書を開いた後に生成型の項目検証が失敗しても、借りたStreamの所有権は変わりません。
        var tested = () =>
        {
            using var document = generatedType.InvokeStaticMethod<Document>("Open", stream);
        };

        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
        stream.CanRead.Should().BeTrue();
    }

    /// <summary>
    /// 生成した文書型に、別ソースの partial 宣言で追加したメンバーが組み込まれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は別ファイルのpartial定義と共にコンパイルできます()
    {
        GeneratedSourceCompiler
            .Compile(
                [
                    .. GeneratedCodeInspection.GenerateSources(
                        BasicStructureDocumentFilePath),
                    """
                    namespace Generated;

                    public partial class BasicStructureDocument
                    {
                        public bool AddedByUser => true;
                    }
                    """
                ])
            .GeneratedType("BasicStructureDocument")
            .GetProperty("AddedByUser")
            .Should().NotBeNull();
    }

    static Type CompileMergeFieldDocumentType() =>
        GeneratedCodeInspection
            .AssemblyFrom(GeneratedCodeInspection.GenerateSources(MergeFieldDocumentFilePath))
            .GeneratedType("MergefieldDocument");
}
