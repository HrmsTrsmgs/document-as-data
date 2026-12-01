using AwesomeAssertions;

namespace Marimo.DocumentAsData.Test;

/// <summary>日付選択欄の列挙範囲と、Tagで検索したときの一意性を検証します。</summary>
public class DatePickerCollectionのテスト
{
    /// <summary>日付選択欄を持たず、Tag検索が失敗する固定文書のパスです。</summary>
    static readonly string EmptyDocumentPath =
        Path.Combine("TestData", "空の文書.docx");

    /// <summary>DeliveryDateの日付選択欄を持つ固定文書のパスです。</summary>
    static readonly string DatePickerContentControlPath =
        Path.Combine("TestData", "日付選択のContent Control.docx");

    /// <summary>Tagを持つ日付選択欄と持たない日付選択欄が混在する文書のパスです。</summary>
    static readonly string DatePickersWithoutTagPath =
        Path.Combine("TestData", "Tagなしを含む日付選択Content Control.docx");

    /// <summary>同じTagを別々の日付選択欄に使う文書のパスです。</summary>
    static readonly string DuplicateDatePickersPath =
        Path.Combine("TestData", "同じTagの日付選択Content Control.docx");

    /// <summary>日付選択欄が一件ある文書で、その一件が列挙されることを確認します。</summary>
    [Fact]
    public void DatePickersは文書内の日付選択ContentControlを列挙します()
    {
        using var document = Document.Open(DatePickerContentControlPath, validate: true);

        document.DatePickers.Should().ContainSingle();
    }

    /// <summary>DeliveryDateを指定すると、そのTagの日付選択欄を取得できることを確認します。</summary>
    [Fact]
    public void DatePickersはTagから日付選択ContentControlを取得します()
    {
        using var document = Document.Open(DatePickerContentControlPath, validate: true);

        document.DatePickers["DeliveryDate"].Tag.Should().Be("DeliveryDate");
    }

    /// <summary>列挙した日付選択欄をTagで引き直したとき、同じインスタンスが返ることを確認します。</summary>
    [Fact]
    public void DatePickersは列挙とTag検索で同じ日付選択ContentControlを返します()
    {
        using var document = Document.Open(DatePickerContentControlPath, validate: true);
        var enumerated = document.DatePickers.Single();

        document.DatePickers["DeliveryDate"].Should().BeSameAs(enumerated);
    }

    /// <summary>空の文書でTagを検索するとKeyNotFoundExceptionになることを確認します。</summary>
    [Fact]
    public void DatePickersは存在しないTagを指定した場合に失敗します()
    {
        using var document = Document.Open(EmptyDocumentPath, validate: true);

        var action = () => _ = document.DatePickers["not_found"];

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>同じTagの日付選択欄が複数あると、検索時にInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void DatePickersは同じTagの日付選択ContentControlが複数存在する場合に失敗します()
    {
        using var document = Document.Open(DuplicateDatePickersPath, validate: true);

        var action = () => _ = document.DatePickers["DeliveryDate"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>Tagのない日付選択欄が混在しても、列挙結果に残るのはDeliveryDateだけであることを確認します。</summary>
    [Fact]
    public void DatePickersはTagのない日付選択ContentControlを列挙しません()
    {
        using var document = Document.Open(DatePickersWithoutTagPath, validate: true);

        document.DatePickers.Single().Tag.Should().Be("DeliveryDate");
    }
}
