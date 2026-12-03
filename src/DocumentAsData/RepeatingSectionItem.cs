using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 繰り返しセクション内の明細1件を表します。
/// </summary>
public class RepeatingSectionItem : ContentControl
{
    /// <summary>
    /// この明細内の項目を自作クラスへ対応付ける処理です。
    /// </summary>
    readonly DocumentItemScope items;

    /// <summary>
    /// 明細1件を囲むOOXML要素への参照を保持します。
    /// </summary>
    /// <param name="document">明細が属する文書。</param>
    /// <param name="element">明細1件を構成するOOXML要素。</param>
    internal RepeatingSectionItem(Document document, Wordprocessing.SdtElement element)
        : base(document, element)
    {
        items = new(document, element.Descendants(), document.AllowMissingTargets);
    }

    /// <summary>
    /// この明細内の文字列Content Controlを取得します。
    /// </summary>
    public ContentControlCollection ContentControls => items.ContentControls;

    /// <summary>
    /// この明細内のMERGEFIELDを取得します。
    /// </summary>
    public MergeFieldCollection MergeFields => items.MergeFields;

    /// <summary>
    /// この明細内のチェックボックスを取得します。
    /// </summary>
    public CheckBoxCollection CheckBoxes => items.CheckBoxes;

    /// <summary>
    /// この明細内の日付選択Content Controlを取得します。
    /// </summary>
    public DatePickerCollection DatePickers => items.DatePickers;

    /// <summary>
    /// この明細内だけを対象として、既存のオブジェクト対応付けで読み取ります。
    /// </summary>
    /// <typeparam name="T">明細のデータを読み込む型。</typeparam>
    /// <returns>明細のデータを読み込んだオブジェクト。</returns>
    internal T Read<T>() =>
        items.Mapper.Read<T>();

    /// <summary>
    /// この明細内だけを対象として、既存のオブジェクト対応付けで書き込みます。
    /// </summary>
    /// <typeparam name="T">明細のデータを保持する型。</typeparam>
    /// <param name="data">明細へ書き込むデータ。</param>
    internal void Replace<T>(T data) =>
        items.Mapper.Replace(data);

    /// <summary>実行時の型で明細を書き込みます。</summary>
    /// <param name="data">書き込む明細データ。</param>
    internal void ReplaceObject(object data) =>
        items.Mapper.Replace(data, data.GetType());

    /// <summary>
    /// 置換前に、明細内の必須書き込み先を確認します。
    /// </summary>
    /// <param name="dataType">明細へ書き込むデータの型。</param>
    internal void ValidateRequiredTargets(Type dataType) =>
        items.Mapper.ValidateRequiredTargets(dataType);

    /// <summary>
    /// w15:repeatingSectionItemを持つ明細の枠を内容ごと複製し、各複製を元の明細の直後へ挿入します。
    /// 内側の入力項目だけでなく明細の枠も残すことで、追加分を明細として取得できます。
    /// 本文にあるContent Controlの識別子（w:id）を一度読み、空いている正の値を小さい順に割り当てます。
    /// </summary>
    /// <param name="count">複製する明細の件数（1件以上）。</param>
    internal void InsertCopiesAfter(int count)
    {
        HashSet<int?> existingIds = [.. Document.Elements.OfType<Wordprocessing.SdtId>().Select(it => it.Val?.Value)];
        var candidateId = 0;

        for (var i = 0; i < count; i++)
        {
            var copy = Element.CloneNode(true);
            foreach (var id in copy.Descendants<Wordprocessing.SdtId>())
            {
                candidateId = NextUnusedId(existingIds, candidateId);
                id.Val = candidateId;
            }

            Element.InsertAfterSelf(copy);
        }
    }

    /// <summary>元文書で使われていない、前回より大きい最初の識別IDを選びます。</summary>
    /// <param name="existingIds">複製を始める前に元文書で使われていたID。</param>
    /// <param name="previousId">前に割り当てたID。初回は0。</param>
    /// <returns>この複製操作で次に使用するID。</returns>
    static int NextUnusedId(HashSet<int?> existingIds, int previousId)
    {
        var candidate = previousId + 1;
        while (existingIds.Contains(candidate))
        {
            candidate++;
        }

        return candidate;
    }

    /// <summary>
    /// 明細の枠を親から取り除き、内側の入力項目も文書の検索対象から外します。
    /// </summary>
    internal void Remove() =>
        Element.Remove();
}
