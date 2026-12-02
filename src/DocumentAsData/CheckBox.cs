using Word2010 = DocumentFormat.OpenXml.Office2010.Word;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 文書内のチェックボックスを表します。
/// </summary>
public class CheckBox : ContentControl
{
    /// <summary>
    /// 文書内のOOXML要素への参照を保持し、チェックボックスの情報を同じ要素から取得できるようにします。
    /// </summary>
    /// <param name="document">チェックボックスが属する文書。</param>
    /// <param name="element">チェックボックスを構成するOOXML要素。</param>
    internal CheckBox(
        Document document,
        Wordprocessing.SdtElement element)
        : base(document, element)
    {
    }

    /// <summary>
    /// 種類と、引用符で囲んだTagを返します。
    /// </summary>
    /// <returns>種類とTagを確認できる表示文字列。</returns>
    public override string ToString() =>
        $"CheckBox {{ Tag = {QuoteName(Tag)} }}";

    /// <summary>
    /// チェックボックスがチェックされているかを取得または設定します。
    /// </summary>
    /// <remarks>
    /// 設定時は表示文字も更新します。文書に記号の指定がなければ、チェック済みには「☒」、未チェックには「☐」を使います。
    /// </remarks>
    /// <exception cref="NotSupportedException">
    /// このContent Controlまたは親の繰り返しセクションがWordのXMLマッピングを使用している場合。
    /// </exception>
    public bool IsChecked
    {
        get
        {
            EnsureNotDataBound();
            return CheckBoxProperties.Checked is { } checkedValue &&
                (checkedValue.Val is null || IsCheckedValue(checkedValue.Val.Value));
        }
        set
        {
            EnsureNotDataBound();
            var properties = CheckBoxProperties;
            var displayText = DisplayText;
            var character = DisplayCharacter(properties, value);

            var checkedElement = properties.Checked ??= new();
            checkedElement.Val = value
                ? Word2010.OnOffValues.One
                : Word2010.OnOffValues.Zero;
            displayText.Text = character;
        }
    }

    /// <summary>
    /// このチェックボックスの種類と表示文字を保持するOOXML要素を取得します。
    /// </summary>
    Word2010.SdtContentCheckBox CheckBoxProperties =>
        Element.PropertyElements<Word2010.SdtContentCheckBox>().Single();

    /// <summary>
    /// Word上でチェックボックスを表示する文字列要素を取得します。
    /// </summary>
    Wordprocessing.Text DisplayText =>
        Element.Descendants<Wordprocessing.Text>().Single();

    /// <summary>文書で指定した16進コードポイントを表示文字に変換します。省略時は既定の記号を使います。</summary>
    /// <param name="properties">チェックボックスの表示設定。</param>
    /// <param name="isChecked">表示するチェック状態。</param>
    /// <returns>状態に対応する表示文字。</returns>
    static string DisplayCharacter(Word2010.SdtContentCheckBox properties, bool isChecked)
    {
        var codePoint =
            isChecked
                ? properties.CheckedState?.Val?.Value ?? "2612"
                : properties.UncheckedState?.Val?.Value ?? "2610";

        return char.ConvertFromUtf32(Convert.ToInt32(codePoint, 16));
    }

    /// <summary>
    /// OOXMLのオン・オフ値がチェック済みを表すかを取得します。
    /// </summary>
    /// <param name="value">確認するOOXMLのオン・オフ値。</param>
    /// <returns><c>true</c>または<c>1</c>を表す場合は<c>true</c>。</returns>
    static bool IsCheckedValue(Word2010.OnOffValues? value) =>
        value == Word2010.OnOffValues.True ||
        value == Word2010.OnOffValues.One;
}
