using Word2013 = DocumentFormat.OpenXml.Office2013.Word;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 複数件の内容をひとまとまりとして扱う、文書内の繰り返しセクションを表します。
/// </summary>
public class RepeatingSection : ContentControl
{
    /// <summary>
    /// 繰り返し全体を囲むOOXML要素への参照を保持します。
    /// </summary>
    /// <param name="document">繰り返しセクションが属する文書。</param>
    /// <param name="element">繰り返しセクションを構成するOOXML要素。</param>
    internal RepeatingSection(
        Document document,
        Wordprocessing.SdtElement element)
        : base(document, element)
    {
    }

    /// <summary>
    /// 型付きセクションでも同じ文書とOOXML要素を扱うため、元の参照を引き継ぎます。
    /// </summary>
    /// <param name="source">参照を共有するセクション。</param>
    private protected RepeatingSection(RepeatingSection source)
        : this(source.Document, source.Element)
    {
    }

    /// <summary>
    /// セクション内の明細を文書に現れる順で取得します。
    /// </summary>
    public IReadOnlyList<RepeatingSectionItem> Items =>
    [
        // w15:repeatingSectionItemは明細1件の枠を示します。
        // その内側にある通常の入力項目は明細として数えません。
        .. from element in Element.Descendants<Wordprocessing.SdtElement>()
           where element.PropertyElements<Word2013.SdtRepeatedSectionItem>().Any()
           select new RepeatingSectionItem(Document, element)
    ];

    /// <summary>
    /// 各明細の名前付き項目を、指定した型へ対応付けて読み込みます。
    /// </summary>
    /// <typeparam name="T">明細1件分のデータを読み込む型。</typeparam>
    /// <returns>文書順に読み込んだ明細データ。</returns>
    public IEnumerable<T> Read<T>() =>
        from item in Items
        select item.Read<T>();

    /// <summary>
    /// 明細の内容と件数を、指定したデータで置き換えます。
    /// </summary>
    /// <typeparam name="T">明細1件分のデータを保持する型。</typeparam>
    /// <param name="items">1件以上の、置き換え後の明細データ。</param>
    /// <exception cref="ArgumentException"><paramref name="items"/>に明細データが含まれていません。</exception>
    public void Replace<T>(IEnumerable<T> items)
    {
        var dataItems = items.ToArray();

        if (dataItems.IsEmpty())
        {
            throw new ArgumentException("明細データを1件以上指定してください。", nameof(items));
        }

        foreach (var item in Items.Take(dataItems.Length))
        {
            item.ValidateRequiredTargets<T>();
        }

        ResizeItems(dataItems.Length);

        foreach (var (item, data) in Items.Zip(dataItems))
        {
            item.Replace(data);
        }
    }

    /// <summary>
    /// 余った明細を削除し、不足分は変更前の最後の明細から複製します。
    /// 値の書き込みは、件数を調整した後に明細を取り直して行います。
    /// </summary>
    /// <param name="count">置き換え後の明細件数。</param>
    void ResizeItems(int count)
    {
        var existingItems = Items;

        foreach (var item in existingItems.Skip(count))
        {
            item.Remove();
        }

        if (count > existingItems.Count)
        {
            existingItems[^1].InsertCopiesAfter(count - existingItems.Count);
        }
    }
}
