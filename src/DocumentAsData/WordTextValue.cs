using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 公開APIの文字列とWordprocessingMLの文字列、タブ、改行要素を相互変換します。
/// </summary>
static partial class WordTextValue
{
    /// <summary>
    /// OOXMLの文字列、タブ、改行を公開APIの文字列表現へ戻します。
    /// それ以外の要素は値に含めません。
    /// </summary>
    /// <param name="elements">値を構成するOOXML要素。</param>
    /// <returns>タブをタブ文字、改行をCRLFで表した値。</returns>
    internal static string Read(IEnumerable<OpenXmlElement> elements) =>
        string.Concat(elements.Select(ReadElement));

    /// <summary>要素が文字列、タブ、改行のいずれかを表すか調べます。</summary>
    /// <param name="element">表示結果の候補要素。</param>
    /// <returns>表示文字列の一部である場合はtrue。</returns>
    internal static bool IsValueElement(OpenXmlElement element) => ReadElement(element) is not null;

    /// <summary>一つの要素を文字列に変換します。</summary>
    /// <param name="element">表示結果を構成する要素。</param>
    /// <returns>対応する文字列。表示値を持たない型の場合はnull。</returns>
    static string? ReadElement(OpenXmlElement element) => element switch
    {
        Wordprocessing.Text text => text.Text,
        Wordprocessing.TabChar => "\t",
        Wordprocessing.Break => "\r\n",
        _ => null
    };

    /// <summary>
    /// 公開APIの文字列をWordが表示できる文字列、タブ、改行要素へ分解します。
    /// </summary>
    /// <param name="value">要素へ変換する値。</param>
    /// <returns>文書順に並んだOOXML要素。</returns>
    internal static IEnumerable<OpenXmlElement> CreateElements(string value) =>
        from part in TextSeparators().Split(value)
        where !part.IsEmpty()
        select CreateElement(part);

    /// <summary>
    /// タブと改行を、分割後の要素にも残すために捕捉します。
    /// </summary>
    /// <returns>CRLF・LF・タブを識別する正規表現。</returns>
    [GeneratedRegex("(\r\n|\n|\t)")]
    private static partial Regex TextSeparators();

    /// <summary>
    /// 分解済みの文字列片を対応するOOXML要素へ変換します。
    /// </summary>
    /// <param name="part">通常文字列、タブ、CRLF、またはLF。</param>
    /// <returns>文字列片に対応するOOXML要素。</returns>
    static OpenXmlElement CreateElement(string part) => part switch
    {
        "\t" => new Wordprocessing.TabChar(),
        "\r\n" or "\n" => new Wordprocessing.Break(),
        _ => new Wordprocessing.Text(part)
        {
            Space =
                char.IsWhiteSpace(part.First()) || char.IsWhiteSpace(part[^1])
                    ? SpaceProcessingModeValues.Preserve
                    : null
        }
    };
}
