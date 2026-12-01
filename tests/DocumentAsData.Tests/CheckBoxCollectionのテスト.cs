using AwesomeAssertions;

namespace Marimo.DocumentAsData.Test;

/// <summary>チェックボックスの列挙範囲と、Tag検索で対象を一意に特定できる条件を検証します。</summary>
public class CheckBoxCollectionのテスト
{
    /// <summary>検索対象が一件もない場合に開く固定文書のパスです。</summary>
    static readonly string EmptyDocumentPath =
        Path.Combine("TestData", "空の文書.docx");

    /// <summary>Agreementを一件だけ持つ文書のパスです。</summary>
    static readonly string CheckBoxContentControlPath =
        Path.Combine("TestData", "チェックボックスのContent Control.docx");

    /// <summary>Tagを持つチェックボックスと持たないチェックボックスが混在する文書のパスです。</summary>
    static readonly string CheckBoxesWithoutTagPath =
        Path.Combine("TestData", "Tagなしを含むチェックボックス.docx");

    /// <summary>同じTagで二件を区別できないケースの文書のパスです。</summary>
    static readonly string DuplicateCheckBoxesPath =
        Path.Combine("TestData", "同じTagのチェックボックス.docx");

    /// <summary>チェックボックスが一件ある文書で、その一件が列挙されることを確認します。</summary>
    [Fact]
    public void CheckBoxesは文書内のチェックボックスを列挙します()
    {
        using var document = Document.Open(CheckBoxContentControlPath, validate: true);

        document.CheckBoxes.Should().ContainSingle();
    }

    /// <summary>Agreementを指定すると、そのTagを持つチェックボックスが返ることを確認します。</summary>
    [Fact]
    public void CheckBoxesはTagからチェックボックスを取得します()
    {
        using var document = Document.Open(CheckBoxContentControlPath, validate: true);

        document.CheckBoxes["Agreement"].Tag.Should().Be("Agreement");
    }

    /// <summary>列挙したチェックボックスをTagで引き直したとき、同じインスタンスが返ることを確認します。</summary>
    [Fact]
    public void CheckBoxesは列挙とTag検索で同じチェックボックスを返します()
    {
        using var document = Document.Open(CheckBoxContentControlPath, validate: true);
        var enumerated = document.CheckBoxes.Single();

        document.CheckBoxes["Agreement"].Should().BeSameAs(enumerated);
    }

    /// <summary>空の文書でTagを指定すると、KeyNotFoundExceptionが発生することを確認します。</summary>
    [Fact]
    public void CheckBoxesは存在しないTagを指定した場合に失敗します()
    {
        using var document = Document.Open(EmptyDocumentPath, validate: true);

        var action = () => _ = document.CheckBoxes["not_found"];

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>同じTagのチェックボックスがある文書で、対象を一意に解決できずInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void CheckBoxesは同じTagのチェックボックスが複数存在する場合に失敗します()
    {
        using var document = Document.Open(DuplicateCheckBoxesPath, validate: true);

        var action = () => _ = document.CheckBoxes["Agreement"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>Tagのない項目が混在しても、列挙結果に残るのはAgreementだけであることを確認します。</summary>
    [Fact]
    public void CheckBoxesはTagのないチェックボックスを列挙しません()
    {
        using var document = Document.Open(CheckBoxesWithoutTagPath, validate: true);

        document.CheckBoxes.Single().Tag.Should().Be("Agreement");
    }
}
