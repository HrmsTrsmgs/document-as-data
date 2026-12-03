using AwesomeAssertions;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 文書由来の名前を C# 識別子に変換する規則を検証します。
/// </summary>
public sealed class CSharpIdentifierのテスト
{
    /// <summary>
    /// 複数のキャメルケース名について、単語の境界を保ちながら先頭を大文字にした識別子が得られることを確認します。
    /// </summary>
    /// <param name="sourceName">文書または項目に付けた変換前の名前。</param>
    /// <param name="identifierBody">変換後に期待する識別子の本体。</param>
    [Theory]
    [InlineData("salesReport", "SalesReport")]
    [InlineData("salesData", "SalesData")]
    [InlineData("salesDetail", "SalesDetail")]
    [InlineData("customerId", "CustomerId")]
    public void キャメルケースの文書由来名はPascalCase識別子へ変換します(
        string sourceName,
        string identifierBody)
    {
        CSharpIdentifier
            .ToCSharpIdentifier(sourceName)
            .Should().Be(identifierBody);
    }

    /// <summary>
    /// アンダースコア・ハイフン・空白で区切った同じ二語が、いずれも SalesDetail になることを確認します。
    /// </summary>
    /// <param name="sourceName">文書または項目に付けた変換前の名前。</param>
    /// <param name="identifierBody">変換後に期待する識別子の本体。</param>
    [Theory]
    [InlineData("sales_detail", "SalesDetail")]
    [InlineData("sales-detail", "SalesDetail")]
    [InlineData("sales detail", "SalesDetail")]
    public void ASCII名は区切り文字を単語境界としてPascalCase識別子へ変換します(
        string sourceName,
        string identifierBody)
    {
        CSharpIdentifier
            .ToCSharpIdentifier(sourceName)
            .Should().Be(identifierBody);
    }

    /// <summary>
    /// 全大文字の単語に数字が続く名前も、語頭だけ大文字の識別子に変換されることを確認します。
    /// </summary>
    [Fact]
    public void ASCII名は全大文字の単語をPascalCase識別子へ正規化します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("SALES_DETAIL1")
            .Should().Be("SalesDetail1");
    }

    /// <summary>
    /// 二文字の頭字語 IO が、生成名でも両方大文字のまま残ることを確認します。
    /// </summary>
    [Fact]
    public void ASCII名は二文字頭字語を両方大文字の識別子へ変換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("IO_stream")
            .Should().Be("IOStream");
    }

    /// <summary>
    /// 二文字でも ID は Id となり、CustomerId の綴りが得られることを確認します。
    /// </summary>
    [Fact]
    public void ASCII名はIdを二文字頭字語の例外として変換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("customer_ID")
            .Should().Be("CustomerId");
    }

    /// <summary>
    /// 日本語を含む名前では単語分割せず、有効な文字を残して使用できない文字だけを置き換えることを確認します。
    /// </summary>
    /// <param name="sourceName">文書または項目に付けた変換前の名前。</param>
    /// <param name="identifierBody">変換後に期待する識別子の本体。</param>
    [Theory]
    [InlineData("商品_明細", "商品_明細")]
    [InlineData("商品-明細", "商品_明細")]
    [InlineData("sales商品-detail", "Sales商品_detail")]
    public void 非ASCIIを含む名は内部の単語境界を推測しません(
        string sourceName,
        string identifierBody)
    {
        CSharpIdentifier
            .ToCSharpIdentifier(sourceName)
            .Should().Be(identifierBody);
    }

    /// <summary>
    /// ASCII の句読記号を二語の間に置くと、対応する位置がアンダースコアになることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('!')]
    [InlineData('"')]
    [InlineData('#')]
    [InlineData('%')]
    [InlineData('&')]
    [InlineData('\'')]
    [InlineData('*')]
    [InlineData(',')]
    [InlineData('.')]
    [InlineData('/')]
    [InlineData(':')]
    [InlineData(';')]
    [InlineData('?')]
    [InlineData('@')]
    [InlineData('\\')]
    public void OtherPunctuationに分類されるASCII記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の開始括弧を含む名前が Price_rate に変換されることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('(')]
    [InlineData('[')]
    [InlineData('{')]
    public void OpenPunctuationに分類されるASCII記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の閉じ丸括弧が識別子の途中でアンダースコアになることを確認します。
    /// </summary>
    [Fact]
    public void ClosePunctuationに分類される右丸かっこはアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price)rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の閉じ角括弧が識別子の途中でアンダースコアになることを確認します。
    /// </summary>
    [Fact]
    public void ClosePunctuationに分類される右角かっこはアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price]rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の閉じ波括弧が識別子の途中でアンダースコアになることを確認します。
    /// </summary>
    [Fact]
    public void ClosePunctuationに分類される右波かっこはアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の数学記号を含む名前から Price_rate が得られることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('+')]
    [InlineData('<')]
    [InlineData('=')]
    [InlineData('>')]
    [InlineData('|')]
    [InlineData('~')]
    public void MathSymbolに分類されるASCII記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// ASCII の修飾記号を含む名前から Price_rate が得られることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('^')]
    [InlineData('`')]
    public void ModifierSymbolに分類されるASCII記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 通貨記号を二語の間に置いたとき、その位置をアンダースコアで保持することを確認します。
    /// </summary>
    [Fact]
    public void CurrencySymbolに分類されるASCII記号はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price$rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の句読記号が識別子の途中でアンダースコアになることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('！')]
    [InlineData('＂')]
    [InlineData('＃')]
    [InlineData('％')]
    [InlineData('＆')]
    [InlineData('＇')]
    [InlineData('＊')]
    [InlineData('，')]
    [InlineData('．')]
    [InlineData('／')]
    [InlineData('：')]
    [InlineData('；')]
    [InlineData('？')]
    [InlineData('＠')]
    [InlineData('＼')]
    public void OtherPunctuationに分類される全角ASCII相当記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の開始括弧を含む名前が Price_rate になることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('（')]
    [InlineData('［')]
    [InlineData('｛')]
    public void OpenPunctuationに分類される全角ASCII相当記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の終了括弧を含む名前が Price_rate になることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('）')]
    [InlineData('］')]
    [InlineData('｝')]
    public void ClosePunctuationに分類される全角ASCII相当記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角のダッシュを含む名前で、語の間にアンダースコアが残ることを確認します。
    /// </summary>
    [Fact]
    public void DashPunctuationに分類される全角ASCII相当記号はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price－rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の数学記号を含む名前が Price_rate になることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('＋')]
    [InlineData('＜')]
    [InlineData('＝')]
    [InlineData('＞')]
    [InlineData('｜')]
    [InlineData('～')]
    public void MathSymbolに分類される全角ASCII相当記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の修飾記号を含む名前が Price_rate になることを確認します。
    /// </summary>
    /// <param name="character">元の名前に挿入する、置換対象の記号。</param>
    [Theory]
    [InlineData('＾')]
    [InlineData('｀')]
    public void ModifierSymbolに分類される全角ASCII相当記号はアンダースコアへ置換します(
        char character)
    {
        CSharpIdentifier
            .ToCSharpIdentifier($"price{character}rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 全角の通貨記号を含む名前が Price_rate になることを確認します。
    /// </summary>
    [Fact]
    public void CurrencySymbolに分類される全角ASCII相当記号はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price＄rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 漢字構成記述文字だけを置換し、その前後の日本語が残ることを確認します。
    /// </summary>
    [Fact]
    public void OtherSymbolに分類される漢字構成記述文字はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("商品⿰明細")
            .Should().Be("商品_明細");
    }

    /// <summary>
    /// 全角空白を含む名前で、その空白の位置がアンダースコアになることを確認します。
    /// </summary>
    [Fact]
    public void SpaceSeparatorに分類される全角空白はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price\u3000rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 制御文字を含む名前から、制御文字が残らない識別子が得られることを確認します。
    /// </summary>
    [Fact]
    public void Controlに分類される制御文字はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price\u0001rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// Unicode の OtherNumber に分類される文字が、語中でアンダースコアになることを確認します。
    /// </summary>
    [Fact]
    public void OtherNumberに分類される数値文字はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price\u00B2rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 囲み結合記号の位置をアンダースコアで置き換えることを確認します。
    /// </summary>
    [Fact]
    public void EnclosingMarkに分類される囲み結合記号はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price\u20DDrate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 私用領域の文字を含む名前が Price_rate になることを確認します。
    /// </summary>
    [Fact]
    public void PrivateUseに分類される私用領域文字はアンダースコアへ置換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("price\uE000rate")
            .Should().Be("Price_rate");
    }

    /// <summary>
    /// 先頭が数字の名前は、数字を保持したままアンダースコアを前置した識別子になることを確認します。
    /// </summary>
    /// <param name="sourceName">文書または項目に付けた変換前の名前。</param>
    /// <param name="identifierBody">変換後に期待する識別子の本体。</param>
    [Theory]
    [InlineData("2026_sales", "_2026Sales")]
    [InlineData("2026商品", "_2026商品")]
    public void 数字から始まる名は有効なCSharp識別子へ補正します(
        string sourceName,
        string identifierBody)
    {
        CSharpIdentifier
            .ToCSharpIdentifier(sourceName)
            .Should().Be(identifierBody);
    }

    /// <summary>
    /// 語中では使えても先頭で使えない Unicode 文字の前に、アンダースコアが補われることを確認します。
    /// </summary>
    /// <param name="sourceName">文書または項目に付けた変換前の名前。</param>
    /// <param name="identifierBody">変換後に期待する識別子の本体。</param>
    [Theory]
    [InlineData("\u203Fsales", "_\u203Fsales")]
    [InlineData("\u0301sales", "_\u0301sales")]
    [InlineData("\u0903sales", "_\u0903sales")]
    [InlineData("\u200Csales", "_\u200Csales")]
    public void 開始文字として使用できないカテゴリで始まる名は有効なCSharp識別子へ補正します(
        string sourceName,
        string identifierBody)
    {
        CSharpIdentifier
            .ToCSharpIdentifier(sourceName)
            .Should().Be(identifierBody);
    }

    /// <summary>
    /// 元名 class から予約語と区別できる Class が得られることを確認します。
    /// </summary>
    [Fact]
    public void CSharpキーワードと同じ文書由来名はキーワードでない識別子へ変換します()
    {
        CSharpIdentifier
            .ToCSharpIdentifier("class")
            .Should().Be("Class");
    }
}
