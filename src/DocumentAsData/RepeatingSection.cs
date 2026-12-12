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
    /// <returns>呼び出し時の明細を対象とし、列挙時に各明細の値を文書順に読み取るシーケンス。</returns>
    public IEnumerable<T> Read<T>() =>
        from item in Items
        select item.Read<T>();

    /// <summary>
    /// 明細の内容と件数を、指定したデータで置き換えます。
    /// 件数を増やす場合は既存の最後の明細をひな型にし、減らす場合は末尾から取り除きます。
    /// </summary>
    /// <typeparam name="T">明細1件分のデータを保持する型。</typeparam>
    /// <param name="items">1件以上の、置き換え後の明細データ。</param>
    /// <exception cref="ArgumentException"><paramref name="items"/>に明細データが含まれていません。</exception>
    public void Replace<T>(IEnumerable<T> items)
        => ReplaceItems(items, _ => typeof(T), (item, data) => item.Replace(data));

    /// <summary>実行時の型を使って明細を置き換えます。</summary>
    /// <param name="items">置き換え後の明細データ。</param>
    internal void ReplaceObjects(System.Collections.IEnumerable items) =>
        ReplaceItems(items.Cast<object>(), it => it.GetType(), (item, data) => item.ReplaceObject(data));

    /// <summary>指定された明細の書き込み先を、セクションを書き換える前に確認します。</summary>
    /// <param name="items">置き換え後の明細。</param>
    internal void ValidateRequiredTargets(IReadOnlyList<object> items) =>
        ValidateRequiredTargets(Items, items, it => it.GetType());

    /// <summary>件数を調整して各明細を書き込みます。</summary>
    /// <typeparam name="T">明細データの型。</typeparam>
    /// <param name="items">置き換え後の明細データ。</param>
    /// <param name="getDataType">対応付けに使う明細データの型を取得する操作。</param>
    /// <param name="replace">各明細の書き込み操作。</param>
    void ReplaceItems<T>(
        IEnumerable<T> items,
        Func<T, Type> getDataType,
        Action<RepeatingSectionItem, T> replace)
    {
        var dataItems = items.ToArray();

        if (dataItems.IsEmpty())
        {
            throw new ArgumentException("明細データを1件以上指定してください。", nameof(items));
        }

        ValidateRequiredTargets(Items, dataItems, getDataType);

        ResizeItems(dataItems.Length);

        foreach (var (item, data) in Items.Zip(dataItems))
        {
            replace(item, data);
        }
    }

    /// <summary>追加する明細については、複製元になる最後の明細で書き込み先を確認します。</summary>
    /// <typeparam name="T">明細データの型。</typeparam>
    /// <param name="existingItems">置換前の明細。</param>
    /// <param name="dataItems">置き換え後の明細データ。</param>
    /// <param name="getDataType">対応付けに使う明細データの型を取得する操作。</param>
    static void ValidateRequiredTargets<T>(
        IReadOnlyList<RepeatingSectionItem> existingItems,
        IReadOnlyList<T> dataItems,
        Func<T, Type> getDataType)
    {
        for (var index = 0; index < dataItems.Count; index++)
        {
            existingItems[Math.Min(index, existingItems.Count - 1)]
                .ValidateRequiredTargets(getDataType(dataItems[index]));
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
            existingItems.Last().InsertCopiesAfter(count - existingItems.Count);
        }
    }
}
