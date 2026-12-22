using System.Reflection;
using AwesomeAssertions;
using Microsoft.CSharp.RuntimeBinder;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;
using static Marimo.DocumentAsData.CodeGeneration.Test.テスト補助.GeneratedCodeInspection;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>生成された文書全体のData型による通常項目と繰り返し明細の読み書きを検証します。</summary>
public sealed partial class DocumentWrapperGeneratorのテスト
{
    /// <summary>文書Data型の明細配列が、文書の型付き繰り返しセクションと同じ明細型を使用することを確かめます。</summary>
    [Fact(Skip = "生成Data明細 01: 明細配列の型を生成する工程で有効化する。")]
    public void 生成Dataには型付き繰り返しセクションと同じ明細型のnullable配列を生成します()
    {
        var assembly = CompileTemplate(@"TestData\コード生成\repeatingTemplate.docx");
        var sectionProperty = assembly.GeneratedType("RepeatingTemplateDocument").GetProperty("Items")
            ?? throw new InvalidOperationException("既存の型付き繰り返しセクションが生成されていません。");
        var itemType = sectionProperty.PropertyType.GenericTypeArguments.Single();

        var property = assembly.GeneratedType("RepeatingTemplateData").GetProperty("Items");

        property.Should().NotBeNull();
        property.PropertyType.Should().Be(itemType.MakeArrayType());
        var nullability = new NullabilityInfoContext().Create(property);
        nullability.ReadState.Should().Be(NullabilityState.Nullable);
        nullability.WriteState.Should().Be(NullabilityState.Nullable);
    }

    /// <summary>新しく生成Dataを作る場合、明細は未指定として保持されることを確かめます。</summary>
    [Fact(Skip = "生成Data明細 02: 明細未指定の初期値を確認する工程で有効化する。")]
    public void 生成Dataの繰り返し明細は新規作成時にnullです()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplate");

        ((object?)generated.Data.Items).Should().BeNull();
    }

    /// <summary>通常項目と複数の明細が一つの生成Dataへ格納されることを確認します。</summary>
    [Fact(Skip = "生成Data明細 03: 文書全体のReadへ明細を追加する工程で有効化する。")]
    public void 生成DataのReadで通常項目と繰り返し明細を文書順に読み取れます()
    {
        using var files = new TemporaryDocumentFiles();
        using var generated = ArrangeReportData(files);

        var data = generated.Document.Generated.Read();

        (data.CustomerName as object).Should().Be("文書全体の商品名");
        IEnumerable<dynamic> items = data.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>明細のDataを変更しても、Replace前の文書内容が保持されることを確かめます。</summary>
    [Fact(Skip = "生成Data明細 04: 読み込み後の明細データの独立性を確認する工程で有効化する。")]
    public void 生成Dataの明細を変更してもReplaceするまでは文書に反映されません()
    {
        using var document = ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingItems.docx", "RepeatingItemsDocument");
        var data = document.Generated.Read();

        data.Items[0].ItemName = "変更後";

        document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品A", "商品B");
    }

    /// <summary>読み込んだ明細の値が後から文書を変更しても書き換わらないことを確認します。</summary>
    [Fact(Skip = "生成Data明細 05: Readによる明細の値の確定を確認する工程で有効化する。")]
    public void 生成DataのReadで取得済みの明細はその後の文書変更から独立しています()
    {
        using var document = ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingItems.docx", "RepeatingItemsDocument");
        var data = document.Generated.Read();

        document.RepeatingSections["Items"].Items.First().ContentControls["ItemName"].Text = "変更後";

        IEnumerable<dynamic> items = data.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
    }

    /// <summary>一括Readが明細の文字列ContentControl、MERGEFIELD、CheckBox、DatePickerを読み込むことを確認します。</summary>
    [Fact(Skip = "生成Data明細 06: 4種類の明細項目のReadを確認する工程で有効化する。")]
    public void 生成DataのReadで明細の4種類の項目を一緒に読み取れます()
    {
        using var document = ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingKinds.docx", "RepeatingKindsDocument");

        var data = document.Generated.Read();

        IEnumerable<dynamic> items = data.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
        items.Select(it => it.Code as object).Should().Equal("A001", "B001");
        items.Select(it => it.Agreement as object).Should().Equal(true, true);
        items.Select(it => it.DeliveryDate as object).Should().Equal(
            new DateTimeOffset(2026, 9, 26, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 9, 27, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>文書全体のDataから通常項目と1件の明細を置換し、元の2件から減らせることを確認します。</summary>
    [Fact(Skip = "生成Data明細 07: 生成DataのReplaceへ明細を追加する工程で有効化する。")]
    public void 生成DataのReplaceで通常項目の書き込みと明細の減少を一緒に行えます()
    {
        using var files = new TemporaryDocumentFiles();
        using var generated = ArrangeReportData(files);
        generated.Data.CustomerName = "変更後の顧客名";
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items", item => item.ItemName = "商品C");

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.ContentControls["CustomerName"].Text.Should().Be("変更後の顧客名");
        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品C");
    }

    /// <summary>文書全体のDataから複数の新しい明細を渡すと、元の2件から3件に増やせることを確認します。</summary>
    [Fact(Skip = "生成Data明細 08: 生成Dataによる明細の増加を確認する工程で有効化する。")]
    public void 生成DataのReplaceで明細を増やして指定した順に書き込めます()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingItems.docx", "RepeatingItems");
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items",
            item => item.ItemName = "商品C",
            item => item.ItemName = "商品D",
            item => item.ItemName = "商品E");

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品C", "商品D", "商品E");
    }

    /// <summary>型付き文書Dataを使う既存の呼び出し方で、明細を指定しなければ通常項目だけが更新されることを確認します。</summary>
    [Fact(Skip = "生成Data明細 09: nullによる未指定明細の互換性を確認する工程で有効化する。")]
    public void 生成DataのReplaceで明細を未指定にすると通常項目だけを更新します()
    {
        using var files = new TemporaryDocumentFiles();
        using var generated = ArrangeReportData(files);
        generated.Data.CustomerName = "変更後の顧客名";

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.ContentControls["CustomerName"].Text.Should().Be("変更後の顧客名");
        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品A", "商品B");
    }

    /// <summary>明示した空配列は0件への置換要求となり、通常項目も明細も変更されずに拒否されることを確認します。</summary>
    [Fact(Skip = "生成Data明細 10: 空配列による置換の事前拒否を確認する工程で有効化する。")]
    public void 生成DataのReplaceは空の明細配列をArgumentExceptionで拒否して文書を変更しません()
    {
        using var files = new TemporaryDocumentFiles();
        using var generated = ArrangeReportData(files);
        generated.Data.CustomerName = "変更後の顧客名";
        generated.Data.Items = ArrangeDetailRows(generated.Document, "Items");

        var replace = () => { generated.Document.Generated.Replace(generated.Data); };

        replace.Should().Throw<ArgumentException>();
        generated.Document.ContentControls["CustomerName"].Text.Should().Be("文書全体の商品名");
        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品A", "商品B");
    }

    /// <summary>タグが異なる二つの繰り返しセクションの値をそれぞれの明細配列に格納することを確かめます。</summary>
    [Fact(Skip = "生成Data明細 11: 複数セクションのReadを確認する工程で有効化する。")]
    public void 生成DataのReadで複数の繰り返しセクションを別々の明細配列として読み取れます()
    {
        using var document = ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingSections.docx", "RepeatingSectionsDocument");

        var data = document.Generated.Read();

        IEnumerable<dynamic> items = data.Items;
        IEnumerable<dynamic> options = data.Options;
        items.Select(it => it.ItemName as object).Should().Equal("商品A");
        options.Select(it => it.OptionName as object).Should().Equal("オプションA");
    }

    /// <summary>別々に用意したセクションの明細配列を一度のReplaceで書き込めることを確かめます。</summary>
    [Fact(Skip = "生成Data明細 12: 複数セクションのReplaceを確認する工程で有効化する。")]
    public void 生成DataのReplaceで複数の繰り返しセクションをそれぞれ置き換えられます()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingSections.docx", "RepeatingSections");
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items", item => item.ItemName = "商品B");
        generated.Data.Options = ArrangeDetailRows(
            generated.Document, "Options", item => item.OptionName = "オプションB");

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品B");
        generated.Document.RepeatingSections["Options"].Items.Select(it => it.ContentControls["OptionName"].Text)
            .Should().Equal("オプションB");
    }

    /// <summary>セクション名と明細項目名の名前変換後も、元のタグに対応する値を読み取れることを確認します。</summary>
    [Fact(Skip = "生成Data明細 13: 明細の生成名変更時のReadを確認する工程で有効化する。")]
    public void 生成DataのReadは改名した明細配列と項目に元のタグの値を入れます()
    {
        using var document = ArrangeGeneratedDocument(
            @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplateDocument",
            configure: options =>
            {
                options.NameMappings["Items"] = "Lines";
                options.NameMappings["ItemName"] = "Name";
            });

        var data = document.Generated.Read();

        IEnumerable<dynamic> items = data.Lines;
        items.Select(it => it.Name as object).Should().Equal("商品A");
    }

    /// <summary>セクション名と明細項目名の名前変換後も、実際のタグを持つ文書に書き込めることを確認します。</summary>
    [Fact(Skip = "生成Data明細 14: 明細の生成名変更時のReplaceを確認する工程で有効化する。")]
    public void 生成DataのReplaceは改名した明細配列と項目を元のタグへ書き込みます()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingTemplate.docx", "RepeatingTemplate",
            configure: options =>
            {
                options.NameMappings["Items"] = "Lines";
                options.NameMappings["ItemName"] = "Name";
            });
        generated.Data.Lines = ArrangeDetailRows(
            generated.Document, "Lines", item => item.Name = "商品B");

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品B");
    }

    /// <summary>テンプレートの片方のセクションだけが存在しない文書でも、欠落許容時は存在するセクションを置換します。</summary>
    [Fact(Skip = "生成Data明細 15: 欠落セクションを許容するReplaceを確認する工程で有効化する。")]
    public void 生成DataのReplaceは欠落許容時に存在する繰り返しセクションだけを書き換えます()
    {
        using var generated = ArrangeDataForMissingTargets(
            "repeatingSections", "RepeatingSections", "repeatingTemplate");
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items", item => item.ItemName = "商品B");
        generated.Data.Options = ArrangeDetailRows(
            generated.Document, "Options", item => item.OptionName = "オプションB");

        generated.Document.Generated.Replace(generated.Data);

        generated.Document.RepeatingSections.Should().ContainSingle().Which.Items.Single()
            .ContentControls["ItemName"].Text.Should().Be("商品B");
    }

    /// <summary>欠落許容時は同じセクションでも明細ごとに存在する項目を置換し、欠落項目を追加しません。</summary>
    [Fact(Skip = "生成Data明細 16: 明細内の欠落を許容するReplaceを確認する工程で有効化する。")]
    public void 生成DataのReplaceは欠落許容時に存在する明細内の項目だけを書き換えます()
    {
        using var generated = ArrangeDataForMissingTargets(
            "repeatingTemplate", "RepeatingTemplate", "repeatingMissingItem");
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items",
            item => item.ItemName = "商品C",
            item => item.ItemName = "商品D");

        generated.Document.Generated.Replace(generated.Data);

        var items = generated.Document.RepeatingSections["Items"].Items;
        items.Should().HaveCount(2);
        items.First().ContentControls["ItemName"].Text.Should().Be("商品C");
        items.Last().ContentControls.Should().BeEmpty();
    }

    /// <summary>欠落許容で開けても、必要なセクションが存在しなければ文書全体のReadは失敗します。</summary>
    [Fact(Skip = "生成Data明細 17: 欠落セクションのRead失敗を確認する工程で有効化する。")]
    public void 生成DataのReadは欠落許容時も必要な繰り返しセクションがないと失敗します()
    {
        using var generated = ArrangeDataForMissingTargets(
            "repeatingSections", "RepeatingSections", "repeatingTemplate");
        using var complete = generated.Document.GetType().InvokeStaticMethod<Document>(
            "Open", @"TestData\コード生成\repeatingSections.docx", true);
        var completeData = complete.Generated.Read();
        IEnumerable<dynamic> options = completeData.Options;
        options.Select(it => it.OptionName as object).Should().Equal("オプションA");
        generated.Document.RepeatingSections.Select(it => it.Tag).Should().Equal("Items");

        var read = () => { generated.Document.Generated.Read(); };

        // 欠落したセクションに対する例外型は未確定です。同じ生成型の完全な文書では
        // 読み込めることを確認した上で、RuntimeBinderExceptionとNotImplementedExceptionを除外します。
        var exception = read.Should().Throw<Exception>().Which;
        exception.Should().NotBeAssignableTo<RuntimeBinderException>();
        exception.Should().NotBeAssignableTo<NotImplementedException>();
    }

    /// <summary>欠落許容で開けても、明細の必要な項目が不足すると文書全体のReadは失敗します。</summary>
    [Fact(Skip = "生成Data明細 18: 明細内の欠落を検出するReadを確認する工程で有効化する。")]
    public void 生成DataのReadは欠落許容時も必要な明細項目がないと失敗します()
    {
        using var generated = ArrangeDataForMissingTargets(
            "repeatingTemplate", "RepeatingTemplate", "repeatingMissingItem");
        using var complete = generated.Document.GetType().InvokeStaticMethod<Document>(
            "Open", @"TestData\コード生成\repeatingItems.docx", true);
        var completeData = complete.Generated.Read();
        IEnumerable<dynamic> items = completeData.Items;
        items.Select(it => it.ItemName as object).Should().Equal("商品A", "商品B");
        var incompleteItems = generated.Document.RepeatingSections["Items"].Items;
        incompleteItems.Should().HaveCount(2);
        incompleteItems.First().ContentControls["ItemName"].Text.Should().Be("商品A");
        incompleteItems.Last().ContentControls.Should().BeEmpty();

        var read = () => { generated.Document.Generated.Read(); };

        read.Should().Throw<InvalidOperationException>();
    }

    /// <summary>後から処理するセクションの明細が空の場合にも、別のセクションの変更が始まる前に拒否されることを確かめます。</summary>
    [Fact(Skip = "生成Data明細 19: 複数セクションに対する空配列の事前拒否を確認する工程で有効化する。")]
    public void 生成DataのReplaceは後の繰り返しセクションの明細が空なら先のセクションも変更しません()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingSections.docx", "RepeatingSections");
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items", item => item.ItemName = "商品B");
        generated.Data.Options = ArrangeDetailRows(generated.Document, "Options");

        var replace = () => { generated.Document.Generated.Replace(generated.Data); };

        replace.Should().Throw<ArgumentException>();
        generated.Document.RepeatingSections["Items"].Items.Select(it => it.ContentControls["ItemName"].Text)
            .Should().Equal("商品A");
        generated.Document.RepeatingSections["Options"].Items.Select(it => it.ContentControls["OptionName"].Text)
            .Should().Equal("オプションA");
    }

    /// <summary>明細配列を指定しても、通常項目と明細内の同名項目を暗黙に区別せず重複として拒否する契約が維持されることを確認します。</summary>
    [Fact(Skip = "生成Data明細 20: 明細を指定した場合の既存の同名検索契約を確認する工程で有効化する。")]
    public void 生成DataのReplaceは明細配列を指定しても通常項目と明細内の同名項目を重複として拒否します()
    {
        using var generated = ArrangeGeneratedDocumentWithData(
            @"TestData\コード生成\repeatingOutside.docx", "RepeatingOutside");
        generated.Data.ItemName = "変更後の通常項目";
        generated.Data.Items = ArrangeDetailRows(
            generated.Document, "Items", item => item.ItemName = "商品C");

        var replace = () => { generated.Document.Generated.Replace(generated.Data); };

        replace.Should().Throw<InvalidOperationException>();
    }

    /// <summary>通常項目のCustomerName、繰り返し明細のItemNameが異なるタグを持つ文書と対応する生成Dataを用意します。</summary>
    /// <param name="files">一時テンプレートを管理する所有者。</param>
    /// <returns>生成した文書と新規の生成Data。</returns>
    static GeneratedDocumentWithData ArrangeReportData(TemporaryDocumentFiles files)
    {
        var template = ArrangeTemplateWithOutsideItem(files, "CustomerName");
        return ArrangeGeneratedDocumentWithData(
            template, "Report", ArrangeTemporaryDocumentMappings(template, "Report"));
    }

    /// <summary>生成元にあるセクションまたは内側の項目が欠落した文書を欠落許容で開き、その生成Dataを用意します。</summary>
    /// <param name="templateName">コード生成元の文書ファイル名の本体。</param>
    /// <param name="generatedName">生成文書型とData型の共通部分。</param>
    /// <param name="documentName">欠落のある検証用の文書ファイル名の本体。</param>
    /// <returns>生成した文書と新規の生成Data。</returns>
    static GeneratedDocumentWithData ArrangeDataForMissingTargets(
        string templateName, string generatedName, string documentName)
    {
        var assembly = CompileTemplate($@"TestData\コード生成\{templateName}.docx");
        var data = assembly.CreateData(generatedName + "Data");
        var document = assembly.GeneratedType(generatedName + "Document").InvokeStaticMethod<Document>(
            "Open", $@"TestData\コード生成\{documentName}.docx", true);
        return new(document, data);
    }

    /// <summary>既存の型付きセクションが公開する明細型の配列に、新規の明細データを用意します。</summary>
    /// <param name="document">明細型を公開する生成文書。</param>
    /// <param name="sectionName">文書型から生成されたセクションのプロパティ名。</param>
    /// <param name="initializers">明細1件ずつの初期化操作。空なら要素を持たない配列を作ります。</param>
    /// <returns>生成明細型の配列。</returns>
    static dynamic ArrangeDetailRows(Document document, string sectionName, params Action<dynamic>[] initializers)
    {
        var sectionProperty = document.GetType().GetProperty(sectionName)
            ?? throw new InvalidOperationException("指定した型付き繰り返しセクションが生成されていません。");
        var itemType = sectionProperty.PropertyType.GenericTypeArguments.Single();
        var items = Array.CreateInstance(itemType, initializers.Length);
        for (var index = 0; index < initializers.Length; index++)
        {
            var item = Activator.CreateInstance(itemType)
                ?? throw new InvalidOperationException("生成明細型の既定インスタンスを作成できません。");
            initializers[index](item);
            items.SetValue(item, index);
        }
        return items;
    }
}
