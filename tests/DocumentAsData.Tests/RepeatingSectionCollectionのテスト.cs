using AwesomeAssertions;

namespace Marimo.DocumentAsData.Test;

/// <summary>繰り返しセクションの列挙順と対象範囲、およびTag検索で一意に特定できる条件を検証します。</summary>
public class RepeatingSectionCollectionのテスト
{
    /// <summary>明細が一件だけでも、外側のItemsが一つの繰り返しセクションとして列挙されることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsは明細が1件でも繰り返しセクションを列挙します()
    {
        // Itemsはw15:repeatingSectionで繰り返し全体を表し、その内側に
        // w15:repeatingSectionItemで示された明細Itemが1件だけあります。
        // 明細の中には文字列Content ControlのItemNameがありますが、
        // 繰り返しセクションとして取得するのは外側のItemsだけです。
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションのContent Control.docx"));

        document.RepeatingSections
            .Select(it => it.Tag)
            .Should().Equal("Items");
    }

    /// <summary>ItemsとOptionsが配置されているとき、その順に二つのセクションが列挙されることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsは複数のセクションを文書順に列挙します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "異なるTagの繰り返しセクション.docx"));

        document.RepeatingSections.Select(it => it.Tag).Should().Equal("Items", "Options");
    }

    /// <summary>通常の文字列欄だけを持つ文書では、繰り返しセクションの一覧が空になることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsは通常のContentControlを含めません()
    {
        using var document = Document.Open(Path.Combine("TestData", "単一のContent Control.docx"));

        document.RepeatingSections.Should().BeEmpty();
    }

    /// <summary>異なるTagのセクションが並ぶ文書から、Optionsを指定して目的のセクションを選べることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsはTagでセクションを取得します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "異なるTagの繰り返しセクション.docx"));

        document.RepeatingSections["Options"].Tag.Should().Be("Options");
    }

    /// <summary>存在しないTagでセクションを検索するとKeyNotFoundExceptionになることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsは存在しないTagで失敗します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "繰り返しセクションのContent Control.docx"));

        var action = () => document.RepeatingSections["Missing"];

        action.Should().Throw<KeyNotFoundException>();
    }

    /// <summary>同じTagのセクションが複数あると、Tag検索でInvalidOperationExceptionになることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsは同じTagのセクションが複数あると失敗します()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "同じTagの繰り返しセクション.docx"));

        var action = () => document.RepeatingSections["Items"];

        action.Should().Throw<InvalidOperationException>();
    }

    /// <summary>Tagのないセクションが混在しても、列挙されるのはTagを持つItemsだけであることを確認します。</summary>
    [Fact]
    public void RepeatingSectionsはTagのないセクションを列挙しません()
    {
        using var document =
            Document.Open(
                Path.Combine("TestData", "Tagなしを含む繰り返しセクション.docx"));

        document.RepeatingSections.Select(it => it.Tag).Should().Equal("Items");
    }
}
