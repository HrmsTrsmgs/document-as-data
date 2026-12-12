using System.Reflection;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 生成した文書型とデータ型の公開契約を検証します。
/// </summary>
public sealed partial class DocumentWrapperGeneratorのテスト
{
    /// <summary>文書データ型の文字列プロパティを生成する差し込みフィールド付きテンプレート。</summary>
    const string MergeFieldDocumentFilePath = @"TestData\コード生成\MERGEFIELD.docx";

    /// <summary>生成元の差し込みフィールドのうち顧客名だけを持つ検証先。</summary>
    const string SingleMergeFieldDocumentFilePath = @"TestData\コード生成\単一項目.docx";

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
        GeneratedCodeInspection.CompileTemplate(documentFilePath)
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
        GeneratedCodeInspection.CompileTemplate(BasicStructureDocumentFilePath)
            .GeneratedType("BasicStructureDocument")
            .Should().BeAssignableTo<Document>();
    }

    /// <summary>
    /// 文書型とともに、テンプレート名に対応する文書全体のデータ型が生成されることを確かめます。
    /// </summary>
    [Fact]
    public void Word文書全体のデータを表す型を生成します()
    {
        GeneratedCodeInspection.CompileTemplate(BasicStructureDocumentFilePath)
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
        MergeFieldsDocumentFilePath,
        "MergefieldData")]
    [InlineData(
        TextContentControlDocumentFilePath,
        "文字列ContentControlData")]
    public void 文字列項目を文書データ型のstringプロパティとして生成します(
        string documentFilePath,
        string dataTypeName)
    {
        var tested =
            GeneratedCodeInspection.CompileTemplate(documentFilePath)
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
        var tested =
            GeneratedCodeInspection.CompileTemplate(CheckBoxDocumentFilePath)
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
        var tested =
            GeneratedCodeInspection.CompileTemplate(DatePickerDocumentFilePath)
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
        var generatedAssembly =
            GeneratedCodeInspection.CompileTemplate(BasicStructureDocumentFilePath);
        var dataType = generatedAssembly.GeneratedType("BasicStructureData");
        var tested = generatedAssembly.GeneratedType("BasicStructureDocument").DeclaredInstanceMethods("Read")
            .SingleOrDefault(it => it.GetParameters().IsEmpty());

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
        var generatedAssembly =
            GeneratedSourceCompiler.Compile(
                DocumentWrapperGenerator.GenerateSources(
                    @"TestData\コード生成\repeatingTemplate.docx",
                    options => options.NameMappings["Items"] = "RepeatingTemplate"));
        var tested = generatedAssembly.GeneratedType("RepeatingTemplateDocument").DeclaredInstanceMethods("Read")
            .SingleOrDefault(it => it.GetParameters().IsEmpty());

        tested.Should().NotBeNull();
        tested.ReturnType.Should().Be(generatedAssembly.GeneratedType("RepeatingTemplateData"));
    }

    /// <summary>
    /// 生成型の Replace が文書全体のデータ型を引数に取り、戻り値を持たないことを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は文書データ型を受け取るReplaceメソッドを公開します()
    {
        var generatedAssembly =
            GeneratedCodeInspection.CompileTemplate(BasicStructureDocumentFilePath);
        var dataType = generatedAssembly.GeneratedType("BasicStructureData");
        var tested = generatedAssembly.GeneratedType("BasicStructureDocument").DeclaredInstanceMethods("Replace")
            .SingleOrDefault(it => it.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual([dataType]));

        tested.Should().NotBeNull();
        tested.ReturnType.Should().Be(typeof(void));
    }

    /// <summary>
    /// 明細型と文書データ型が同名でも、Replace の引数が文書全体のデータ型になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のReplaceは明細データ型が同名でも文書全体のデータ型を受け取ります()
    {
        var generatedAssembly =
            GeneratedSourceCompiler.Compile(
                [
                    .. DocumentWrapperGenerator.GenerateSources(
                        @"TestData\コード生成\repeatingTemplate.docx",
                        options => options.NameMappings["Items"] = "RepeatingTemplate"),
                    ArrangeFor生成されたDocument型のReplaceは明細データ型が同名でも文書全体のデータ型を受け取ります()
                ]);
        var tested = generatedAssembly.GeneratedType("RepeatingTemplateDocument").DeclaredInstanceMethods("Replace")
            .Single(it => it.GetParameters().Length == 1);

        tested.GetParameters().Single().ParameterType.Should().Be(
            generatedAssembly.GeneratedType("RepeatingTemplateData"));
    }

    /// <summary>文書データ型を引数にする Replace を呼ぶ利用側コードを用意します。</summary>
    /// <returns>生成ソースと一緒にコンパイルする利用側コード。</returns>
    static string ArrangeFor生成されたDocument型のReplaceは明細データ型が同名でも文書全体のデータ型を受け取ります() =>
        """
        namespace Generated;

        public static class UseDocumentData
        {
            public static void Replace(RepeatingTemplateDocument document, RepeatingTemplateData data)
            {
                document.Replace(data);
            }
        }
        """;

    /// <summary>
    /// パスを受け取る静的な Open の戻り値が、生成した文書型自身であることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は型付きの静的Openと欠落許容のオーバーロードを公開します()
    {
        var documentType = GeneratedCodeInspection.CompileTemplate(BasicStructureDocumentFilePath)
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
        var documentType = ArrangeMergeFieldDocumentType();
        const bool allowMissingTargets = true;

        using var tested = documentType.InvokeStaticMethod<Document>("Open", filePath, allowMissingTargets);

        tested.MergeFields.Select(it => it.Name).Should().Equal(expectedFieldNames);
    }

    [Theory]
    [MemberData(nameof(DocumentsWithMissingTemplateItems))]
    public void 生成されたDocument型は必須項目が不足するStreamも項目検査を省いて開けます(
        string filePath, string[] expectedFieldNames)
    {
        var documentType = ArrangeMergeFieldDocumentType();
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
        var documentType =
            GeneratedCodeInspection.CompileTemplate(
                    Path.Combine(@"TestData\コード生成", 生成元文書),
                    options => options.NameMappings[項目名] = "Item")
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
        var documentType = ArrangeMergeFieldDocumentType();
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
        var assembly = GeneratedCodeInspection.CompileTemplate(MergeFieldDocumentFilePath);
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
    /// 生成した文書型に、別ソースの partial 宣言で追加したメンバーが組み込まれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は別ファイルのpartial定義と共にコンパイルできます()
    {
        GeneratedSourceCompiler
            .Compile(
                [
                    .. DocumentWrapperGenerator.GenerateSources(
                        BasicStructureDocumentFilePath),
                    ArrangeFor生成されたDocument型は別ファイルのpartial定義と共にコンパイルできます()
                ])
            .GeneratedType("BasicStructureDocument")
            .GetProperty("AddedByUser")
            .Should().NotBeNull();
    }

    /// <summary>別ファイルとして追加する partial 宣言のソースを用意します。</summary>
    /// <returns>生成ソースと一緒にコンパイルする利用側コード。</returns>
    static string ArrangeFor生成されたDocument型は別ファイルのpartial定義と共にコンパイルできます() =>
        """
        namespace Generated;

        public partial class BasicStructureDocument
        {
            public bool AddedByUser => true;
        }
        """;

    /// <summary>差し込みフィールドを持つ固定文書から生成した文書型を用意します。</summary>
    /// <returns>欠落を許すOpenの検証に使用する文書型。</returns>
    static Type ArrangeMergeFieldDocumentType() =>
        GeneratedCodeInspection.CompileTemplate(MergeFieldDocumentFilePath)
            .GeneratedType("MergefieldDocument");
}
