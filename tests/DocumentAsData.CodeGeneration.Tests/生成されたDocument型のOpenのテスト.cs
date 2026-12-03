using System.Reflection;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 生成した文書型の Open による項目検証と、ファイル・ストリームの扱いを確かめます。
/// </summary>
public sealed class 生成されたDocument型のOpenのテスト
{
    /// <summary>
    /// 文書の基本構造から型やメンバーを生成するための固定テンプレート。
    /// </summary>
    const string BasicStructureDocumentFilePath = @"TestData\コード生成\BasicStructure.docx";
    /// <summary>
    /// 文書データ型の文字列プロパティを生成する差し込みフィールド付きテンプレート。
    /// </summary>
    const string MergeFieldDocumentFilePath = @"TestData\コード生成\MERGEFIELD.docx";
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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\Itemsセクションだけ不足しItemNameは通常項目に存在.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingOutside.docx", "RepeatingOutsideDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\通常の文字列ContentControlだけ不足し同名は明細内に存在.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingOutsideMergeField.docx", "RepeatingOutsideMergeFieldDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\通常のMERGEFIELDだけ不足し同名は明細内に存在.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingOutsideCheckBox.docx", "RepeatingOutsideCheckBoxDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\通常のCheckBoxだけ不足し同名は明細内に存在.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingOutsideDatePicker.docx", "RepeatingOutsideDatePickerDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\通常のDatePickerだけ不足し同名は明細内に存在.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\2件目の明細だけMERGEFIELDが不足.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\2件目の明細だけCheckBoxが不足.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\2件目の明細だけDatePickerが不足.docx");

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        using var document =
            Open(generatedType, @"TestData\コード生成\2件目のItemNameをMERGEFIELDで代用.docx");
        IEnumerable<dynamic> items = document.Generated.Items;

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        using var document =
            Open(generatedType, @"TestData\コード生成\2件目のCodeを文字列ContentControlで代用.docx");
        IEnumerable<dynamic> items = document.Generated.Items;

        items.Select(it => it.Code as object).Should().Equal("A001", "B001");
    }

    /// <summary>
    /// テンプレートで定義した繰り返しセクションを欠く文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要な繰り返しセクションが不足するとOpenに失敗します()
    {
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");

        var action = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(@"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument");

        var action = () => OpenAndDispose(generatedType, @"TestData\コード生成\repeatingMissingItem.docx");

        action.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
    }

    /// <summary>
    /// テンプレートで必要な差し込みフィールドがない文書を開くと、DocumentMappingException になることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なMERGEFIELDが不足した文書をOpenすると例外になります()
    {
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");

        // 生成元にはCustomerNameとAddressがあり、開く文書には名前付き項目がありません。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");
        using var temporaryFiles = new TemporaryDocumentFiles();
        var filePath = ArrangeFor生成されたDocument型は項目の検証でOpenに失敗するとファイルを解放します(temporaryFiles);

        // OOXMLとしては正常なので本体のOpenは成功し、その後に生成型の項目検証が失敗します。
        var tested = () => OpenAndDispose(generatedType, filePath);

        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
        FluentActions.Invoking(() =>
        {
            using var stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }).Should().NotThrow();
    }

    /// <summary>名前付き項目のない有効な文書を、排他的に開ける一時コピーとして用意します。</summary>
    /// <param name="files">一時ファイルの所有者。</param>
    /// <returns>一時コピーのパス。</returns>
    static string ArrangeFor生成されたDocument型は項目の検証でOpenに失敗するとファイルを解放します(TemporaryDocumentFiles files)
    {
        var filePath = files.NewFilePath();
        File.Copy(BasicStructureDocumentFilePath, filePath);
        return filePath;
    }

    /// <summary>
    /// 不足した差し込みフィールドの種類と、CustomerName・Address の両方が例外の説明に含まれることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型のOpenで不足したMERGEFIELDの名前と種類を例外メッセージで確認できます()
    {
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");

        // 生成元のCustomerNameとAddressがどちらも不足する文書を開きます。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");

        // 生成元にはTagがCustomerNameの文字列Content Controlがあり、開く文書にはありません。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(TextContentControlDocumentFilePath, "文字列ContentControlDocument");

        // 生成元のTagがCustomerNameの文字列Content Controlが不足する文書を開きます。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        // 生成元にはTagがAgreementのCheckBoxがあり、開く文書にはありません。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(CheckBoxDocumentFilePath, "チェック済みCheckBoxDocument");

        // 生成元のTagがAgreementのCheckBoxが不足する文書を開きます。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(DatePickerDocumentFilePath, "日付選択ContentControlDocument");

        // 生成元にはTagがDeliveryDateのDatePickerがあり、開く文書にはありません。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        var generatedType = ArrangeGeneratedType(DatePickerDocumentFilePath, "日付選択ContentControlDocument");

        // 生成元のTagがDeliveryDateのDatePickerが不足する文書を開きます。
        var tested = () => OpenAndDispose(generatedType, BasicStructureDocumentFilePath);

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
        using var stream = ArrangeWritableDocumentStream(BasicStructureDocumentFilePath);
        var generatedType = ArrangeGeneratedType(BasicStructureDocumentFilePath, "BasicStructureDocument");

        using var tested =
            Open(generatedType, stream);

        tested.GetType().Should().Be(generatedType);
    }

    /// <summary>
    /// 入力ストリームから読んだ値を置き換えて出力ストリームに保存し、再度開いて変更を読めることを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型はStreamだけでReadとReplaceと保存ができます()
    {
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");
        using var source = ArrangeDocumentStream(MergeFieldDocumentFilePath);
        using var document = Open(generatedType, source);
        using var output = new MemoryStream();
        var data = document.Generated.Read();
        data.CustomerName = "変更後";

        document.Generated.Replace(data);
        document.Generated.SaveAs(output);

        output.Position = 0;
        using var saved = Open(generatedType, output);
        (saved.Generated.Read().CustomerName as object).Should().Be("変更後");
    }

    /// <summary>
    /// パス入力と同様に、必要な差し込みフィールドがない Stream を型付き Open が拒否することを確かめます。
    /// </summary>
    [Fact]
    public void 生成されたDocument型は必要なMERGEFIELDが不足したStreamをOpenすると例外になります()
    {
        using var stream = ArrangeWritableDocumentStream(BasicStructureDocumentFilePath);
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");

        // 生成元にはCustomerNameとAddressがあり、Stream上の文書には名前付き項目がありません。
        var tested = () => OpenAndDispose(generatedType, stream);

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
        var generatedType = ArrangeGeneratedType(MergeFieldDocumentFilePath, "MergefieldDocument");
        using var stream = ArrangeDocumentStream(BasicStructureDocumentFilePath);

        // 本体で文書を開いた後に生成型の項目検証が失敗しても、借りたStreamの所有権は変わりません。
        var tested = () => OpenAndDispose(generatedType, stream);

        tested.Should().Throw<TargetInvocationException>()
            .WithInnerException<DocumentMappingException>();
        stream.CanRead.Should().BeTrue();
    }

    /// <summary>テンプレートに対応する型付き文書の型を用意します。</summary>
    /// <param name="templatePath">必要な項目を定義する生成元の文書。</param>
    /// <param name="typeName">型付き Open を呼び出す生成型。</param>
    /// <returns>型付き文書の型。</returns>
    static Type ArrangeGeneratedType(string templatePath, string typeName) =>
        GeneratedCodeInspection.CompileTemplate(templatePath).GeneratedType(typeName);

    /// <summary>元のテスト文書を読み取るための入力ストリームを用意します。</summary>
    /// <param name="filePath">ストリームへ読み込む文書パス。</param>
    /// <returns>巻き戻され、拡張可能な容量を持つストリーム。</returns>
    static MemoryStream ArrangeWritableDocumentStream(string filePath)
    {
        var stream = new MemoryStream();
        stream.Write(File.ReadAllBytes(filePath));
        stream.Position = 0;
        return stream;
    }

    /// <summary>元の文書のバイト列を開く入力ストリームを用意します。</summary>
    /// <param name="filePath">ストリームへ読み込む文書パス。</param>
    /// <returns>文書のバイト配列を保持するストリーム。</returns>
    static MemoryStream ArrangeDocumentStream(string filePath) => new(File.ReadAllBytes(filePath));

    /// <summary>実際の生成型が公開する Open を反射で呼び出します。</summary>
    /// <param name="generatedType">呼び出す文書型。</param>
    /// <param name="source">Openに渡すファイルパスまたはストリーム。</param>
    /// <returns>呼び出し側で破棄する型付き文書。</returns>
    static Document Open(Type generatedType, object source) => generatedType.InvokeStaticMethod<Document>("Open", source);

    /// <summary>Openを実行し、予期せず成功した場合にも文書を閉じます。</summary>
    /// <param name="generatedType">呼び出す文書型。</param>
    /// <param name="source">Openに渡すファイルパスまたはストリーム。</param>
    static void OpenAndDispose(Type generatedType, object source)
    {
        using var document = Open(generatedType, source);
    }
}
