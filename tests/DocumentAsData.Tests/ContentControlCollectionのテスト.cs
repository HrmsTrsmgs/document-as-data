using AwesomeAssertions;
using Marimo.DocumentAsData.Test.TestDocuments;

namespace Marimo.DocumentAsData.Test;

/// <summary>文字列Content Controlを列挙・検索する範囲と、他の種類や重複するTagの扱いを検証します。</summary>
public class ContentControlCollectionのテスト
{
    /// <summary>二つの文字列欄がある文書から両方が列挙されることを確認します。</summary>
    [Fact]
    public void ContentControlsは文書内のContentControlを列挙します()
    {
        using var document = Arrange("複数のContent Control.docx");

        document.ContentControls.Should().HaveCount(2);
    }

    /// <summary>文書に配置したCustomerName、Addressの順にTagが返ることを確認します。</summary>
    [Fact]
    public void ContentControlsは文書内の順序で列挙します()
    {
        using var document = Arrange("複数のContent Control.docx");

        document.ContentControls
            .Select(it => it.Tag)
            .Should().Equal("CustomerName", "Address");
    }

    /// <summary>CustomerNameを指定すると、そのTagの文字列欄を取得できることを確認します。</summary>
    [Fact]
    public void ContentControlsはTagからContentControlを取得します()
    {
        using var document = Arrange();

        document.ContentControls["CustomerName"].Tag.Should().Be("CustomerName");
    }

    /// <summary>列挙した文字列欄をTagで引き直したとき、同じインスタンスが返ることを確認します。</summary>
    [Fact]
    public void ContentControlsは列挙とTag検索で同じContentControlを返します()
    {
        using var document = Arrange();
        var enumerated = document.ContentControls.Single();

        document.ContentControls["CustomerName"].Should().BeSameAs(enumerated);
    }

    /// <summary>空の文書でTagを検索するとKeyNotFoundExceptionになることを確認します。</summary>
    [Fact]
    public void ContentControlsは存在しないTagを指定した場合に失敗します()
    {
        using var document = TestDocument.ArrangeDocument("空の文書.docx");

        var action = () => _ = document.ContentControls["not_found"];

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>同じTagの文字列欄が複数あると、検索時にInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void ContentControlsは同じTagのContentControlが複数存在する場合に失敗します()
    {
        using var document = TestDocument.ArrangeDocument("同じTagのContent Control.docx");

        var action = () => _ = document.ContentControls["CustomerName"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>Tagのない文字列欄が混在しても、列挙されるのはCustomerNameだけであることを確認します。</summary>
    [Fact]
    public void ContentControlsはTagのないContentControlを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("Tagなしを含むContent Control.docx");

        document.ContentControls.Single().Tag.Should().Be("CustomerName");
    }

    /// <summary>外側のOuterと内側のInnerを、それぞれ一つの文字列欄として文書順に取得できることを確認します。</summary>
    [Fact]
    public void ContentControlsはネストしたContentControlをそれぞれ列挙します()
    {
        using var document = TestDocument.ArrangeDocument("ネストしたContent Control.docx");

        document.ContentControls
            .Select(it => it.Tag)
            .Should().Equal("Outer", "Inner");
    }

    /// <summary>チェックボックスだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsはチェックボックスを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("チェックボックスのContent Control.docx", validate: true);

        // Wordのチェックボックスは、表示記号のw:tとは別に
        // w:sdtPr/w14:checkbox/w14:checkedへチェック状態を保持します。
        // 文字列用のTextプロパティでは両者を同期できないため、通常のContentControlsには含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>日付選択欄だけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは日付選択ContentControlを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("日付選択のContent Control.docx", validate: true);

        // Wordの日付選択は、w:sdtContent/w:tの表示文字列とは別に
        // w:sdtPr/w:dateへ日付、表示形式、言語、暦を保持します。
        // 文字列用のTextプロパティでは両者を同期できないため、通常のContentControlsには含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>画像欄だけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは画像ContentControlを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("画像のContent Control.docx", validate: true);

        // Wordの画像Content Controlはw:sdtPr/w:pictureで種類を示し、
        // w:sdtContent内のw:drawingと関連する画像Partへ画像を保持します。
        // 文字列用のTextプロパティでは扱えないため、通常のContentControlsには含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>ドロップダウンリストだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsはドロップダウンリストを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("ドロップダウンリストのContent Control.docx", validate: true);

        // Wordのドロップダウンリストは、w:sdtContent/w:tの表示文字列とは別に
        // w:sdtPr/w:dropDownListへ選択肢と最後に選択された値を保持します。
        // 文字列用のTextプロパティでは両者を同期できないため、通常のContentControlsには含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>コンボボックスだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsはコンボボックスを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("コンボボックスのContent Control.docx", validate: true);

        // Wordのコンボボックスは、w:sdtContent/w:tの表示文字列とは別に
        // w:sdtPr/w:comboBoxへ選択肢と最後に選択された値を保持します。
        // 文字列用のTextプロパティでは両者を同期できないため、通常のContentControlsには含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>繰り返しセクションでは、その内部の文字列欄ItemNameだけが列挙されることを確認します。</summary>
    [Fact]
    public void ContentControlsは繰り返しセクションのコンテナを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("繰り返しセクションのContent Control.docx", validate: true);

        // w15:repeatingSectionは繰り返し全体、w15:repeatingSectionItemは
        // 1件分の領域を束ねるContent Controlで、どちらも値ではありません。
        // それらの内側にある通常の入力項目だけを列挙します。
        document.ContentControls
            .Select(it => it.Tag)
            .Should().Equal("ItemName");
    }

    /// <summary>明細が一件なら文書全体からItemNameを検索して「商品A」を読み取れることを確認します。</summary>
    [Fact]
    public void ContentControlsは繰り返し内に1件だけあるTagを文書全体から取得できます()
    {
        using var document = TestDocument.ArrangeDocument("繰り返しセクションのContent Control.docx");

        document.ContentControls["ItemName"].Text.Should().Be("商品A");
    }

    /// <summary>同じTagが別々の明細にあると、文書全体からの検索でInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void ContentControlsは繰り返し内の複数の明細に同じTagがあると失敗します()
    {
        using var document = TestDocument.ArrangeDocument("繰り返しセクションに2件の明細.docx");

        var action = () => document.ContentControls["ItemName"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>数式欄だけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは数式を列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("数式のContent Control.docx", validate: true);

        // w:sdtPr/w:equationは数式Content Controlを示し、内容は
        // w:tではなくOffice Mathのm:oMath/m:r/m:tとして保持されます。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>引用欄だけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは引用を列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("引用のContent Control.docx", validate: true);

        // w:sdtPr/w:citationはWordが引用として管理するContent Controlを示します。
        // 表示文字列のみを値とする通常項目には含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>グループ内の文字列欄CustomerNameだけが列挙されることを確認します。</summary>
    [Fact]
    public void ContentControlsはグループのコンテナを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("グループのContent Control.docx", validate: true);

        // w:sdtPr/w:groupは複数の内容を束ねるコンテナで、値ではありません。
        // 内側にある通常の入力項目だけを列挙します。
        document.ContentControls
            .Select(it => it.Tag)
            .Should().Equal("CustomerName");
    }

    /// <summary>文献目録だけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは文献目録を列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("文献目録のContent Control.docx", validate: true);

        // w:sdtPr/w:bibliographyはWordが文献目録として管理する領域を示します。
        // 表示文字列のみを値とする通常項目には含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>組み込み文書パーツだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは組み込み文書パーツを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("組み込み文書パーツのContent Control.docx", validate: true);

        // w:sdtPr/w:docPartObjは組み込み文書パーツを表し、
        // w:docPartGalleryなどの文書パーツ用情報を保持します。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>文書パーツギャラリーだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsは文書パーツギャラリーを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("文書パーツギャラリーのContent Control.docx", validate: true);

        // w:sdtPr/w:docPartListは文書パーツの選択肢を表し、
        // w:docPartGalleryなどの文書パーツ用情報を保持します。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>エンティティピッカーだけがある文書で、文字列Content Controlの一覧が空になることを確認します。</summary>
    [Fact]
    public void ContentControlsはエンティティピッカーを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("エンティティピッカーのContent Control.docx", validate: true);

        // w:sdtPr/w14:entityPickerはエンティティ選択用のContent Controlを示します。
        // 選択状態を表示文字列だけで表せないため、通常項目には含めません。
        document.ContentControls.Should().BeEmpty();
    }

    /// <summary>通常の文字列欄を持つ文書を開きます。既定の文書にはCustomerNameが一件あります。</summary>
    /// <param name="fileName">検証する条件に合う固定文書名。</param>
    /// <returns>呼び出し側が使用後に閉じる文書。</returns>
    static Document Arrange(string fileName = "単一のContent Control.docx") =>
        TestDocument.ArrangeDocument(fileName);
}
