using DocumentFormat.OpenXml;

namespace Marimo.DocumentAsData;

/// <summary>一つの本文または明細の検索範囲に対し、項目コレクションと対応付けを共有します。</summary>
sealed class DocumentItemScope
{
    /// <summary>検索範囲に属する項目コレクションを作ります。</summary>
    /// <param name="document">公開項目が参照する文書。</param>
    /// <param name="elements">検索時に文書順で列挙する対象範囲。</param>
    /// <param name="allowMissingTargets">指定した項目がない場合に、その項目を飛ばすか。</param>
    /// <param name="repeatingSections">文書全体の場合に対応付ける繰り返しセクション。</param>
    internal DocumentItemScope(
        Document document,
        IEnumerable<OpenXmlElement> elements,
        bool allowMissingTargets,
        RepeatingSectionCollection? repeatingSections = null)
    {
        ContentControls = new(document, elements);
        MergeFields = new(document, elements);
        CheckBoxes = new(document, elements);
        DatePickers = new(document, elements);
        Mapper = new(this, allowMissingTargets, repeatingSections);
    }

    /// <summary>範囲内の文字列Content Control。</summary>
    internal ContentControlCollection ContentControls { get; }

    /// <summary>範囲内のMERGEFIELD。</summary>
    internal MergeFieldCollection MergeFields { get; }

    /// <summary>範囲内のチェックボックス。</summary>
    internal CheckBoxCollection CheckBoxes { get; }

    /// <summary>範囲内の日付選択欄。</summary>
    internal DatePickerCollection DatePickers { get; }

    /// <summary>同じ項目コレクションを使ってDTOに読み書きする処理。</summary>
    internal DocumentObjectMapper Mapper { get; }
}
