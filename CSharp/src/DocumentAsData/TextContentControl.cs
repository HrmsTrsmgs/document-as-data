using DocumentFormat.OpenXml;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 文書内の文字列Content Controlを表します。
/// </summary>
public class TextContentControl : ContentControl, IDocumentTextItem
{
    /// <summary>
    /// 文書内のOOXML要素への参照を保持し、Textの読み書きを同じ要素へ反映できるようにします。
    /// </summary>
    /// <param name="document">Content Controlが属する文書。</param>
    /// <param name="element">Content Controlを構成するOOXML要素。</param>
    internal TextContentControl(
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
        $"TextContentControl {{ Tag = {QuoteName(Tag)} }}";

    /// <summary>
    /// Content Controlの文字列を取得または設定します。
    /// </summary>
    /// <remarks>
    /// プレースホルダー表示中は、表示用文字列ではなく空文字列を返します。
    /// 値を設定すると、プレースホルダー表示状態を解除します。
    /// 読み取り時は、Content Control内の段落をCRLFで区切ります。
    /// 書き込み時は先頭のテキストの書式で値をまとめ、値の改行は段落内改行として保存します。
    /// 文字列と書式だけの後続段落は除去し、画像や入れ子のコントロールを持つ段落は保持します。
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// 値の設定時に、文書に文字列の書き込み先がない場合。
    /// </exception>
    /// <exception cref="NotSupportedException">
    /// このContent Controlまたは親の繰り返しセクションがWordのXMLマッピングを使用している場合。
    /// </exception>
    public string Text
    {
        get
        {
            EnsureNotDataBound();

            return IsShowingPlaceholder
                ? ""
                : ReadText();
        }
        set
        {
            EnsureNotDataBound();

            // w:tが一つ以上あることを前提に、先頭へ新しい値をまとめ、残りのw:tを空にします。
            var texts = Element.Descendants<Wordprocessing.Text>().Where(OwnsValueElement).ToArray();
            var firstText = texts.First();

            RemovePlaceholderState();
            RemoveControlCharacters();
            ReplaceFirstText(firstText, value);
            foreach (var text in texts[1..])
            {
                text.Text = "";
            }

            RemoveFollowingParagraphs();
        }
    }

    /// <summary>
    /// 自身のw:sdtContent直下で、先頭段落以外の文字列と書式だけを持つw:pを除去します。
    /// 画像などの別の内容を持つ段落や、入れ子のコントロール内の段落は残します。
    /// 設定値の改行は、先頭段落内のw:brとして既に格納されています。
    /// </summary>
    void RemoveFollowingParagraphs()
    {
        // 削除によって列挙順が変わらないよう、先に対象を確定します。
        foreach (var paragraph in
            (
                from paragraph in
                    Element.Elements<Wordprocessing.SdtContentBlock>()
                        .SelectMany(it => it.Elements<Wordprocessing.Paragraph>())
                        .Skip(1)
                where ContainsOnlyTextAndFormatting(paragraph)
                select paragraph
            ).ToArray())
        {
            paragraph.Remove();
        }
    }

    /// <summary>
    /// 消去済みの文字列と書式だけの段落かを判定します。
    /// 画像や入れ子のコントロールなど、残すべき内容があれば削除対象にしません。
    /// </summary>
    /// <param name="paragraph">先頭以外の、Content Control直下の段落。</param>
    /// <returns>段落を除去しても文字列・書式以外の内容が失われない場合はtrue。</returns>
    static bool ContainsOnlyTextAndFormatting(Wordprocessing.Paragraph paragraph) =>
        paragraph.ChildElements.All(it => it switch
        {
            Wordprocessing.ParagraphProperties => true,
            Wordprocessing.Run run => run.ChildElements.All(child =>
                child is Wordprocessing.RunProperties or Wordprocessing.Text),
            _ => false
        });

    /// <summary>
    /// 段落を含む場合は各段落の値をCRLFで結合し、含まない場合は文字列を直接読み取ります。
    /// </summary>
    /// <returns>段落の区切りを保持した文字列。</returns>
    string ReadText() =>
        Element.Descendants<Wordprocessing.Paragraph>().Any()
            ? string.Join(
                "\r\n",
                from paragraph in Element.Descendants<Wordprocessing.Paragraph>()
                select WordTextValue.Read(paragraph.Descendants()))
            : WordTextValue.Read(Element.Descendants());

    /// <summary>
    /// 前回の値を構成していたタブと改行が、再設定した値の前に残らないよう除去します。
    /// </summary>
    void RemoveControlCharacters()
    {
        // OOXML要素を列挙しながら削除すると次の要素をたどれないため、削除対象を先に確定します。
        foreach (var valueElement in
            (
                from valueElement in Element.Descendants()
                where valueElement is Wordprocessing.TabChar or Wordprocessing.Break
                where OwnsValueElement(valueElement)
                select valueElement
            ).ToArray())
        {
            valueElement.Remove();
        }
    }

    /// <summary>最も近いContent Controlが、この欄かどうかを調べます。</summary>
    /// <param name="element">文字、タブ、または改行を表す要素。</param>
    /// <returns>入れ子になった別の欄に属さず、この欄へ書き込める場合はtrue。</returns>
    bool OwnsValueElement(OpenXmlElement element) =>
        element.Ancestors<Wordprocessing.SdtElement>().FirstOrDefault() == Element;

    /// <summary>
    /// 最初の文字列要素を、Wordが表示できる文字列、タブ、改行要素へ置き換えます。
    /// 空文字列やタブ・改行だけの値では、次回の設定先として空の文字列要素を残します。
    /// </summary>
    /// <param name="text">置換対象の最初の文字列要素。</param>
    /// <param name="value">設定する値。</param>
    static void ReplaceFirstText(Wordprocessing.Text text, string value)
    {
        if (value.IsEmpty())
        {
            text.Text = "";
            return;
        }

        if (text.Parent is null)
        {
            throw new InvalidOperationException();
        }

        var elements = WordTextValue.CreateElements(value).ToArray();
        OpenXmlElement position = text;
        foreach (var element in elements)
        {
            position = position.InsertAfterSelf(element);
        }

        if (elements.Any(it => it is Wordprocessing.Text))
        {
            text.Remove();
        }
        else
        {
            text.Text = "";
        }
    }

    /// <summary>
    /// このContent Controlがプレースホルダー表示中かを取得します。
    /// </summary>
    bool IsShowingPlaceholder =>
        Element.PropertyElements<Wordprocessing.ShowingPlaceholder>()
            .Any(it => it.Val?.Value != false);
}
