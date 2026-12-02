using AwesomeAssertions;

namespace Marimo.DocumentAsData.Test;

/// <summary>チェックボックスと日付選択欄に共通する列挙とTag検索の契約を検証します。</summary>
public class タグ付きContentControlコレクションのテスト
{
    /// <summary>指定した種類の欄が一件ある文書では、その一件を列挙できます。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    /// <param name="fileName">該当する種類の欄を一件含む固定文書。</param>
    [Theory]
    [InlineData("CheckBoxes", "チェックボックスのContent Control.docx")]
    [InlineData("DatePickers", "日付選択のContent Control.docx")]
    public void 対象の欄を一件列挙できます(string collection, string fileName)
    {
        using var document = OpenFixture(fileName);

        OpenCollection(document, collection).Items.Should().ContainSingle();
    }

    /// <summary>Tagで検索すると、そのTagを持つ欄が見つかります。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    /// <param name="fileName">検索する欄を一件含む固定文書。</param>
    /// <param name="tag">検索するTagと、結果の期待値。</param>
    [Theory]
    [InlineData("CheckBoxes", "チェックボックスのContent Control.docx", "Agreement")]
    [InlineData("DatePickers", "日付選択のContent Control.docx", "DeliveryDate")]
    public void Tagから対象の欄を検索できます(string collection, string fileName, string tag)
    {
        using var document = OpenFixture(fileName);

        OpenCollection(document, collection).Find(tag).Tag.Should().Be(tag);
    }

    /// <summary>列挙した欄と、Tagで検索した欄は同じインスタンスです。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    /// <param name="fileName">検索する欄を一件含む固定文書。</param>
    /// <param name="tag">列挙した欄を検索するときに使うTag。</param>
    [Theory]
    [InlineData("CheckBoxes", "チェックボックスのContent Control.docx", "Agreement")]
    [InlineData("DatePickers", "日付選択のContent Control.docx", "DeliveryDate")]
    public void 列挙とTag検索で同じ欄を返します(string collection, string fileName, string tag)
    {
        using var document = OpenFixture(fileName);
        var tested = OpenCollection(document, collection);

        tested.Find(tag).Should().BeSameAs(tested.Items.Single());
    }

    /// <summary>存在しないTagを検索すると、見つからないことを示す例外が発生します。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    [Theory]
    [InlineData("CheckBoxes")]
    [InlineData("DatePickers")]
    public void 存在しないTagの検索に失敗します(string collection)
    {
        using var document = OpenFixture("空の文書.docx");
        var tested = OpenCollection(document, collection);

        var action = () => tested.Find("not_found");

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>同じTagを持つ欄が複数あると、検索時に一件へ決められず失敗します。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    /// <param name="fileName">同じ種類・同じTagの欄を二件含む固定文書。</param>
    /// <param name="tag">二件の欄が持つTag。</param>
    [Theory]
    [InlineData("CheckBoxes", "同じTagのチェックボックス.docx", "Agreement")]
    [InlineData("DatePickers", "同じTagの日付選択Content Control.docx", "DeliveryDate")]
    public void 同じTagの欄が複数あると検索に失敗します(string collection, string fileName, string tag)
    {
        using var document = OpenFixture(fileName);
        var tested = OpenCollection(document, collection);

        var action = () => tested.Find(tag);

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>Tagを持つ欄と持たない欄が混在する文書では、Tagのある欄だけを列挙します。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    /// <param name="fileName">Tagの有無が混在する固定文書。</param>
    /// <param name="tag">列挙に残る唯一のTag。</param>
    [Theory]
    [InlineData("CheckBoxes", "Tagなしを含むチェックボックス.docx", "Agreement")]
    [InlineData("DatePickers", "Tagなしを含む日付選択Content Control.docx", "DeliveryDate")]
    public void Tagのない欄は列挙しません(string collection, string fileName, string tag)
    {
        using var document = OpenFixture(fileName);

        OpenCollection(document, collection).Items.Single().Tag.Should().Be(tag);
    }

    /// <summary>テストごとに固定文書を検証付きで開きます。</summary>
    /// <param name="fileName">固定文書のファイル名。</param>
    /// <returns>呼び出し側が使用後に閉じる文書。</returns>
    static Document OpenFixture(string fileName) =>
        Document.Open(Path.Combine("TestData", fileName), validate: true);

    /// <summary>指定した公開コレクションで列挙とインデクサーの検索を実行できるようにします。</summary>
    /// <param name="document">固定文書を開いた文書。</param>
    /// <param name="name">検証する公開コレクション名。</param>
    /// <returns>列挙する項目と、同じコレクションからTagを検索する操作。</returns>
    static (IEnumerable<ContentControl> Items, Func<string, ContentControl> Find) OpenCollection(
        Document document,
        string name) =>
        name switch
        {
            nameof(Document.CheckBoxes) => (document.CheckBoxes, tag => document.CheckBoxes[tag]),
            nameof(Document.DatePickers) => (document.DatePickers, tag => document.DatePickers[tag]),
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };
}
