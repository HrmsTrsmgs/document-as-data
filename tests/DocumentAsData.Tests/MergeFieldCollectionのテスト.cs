using AwesomeAssertions;
using Marimo.DocumentAsData.Test.TestDocuments;

namespace Marimo.DocumentAsData.Test;

/// <summary>単純・複合形式のMERGEFIELDを文書順に列挙し、フィールド命令から名前を識別して検索する契約を検証します。</summary>
public class MergeFieldCollectionのテスト
{
    /// <summary>単純形式の文書からCustomerName、Addressの順に名前を取得できることを確認します。</summary>
    [Fact]
    public void MergeFieldsは文書内のMERGEFIELDを列挙します()
    {
        using var document = Arrange();

        document.MergeFields
            .Select(it => it.Name)
            .Should().Equal("CustomerName", "Address");
    }

    /// <summary>名前の一部として記録した引用符を保持し、CustomerとNameの間に引用符を一つ読み取ることを確認します。</summary>
    [Fact]
    public void MergeFieldsは引用符を含む名前を読み取ります()
    {
        using var document = TestDocument.ArrangeDocument("名前に引用符を含むMERGEFIELD.docx", true);

        // w:instrTextの命令は MERGEFIELD "Customer\"Name" です。
        // 名前を囲む引用符と、バックスラッシュでエスケープした名前中の引用符を区別します。
        document.MergeFields.Single().Name.Should().Be("Customer\"Name");
    }

    /// <summary>CustomerNameを指定して取得した項目の名前がCustomerNameであることを確認します。</summary>
    [Fact]
    public void MergeFieldsは名前からMERGEFIELDを取得します()
    {
        using var document = Arrange();

        document.MergeFields["CustomerName"].Name.Should().Be("CustomerName");
    }

    /// <summary>列挙したCustomerNameを名前で引き直したとき、同じインスタンスが返ることを確認します。</summary>
    [Fact]
    public void MergeFieldsは列挙と名前検索で同じMERGEFIELDを返します()
    {
        using var document = Arrange();
        var enumerated =
            (
                from field in document.MergeFields
                where field.Name == "CustomerName"
                select field
            ).Single();

        document.MergeFields["CustomerName"].Should().BeSameAs(enumerated);
    }

    /// <summary>指定した名前のフィールドがなければKeyNotFoundExceptionになることを確認します。</summary>
    [Fact]
    public void MergeFieldsは存在しない名前を指定した場合に失敗します()
    {
        using var document = Arrange();

        var action = () => _ = document.MergeFields["not_found"];

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>CustomerNameが複数ある文書で名前を検索するとInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void MergeFieldsは同名のMERGEFIELDが複数存在する場合に失敗します()
    {
        using var document = TestDocument.ArrangeDocument("同名のMERGEFIELD.docx");

        var action = () => _ = document.MergeFields["CustomerName"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>引用符で囲んだ名前の後にMERGEFORMATが続いても、名前はCustomerNameだけであることを確認します。</summary>
    [Fact]
    public void MergeFieldsはMERGEFORMATスイッチをMERGEFIELD名に含めません()
    {
        using var document = TestDocument.ArrangeDocument("Word標準の書式維持スイッチを持つ複合MERGEFIELD.docx");

        // 複合フィールドは、w:fldCharのbegin、w:instrText、separate、
        // 表示結果、endという要素列で保存されます。この固定データの
        // w:instrTextは次のWord標準の命令を保持しています。
        //   MERGEFIELD "CustomerName" \* MERGEFORMAT
        // MERGEFORMATは差し込み後も結果の書式を維持するスイッチであり、
        // 引用符で囲まれたCustomerNameだけがMERGEFIELD名です。
        document.MergeFields.Single().Name.Should().Be("CustomerName");
    }

    /// <summary>引用符なしのCustomerNameにMERGEFORMATが続いても、スイッチが名前に含まれないことを確認します。</summary>
    [Fact]
    public void MergeFieldsは引用符なしの名前にMERGEFORMATスイッチを含めません()
    {
        using var document = TestDocument.ArrangeDocument("引用符なしの書式維持スイッチを持つ複合MERGEFIELD.docx");

        // MERGEFIELD名は引用符なしでも保存できます。固定データの
        // w:instrTextは次の命令を保持しています。
        //   MERGEFIELD CustomerName \* MERGEFORMAT
        // 空白に続くMERGEFORMATはフィールドの書式維持スイッチであり、
        // CustomerNameだけがMERGEFIELD名です。
        document.MergeFields.Single().Name.Should().Be("CustomerName");
    }

    /// <summary>複合形式のCustomerNameとAddressが、配置した順に別々の項目として返ることを確認します。</summary>
    [Fact]
    public void MergeFieldsは複数の複合MERGEFIELDを文書内の順序で列挙します()
    {
        using var document = TestDocument.ArrangeDocument("複数の複合MERGEFIELD.docx");

        // 固定データには、begin、instrText、separate、表示結果、endの
        // 要素列で構成された複合MERGEFIELDが二つ続けて保存されています。
        // 一つ目のw:instrTextはCustomerName、二つ目はAddressです。
        // 一要素で完結するw:fldSimpleとは異なり、最初のendまで読み終えた
        // 状態を次のbeginへ持ち越さず、二つを文書順に列挙することを
        // 確認します。
        document.MergeFields
            .Select(it => it.Name)
            .Should().Equal("CustomerName", "Address");
    }

    /// <summary>DATEフィールドだけの文書からはMERGEFIELDが列挙されないことを確認します。</summary>
    [Fact]
    public void MergeFieldsはDATEフィールドを列挙しません()
    {
        using var document = TestDocument.ArrangeDocument("DATEフィールド.docx");

        // 固定データには、MERGEFIELDと同じくbegin、instrText、
        // separate、表示結果、endの要素列で構成されたDATEフィールドが
        // 保存されています。w:instrTextの命令は次の内容です。
        //   DATE \@ "yyyy/MM/dd"
        // 複合フィールドという内部構造が同じでも、命令の種類がDATEなら
        // 名前付きデータ項目であるMERGEFIELDとして扱わないことを
        // 確認します。
        document.MergeFields.Should().BeEmpty();
    }

    /// <summary>CustomerNameとAddressを文書順に配置した、単純形式の既定文書を開きます。</summary>
    /// <returns>呼び出し側が使用後に閉じる文書。</returns>
    static Document Arrange() => TestDocument.ArrangeDocument("単純形式のMERGEFIELD.docx");
}
