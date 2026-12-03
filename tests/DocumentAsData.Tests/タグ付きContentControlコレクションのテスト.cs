using AwesomeAssertions;
using Marimo.DocumentAsData.Test.TestDocuments;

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
        using var document = TestDocument.ArrangeDocument(fileName, validate: true);

        ArrangeCollection(document, collection).Items.Should().ContainSingle();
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
        using var document = TestDocument.ArrangeDocument(fileName, validate: true);

        ArrangeCollection(document, collection).Find(tag).Tag.Should().Be(tag);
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
        using var document = TestDocument.ArrangeDocument(fileName, validate: true);
        var (items, find) = ArrangeCollection(document, collection);

        find(tag).Should().BeSameAs(items.Single());
    }

    /// <summary>存在しないTagを検索すると、見つからないことを示す例外が発生します。</summary>
    /// <param name="collection">検証する公開コレクション。</param>
    [Theory]
    [InlineData("CheckBoxes")]
    [InlineData("DatePickers")]
    public void 存在しないTagの検索に失敗します(string collection)
    {
        using var document = TestDocument.ArrangeDocument("空の文書.docx", validate: true);
        var (_, find) = ArrangeCollection(document, collection);

        var action = () => find("not_found");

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
        using var document = TestDocument.ArrangeDocument(fileName, validate: true);
        var (_, find) = ArrangeCollection(document, collection);

        var action = () => find(tag);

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
        using var document = TestDocument.ArrangeDocument(fileName, validate: true);

        ArrangeCollection(document, collection).Items.Single().Tag.Should().Be(tag);
    }

    /// <summary>指定した公開コレクションで列挙とインデクサーの検索を実行できるようにします。</summary>
    /// <param name="document">固定文書を開いた文書。</param>
    /// <param name="name">検証する公開コレクション名。</param>
    /// <returns>列挙する項目と、同じコレクションからTagを検索する操作。</returns>
    static (IEnumerable<ContentControl> Items, Func<string, ContentControl> Find) ArrangeCollection(
        Document document,
        string name) =>
        name switch
        {
            nameof(Document.CheckBoxes) => (document.CheckBoxes, tag => document.CheckBoxes[tag]),
            nameof(Document.DatePickers) => (document.DatePickers, tag => document.DatePickers[tag]),
            _ => throw new ArgumentOutOfRangeException(nameof(name))
        };
}
