using System.Runtime.CompilerServices;

using AwesomeAssertions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Marimo.DocumentAsData.Test.TestDocuments;
using Marimo.DocumentAsData.Test.テスト補助;
using Word2013 = DocumentFormat.OpenXml.Office2013.Word;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test;

/// <summary>繰り返し明細と利用側のデータ型との対応、件数変更を含む置換、および保存後の明細構造を検証します。</summary>
public class RepeatingSectionのテスト
{
    /// <summary>文書を生かしたままでも、削除済み明細のフィールドは強参照を手放すと回収されることを確認します。</summary>
    [Fact]
    public void 削除した明細のMERGEFIELDは参照を手放すと回収されます()
    {
        using var document = Document.Open(Path.Combine("TestData", "明細に4種類の項目.docx"));
        var section = document.RepeatingSections["Items"];
        var field = SecondDetailFieldReference(section);

        section.Replace<CodeData>([new() { Code = "A" }]);
        CollectPendingObjects();

        field.IsAlive.Should().BeFalse();
        GC.KeepAlive(document);
    }

    /// <summary>二件目のフィールドを呼び出し元へ強参照として返さずに観測できるようにします。</summary>
    /// <param name="section">二件目にCodeを持つセクション。</param>
    /// <returns>二件目のCodeへの弱参照。</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference SecondDetailFieldReference(RepeatingSection section) =>
        new(section.Items[1].MergeFields["Code"]);

    /// <summary>強参照を失ったオブジェクトを回収し、ファイナライザーの終了も待ちます。</summary>
    static void CollectPendingObjects()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>明細が一件だけの文書でも、Itemsコレクションにその一件が含まれることを確認します。</summary>
    [Fact]
    public void Itemsは明細が1件でもコレクションとして取得できます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションのContent Control.docx"));

        document.RepeatingSections["Items"].Items.Should().ContainSingle();
    }

    /// <summary>セクションの内外に同名項目があっても、Readが「商品A」「商品B」の二つを明細順に返すことを確認します。</summary>
    [Fact]
    public void Readは明細ごとに自作クラスへ対応付けて文書順に読み取ります()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細の内外に同じTag.docx"));

        document.RepeatingSections["Items"].Read<ItemData>()
            .Select(it => it.ItemName)
            .Should().Equal("商品A", "商品B");
    }

    /// <summary>プロパティ名とTagが異なるとき、属性で指定したItemNameから各明細の商品名を読み取れることを確認します。</summary>
    [Fact]
    public void Readは属性で指定した明細内のTagを使用します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));

        document.RepeatingSections["Items"].Read<NamedItemData>()
            .Select(it => it.Name)
            .Should().Equal("商品A", "商品B");
    }

    /// <summary>いずれかの明細に対応する項目がないと、Readの結果を列挙した時点でInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void Readはある明細で必要な項目が不足すると失敗します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションの明細に項目が不足.docx"));

        using var rows = document.RepeatingSections["Items"].Read<ItemData>().GetEnumerator();

        rows.MoveNext().Should().BeTrue();
        rows.Current.ItemName.Should().Be("商品A");

        var action = () => rows.MoveNext();

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>呼び出し時の明細だけを対象にし、列挙時の値を取得することを確認します。</summary>
    [Fact]
    public void Readは呼び出し時の明細から列挙時の値を取得します()
    {
        using var document = Document.Open(Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));
        var section = document.RepeatingSections["Items"];
        var selected = section.Read<ItemData>();

        section.Replace<ItemData>([new() { ItemName = "変更A" }, new() { ItemName = "変更B" }, new() { ItemName = "追加C" }]);

        selected.Select(it => it.ItemName).Should().Equal("変更A", "変更B");
        section.Read<ItemData>().Select(it => it.ItemName).Should().Equal("変更A", "変更B", "追加C");
    }

    /// <summary>型付き明細を公開APIから文書順に列挙できることを確認します。</summary>
    [Fact]
    public void 型付き明細は元の文書順に列挙できます()
    {
        using var document = Document.Open(Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));
        var typed = new RepeatingSection<ItemData>(document.RepeatingSections["Items"]);

        typed.Select(it => it.ItemName).Should().Equal("商品A", "商品B");
    }

    /// <summary>型付きの置換が元文書のセクションに反映されることを確認します。</summary>
    [Fact]
    public void 型付き明細を置き換えると元文書の明細が更新されます()
    {
        using var document = Document.Open(Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));
        var section = document.RepeatingSections["Items"];
        var typed = new RepeatingSection<ItemData>(section);

        typed.Replace([new() { ItemName = "商品C" }]);

        section.Read<ItemData>().Select(it => it.ItemName).Should().Equal("商品C");
    }

    /// <summary>二件の明細を入力順に置き換えても、セクション外の同じTagの値は元のままであることを確認します。</summary>
    [Fact]
    public void Replaceは同じ件数の明細を順番に変更しセクション外の項目を保持します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細の内外に同じTag.docx"));

        document.RepeatingSections["Items"].Replace<ItemData>(
            [new() { ItemName = "商品C" }, new() { ItemName = "商品D" }]);

        document.ContentControls.Select(it => it.Text)
            .Should().Equal("文書全体の商品名", "商品C", "商品D");
    }

    /// <summary>属性で別名を指定したプロパティから、各明細のItemNameに「商品C」「商品D」を順に書き込めることを確認します。</summary>
    [Fact]
    public void Replaceは属性で指定した明細内のTagへ書き込みます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));

        document.RepeatingSections["Items"].Replace<NamedItemData>(
            [new() { Name = "商品C" }, new() { Name = "商品D" }]);

        document.ContentControls.Select(it => it.Text).Should().Equal("商品C", "商品D");
    }

    /// <summary>二件の行データから、各明細の差し込み項目CodeにC001、D001を順に書き込めることを確認します。</summary>
    [Fact]
    public void Replaceは明細内のMERGEFIELDへ対応するプロパティを書き込みます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細に4種類の項目.docx"));

        document.RepeatingSections["Items"].Replace<CodeData>(
            [new() { Code = "C001" }, new() { Code = "D001" }]);

        document.RepeatingSections["Items"].Items.Select(it => it.MergeFields["Code"].Text)
            .Should().Equal("C001", "D001");
    }

    /// <summary>二件の行データのbool値が、それぞれの明細のチェック状態にfalse、trueの順で反映されることを確認します。</summary>
    [Fact]
    public void Replaceは明細内のチェックボックスへboolプロパティを書き込みます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細に4種類の項目.docx"));

        document.RepeatingSections["Items"].Replace<AgreementData>(
            [new() { Agreement = false }, new() { Agreement = true }]);

        document.RepeatingSections["Items"].Items.Select(it => it.CheckBoxes["Agreement"].IsChecked)
            .Should().Equal(false, true);
    }

    /// <summary>二件の行データに指定した日時が、各明細の日付選択欄に同じ順で反映されることを確認します。</summary>
    [Fact]
    public void Replaceは明細内の日付選択へ日時プロパティを書き込みます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "明細に4種類の項目.docx"));

        document.RepeatingSections["Items"].Replace<DeliveryData>(
            [
                new() { DeliveryDate = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero) },
                new() { DeliveryDate = new(2026, 10, 2, 0, 0, 0, TimeSpan.Zero) }
            ]);

        document.RepeatingSections["Items"].Items.Select(it => it.DatePickers["DeliveryDate"].SelectedDateTime)
            .Should().Equal(
                new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 10, 2, 0, 0, 0, TimeSpan.Zero));
    }

    /// <summary>一件のセクションに二件のデータを渡すと明細が増え、両方の商品名を順に読めることを確認します。</summary>
    [Fact]
    public void Replaceは入力データに合わせて明細を増やします()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションのContent Control.docx"));

        document.RepeatingSections["Items"].Replace<ItemData>(
            [new() { ItemName = "商品C" }, new() { ItemName = "商品D" }]);

        document.RepeatingSections["Items"].Read<ItemData>()
            .Select(it => it.ItemName).Should().Equal("商品C", "商品D");
    }

    /// <summary>二件のセクションに一件のデータを渡すと、読み戻せる明細が「商品C」の一件になることを確認します。</summary>
    [Fact]
    public void Replaceは入力データに合わせて明細を減らします()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));

        document.RepeatingSections["Items"].Replace<ItemData>([new() { ItemName = "商品C" }]);

        document.RepeatingSections["Items"].Read<ItemData>()
            .Select(it => it.ItemName).Should().Equal("商品C");
    }

    /// <summary>置換後に同じセクションから二件目だけを編集し、一件目を保持したまま再度読み取れることを確認します。</summary>
    [Fact]
    public void Replace後も同じセクションから明細を取得して再度変更できます()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションのContent Control.docx"));
        var tested = document.RepeatingSections["Items"];

        tested.Replace<ItemData>([new() { ItemName = "商品C" }, new() { ItemName = "商品D" }]);
        tested.Items[1].ContentControls["ItemName"].Text = "商品E";

        tested.Read<ItemData>().Select(it => it.ItemName).Should().Equal("商品C", "商品E");
    }

    /// <summary>二件に増やした明細をストリームへ保存し、開き直しても商品名と並び順が保たれることを確認します。</summary>
    [Fact]
    public void Replaceした明細の件数と値は保存後も保持されます()
    {
        using var output = new MemoryStream();
        using (var document =
            Document.Open(
                       Path.Combine("TestData", "繰り返しセクションのContent Control.docx")))
        {
            document.RepeatingSections["Items"].Replace<ItemData>(
                [new() { ItemName = "商品C" }, new() { ItemName = "商品D" }]);
            document.SaveAs(output);
        }

        output.Position = 0;
        using var saved = Document.Open(output);

        saved.RepeatingSections["Items"].Read<ItemData>()
            .Select(it => it.ItemName).Should().Equal("商品C", "商品D");
    }

    /// <summary>表の明細を三件に増やすと、見出し・後書き・太字を保ち、保存した文書の構造も検証に通ることを確認します。</summary>
    [Fact]
    public void Replaceで増やした明細は表行の構造と書式を保持します()
    {
        using var input = CreateTableFixtureWithBoldLastDetail();
        using var document = Document.Open(input, validate: true);

        document.RepeatingSections["Items"].Replace<ItemData>(
            [new() { ItemName = "商品C" }, new() { ItemName = "商品D" }, new() { ItemName = "商品E" }]);

        using var output = new MemoryStream();
        document.SaveAs(output);
        output.Position = 0;
        using var saved = WordprocessingDocument.Open(output, false);
        var body = saved.RequiredDocument.Body;

        body.Should().NotBeNull();

        // w:trは表の行。見出し1行と明細3行が残り、最後の明細とその複製だけを太字にします。
        // w15:repeatingSectionItemは明細1件の枠で、行だけを複製してこの枠を失ってもいけません。
        // 表の後ろにある段落は繰り返しの対象外です。
        body.Descendants<Wordprocessing.TableRow>().Should().HaveCount(4);
        body.Descendants<Word2013.SdtRepeatedSectionItem>().Should().HaveCount(3);
        body.Descendants<Wordprocessing.TableRow>().Select(it => it.Descendants<Wordprocessing.Bold>().Any())
            .Should().Equal(false, false, true, true);
        body.Descendants<Wordprocessing.Text>().Select(it => it.Text)
            .Should().Equal("見出し", "商品C", "商品D", "商品E", "後書き");
        new OpenXmlValidator(FileFormatVersions.Office2013)
            .Validate(saved, TestCancellation.Token).Should().BeEmpty();
    }

    /// <summary>最後の明細だけが太字の表を用意し、複製元を結果から見分けられるようにします。</summary>
    /// <returns>先頭から読み込めるDOCXストリーム。</returns>
    static MemoryStream CreateTableFixtureWithBoldLastDetail()
    {
        using var input =
            TestDocument.CreateMemoryStream(Path.Combine("TestData", "表行を繰り返す2件の明細.docx"));
        using (var package = WordprocessingDocument.Open(input, true))
        {
            package.RequiredDocument.Descendants<Wordprocessing.TableRow>().Skip(1).First()
                .Descendants<Wordprocessing.Bold>().Single().Remove();
        }

        return new(input.ToArray());
    }

    /// <summary>二件の明細を四件に増やすと、元の識別IDが残り、新しいIDにも欠落や重複がないことを確認します。</summary>
    /// <param name="fileName">通常のID、または整数の上下限を含むIDを持つ固定文書のファイル名です。</param>
    [Theory]
    [InlineData("表行を繰り返す2件の明細.docx")]
    [InlineData("識別IDが整数の上下限を含む2件の明細.docx")]
    public void Replaceで明細を増やすと既存の識別IDを保持し重複しません(string fileName)
    {
        var inputPath = Path.Combine("TestData", fileName);
        using var input = WordprocessingDocument.Open(inputPath, false);
        var originalIds = ContentControlIds(input);
        var originalDetailIds = DetailControlIds(input);

        using var document = Document.Open(inputPath);

        document.RepeatingSections["Items"].Replace<ItemData>(
        [
            new() { ItemName = "商品C" },
            new() { ItemName = "商品D" },
            new() { ItemName = "商品E" },
            new() { ItemName = "商品F" }
        ]);

        using var output = new MemoryStream();
        document.SaveAs(output);
        output.Position = 0;
        using var saved = WordprocessingDocument.Open(output, false);
        saved.RequiredDocument.Descendants<Word2013.SdtRepeatedSectionItem>().Should().HaveCount(4);
        DetailControlIds(saved).Take(originalDetailIds.Length).Should().Equal(originalDetailIds);

        // w:idはWordがContent Controlを識別するIDです。
        // 追加した2明細には、それぞれ明細の枠と入力欄の2つに新しいw:idが必要です。
        ContentControlIds(saved)
            .Should().HaveCount(originalIds.Length + 4)
            .And.Contain(originalIds)
            .And.NotContainNulls()
            .And.OnlyHaveUniqueItems();
    }

    /// <summary>各明細の枠と、その中の欄のIDを行ごとの順序で取得します。</summary>
    /// <param name="document">複製前または複製後の文書。</param>
    /// <returns>明細順に並ぶ枠と欄のID。</returns>
    static (int? Detail, int? Field)[] DetailControlIds(WordprocessingDocument document) =>
    [
        .. from detail in document.RequiredDocument.Descendants<Word2013.SdtRepeatedSectionItem>()
           let control = detail.Ancestors<Wordprocessing.SdtElement>().First()
           let ids = control.Descendants<Wordprocessing.SdtId>().ToArray()
           select (ids[0].Val?.Value, ids[1].Val?.Value)
    ];

    /// <summary>保存された本文からContent Controlの識別IDを取得します。</summary>
    /// <param name="document">変更前または明細を増やした後のWord文書です。</param>
    /// <returns>値が欠けているIDも識別できるよう、文書順に取得したIDの配列です。</returns>
    static int?[] ContentControlIds(WordprocessingDocument document) =>
    [
        .. from id in document.RequiredDocument.Descendants<Wordprocessing.SdtId>()
           select id.Val?.Value
    ];

    /// <summary>XMLに連結されたセクションでは、明細を行データとして読み取ろうとするとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void ReadはXMLマッピングされたセクションを拒否します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "XMLマッピングされた繰り返しセクション.docx"));

        var action = () => document.RepeatingSections["Items"].Read<ItemData>().ToArray();

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>XMLに連結されたセクションでは、行データで明細を置き換えようとするとNotSupportedExceptionになることを確認します。</summary>
    [Fact]
    public void ReplaceはXMLマッピングされたセクションを拒否します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "XMLマッピングされた繰り返しセクション.docx"));

        var action =
            () => document.RepeatingSections["Items"].Replace<ItemData>(
                [new() { ItemName = "商品C" }]);

        action.Should().Throw<NotSupportedException>();
    }

    /// <summary>空の列での置換はitemsを指すArgumentExceptionになり、変更前の二件の商品名が維持されることを確認します。</summary>
    [Fact]
    public void Replaceは0件の入力を拒否して既存の明細を保持します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションに2件の明細.docx"));
        var tested = document.RepeatingSections["Items"];

        var action = () => tested.Replace<ItemData>([]);

        action.Should().ThrowExactly<ArgumentException>().Which.ParamName.Should().Be("items");
        tested.Read<ItemData>().Select(it => it.ItemName).Should().Equal("商品A", "商品B");
    }

    /// <summary>
    /// 明細内のTagと同名のプロパティで読み書きする利用側のデータ型です。
    /// </summary>
    public sealed class ItemData
    {
        /// <summary>
        /// 明細の商品名を取得または設定します。
        /// </summary>
        public string ItemName { get; set; } = "";
    }

    /// <summary>
    /// 明細内のTagと異なるプロパティ名を使う利用側のデータ型です。
    /// </summary>
    public sealed class NamedItemData
    {
        /// <summary>
        /// ItemNameに対応する商品名を取得または設定します。
        /// </summary>
        [DocumentItemName("ItemName")]
        public string Name { get; set; } = "";
    }

    /// <summary>
    /// 明細内のMERGEFIELDへ対応付ける利用側のデータ型です。
    /// </summary>
    public sealed class CodeData
    {
        /// <summary>
        /// 明細の商品コードを取得または設定します。
        /// </summary>
        public string Code { get; set; } = "";
    }

    /// <summary>
    /// 明細内のチェックボックスへ対応付ける利用側のデータ型です。
    /// </summary>
    public sealed class AgreementData
    {
        /// <summary>
        /// 明細の確認状態を取得または設定します。
        /// </summary>
        public bool Agreement { get; set; }
    }

    /// <summary>
    /// 明細内の日付選択へ対応付ける利用側のデータ型です。
    /// </summary>
    public sealed class DeliveryData
    {
        /// <summary>
        /// 明細の納期日時を取得または設定します。
        /// </summary>
        public DateTimeOffset DeliveryDate { get; set; }
    }
}
