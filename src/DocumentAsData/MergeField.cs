using DocumentFormat.OpenXml;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// 文書内のMERGEFIELDを表します。
/// </summary>
public class MergeField : DocumentItem, IDocumentTextItem
{
    /// <summary>
    /// 単純形式または複合形式のOOXML要素への値アクセスを保持します。
    /// </summary>
    readonly MergeFieldContent content;

    /// <summary>
    /// 単純フィールド要素自体を値の読み書き対象とするMERGEFIELDを作成します。
    /// </summary>
    /// <param name="document">MERGEFIELDが属する文書。</param>
    /// <param name="field">MERGEFIELDを構成する単純フィールド要素。</param>
    /// <param name="name">MERGEFIELDの名前。</param>
    internal MergeField(
        Document document,
        Wordprocessing.SimpleField field,
        string name)
        : base(document)
    {
        content = new SimpleFieldContent(field);
        Name = name;
        IsInRepeatingSection = field.IsInRepeatingSection;
    }

    /// <summary>
    /// 開始要素と結果文字列が分かれた複合形式のMERGEFIELDを作成します。
    /// </summary>
    /// <param name="document">MERGEFIELDが属する文書。</param>
    /// <param name="name">MERGEFIELDの名前。</param>
    /// <param name="fieldStart">複合フィールドの開始要素。</param>
    /// <param name="resultSeparator">命令部分と表示結果を区切る要素。</param>
    /// <param name="fieldEnd">複合フィールドの終了要素。</param>
    /// <param name="valueElements">MERGEFIELDの表示値を構成する文字列、タブ、改行要素。</param>
    internal MergeField(
        Document document,
        string name,
        Wordprocessing.FieldChar fieldStart,
        Wordprocessing.FieldChar resultSeparator,
        Wordprocessing.FieldChar fieldEnd,
        IEnumerable<OpenXmlElement> valueElements)
        : base(document)
    {
        content = new ComplexFieldContent(
            fieldStart,
            resultSeparator,
            fieldEnd,
            valueElements);
        Name = name;
        IsInRepeatingSection = fieldStart.IsInRepeatingSection;
    }

    /// <summary>
    /// 繰り返しセクション内の項目であるかを取得します。
    /// </summary>
    public bool IsInRepeatingSection { get; }

    /// <summary>
    /// MERGEFIELDの名前を取得します。
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// 種類と、引用符で囲んだMERGEFIELD名を返します。
    /// </summary>
    /// <returns>種類と名前を確認できる表示文字列。</returns>
    public override string ToString() =>
        $"MergeField {{ Name = {QuoteName(Name)} }}";

    /// <summary>
    /// MERGEFIELDの表示文字列を取得または設定します。
    /// 設定したフィールドは、Wordのフィールド更新で値が失われないようロックします。
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// 複合フィールドの文字列を設定する際、既存の表示結果またはその範囲を特定できない場合。
    /// </exception>
    public string Text
    {
        get => content.Value;
        set => content.Value = value;
    }

    /// <summary>
    /// MERGEFIELDのOOXML形式に依存した値の読み書きを表します。
    /// </summary>
    abstract class MergeFieldContent
    {
        /// <summary>
        /// OOXMLの表示値を取得または設定します。
        /// </summary>
        internal abstract string Value { get; set; }
    }

    /// <summary>
    /// 単純形式のMERGEFIELDの値を読み書きします。
    /// </summary>
    sealed class SimpleFieldContent : MergeFieldContent
    {
        /// <summary>
        /// MERGEFIELDを構成する単純フィールド要素です。
        /// </summary>
        readonly Wordprocessing.SimpleField simpleField;

        /// <summary>
        /// 指定した単純フィールド要素の値を読み書きする内部表現を作成します。
        /// </summary>
        /// <param name="field">MERGEFIELDを構成する単純フィールド要素。</param>
        internal SimpleFieldContent(Wordprocessing.SimpleField field)
        {
            simpleField = field;
        }

        /// <inheritdoc />
        internal override string Value
        {
            get => WordTextValue.Read(simpleField.Descendants().Where(OwnsResult));
            set
            {
                RemoveOldResult();
                simpleField.PrependChild(new Wordprocessing.Run(WordTextValue.CreateElements(value)));
                // 古い結果の印を解除し、Wordの更新で値が戻らないようにします。
                simpleField.Dirty = null;
                simpleField.FieldLock = true;
            }
        }

        /// <summary>別の入力欄とその親要素を保存し、古いフィールド結果を除去します。</summary>
        void RemoveOldResult()
        {
            foreach (var child in simpleField.ChildElements.ToArray())
            {
                if (child is Wordprocessing.SdtRun)
                {
                    continue;
                }

                if (!child.Descendants<Wordprocessing.SdtRun>().Any())
                {
                    child.Remove();
                    continue;
                }

                foreach (var valueElement in
                    child.Descendants().Where(it => WordTextValue.IsValueElement(it) && OwnsResult(it)).ToArray())
                {
                    valueElement.Remove();
                }
            }
        }

        /// <summary>要素とこのフィールドの間に別の入力欄がある場合は、その欄の結果として扱います。</summary>
        /// <param name="element">フィールド結果の候補要素。</param>
        /// <returns>このフィールドの結果を構成する要素の場合はtrue。</returns>
        bool OwnsResult(OpenXmlElement element) =>
            !element.Ancestors()
                .TakeWhile(it => it != simpleField)
                .OfType<Wordprocessing.SdtRun>()
                .Any();
    }

    /// <summary>
    /// 複合形式のMERGEFIELDの値を読み書きします。
    /// </summary>
    sealed class ComplexFieldContent : MergeFieldContent
    {
        /// <summary>
        /// 複合フィールドの開始要素です。
        /// 書き込み後に古い結果の印を解除し、Wordの再計算を止めるため保持します。
        /// </summary>
        readonly Wordprocessing.FieldChar fieldStart;

        /// <summary>
        /// 複合フィールドの命令部分と表示結果を区切る要素です。
        /// </summary>
        readonly Wordprocessing.FieldChar resultSeparator;

        /// <summary>
        /// 複合フィールドの終了要素です。
        /// </summary>
        readonly Wordprocessing.FieldChar fieldEnd;

        /// <summary>
        /// 表示値を構成する文字列、タブ、改行要素を文書順に保持します。
        /// 読み取り時はこれらを連結し、書き込み時は置換後の要素へ更新します。
        /// </summary>
        readonly List<OpenXmlElement> valueElements;

        /// <summary>
        /// 複合フィールドの各構成要素から、値を読み書きする内部表現を作成します。
        /// </summary>
        /// <param name="fieldStart">複合フィールドの開始要素。</param>
        /// <param name="resultSeparator">命令部分と表示結果を区切る要素。</param>
        /// <param name="fieldEnd">複合フィールドの終了要素。</param>
        /// <param name="valueElements">表示値を構成する文字列、タブ、改行要素。</param>
        internal ComplexFieldContent(
            Wordprocessing.FieldChar fieldStart,
            Wordprocessing.FieldChar resultSeparator,
            Wordprocessing.FieldChar fieldEnd,
            IEnumerable<OpenXmlElement> valueElements)
        {
            this.fieldStart = fieldStart;
            this.resultSeparator = resultSeparator;
            this.fieldEnd = fieldEnd;
            this.valueElements = [.. valueElements];
        }

        /// <inheritdoc />
        internal override string Value
        {
            get => WordTextValue.Read(valueElements);
            set => SetValue(value);
        }

        /// <summary>
        /// 複合フィールドの古い表示結果を除去し、新しい値を持つ結果だけに置き換えます。
        /// 空文字列でも、次回の書き込み位置として空の文字列要素を結果領域に残します。
        /// </summary>
        /// <param name="value">設定する値。</param>
        /// <exception cref="InvalidOperationException">
        /// 表示結果が存在しないか、結果領域の境界を取得できない場合。
        /// </exception>
        void SetValue(string value)
        {
            if (valueElements.IsEmpty())
            {
                throw new InvalidOperationException();
            }

            var resultSeparatorRun = resultSeparator.Parent ??
                throw new InvalidOperationException();
            var fieldEndRun = fieldEnd.Parent ??
                throw new InvalidOperationException();
            if (resultSeparatorRun.Parent != fieldEndRun.Parent)
            {
                throw new InvalidOperationException();
            }

            var newValueElements = WordTextValue.CreateElements(value)
                .DefaultIfEmpty(new Wordprocessing.Text())
                .ToArray();
            if (resultSeparatorRun == fieldEndRun)
            {
                ReplaceResultWithinRun(newValueElements);
            }
            else
            {
                ReplaceResultBetweenRuns(resultSeparatorRun, fieldEndRun, newValueElements);
            }

            valueElements.Clear();
            valueElements.AddRange(newValueElements);
            // 古い結果の印を解除し、Wordの更新で値が戻らないようにします。
            fieldStart.Dirty = null;
            fieldStart.FieldLock = true;
        }

        /// <summary>
        /// separateとendが同じrunにある結果を、その子要素として置き換えます。
        /// 境界の外や兄弟runには本文があるため触りません。
        /// </summary>
        /// <param name="newValueElements">新しい表示値を構成する要素。</param>
        void ReplaceResultWithinRun(OpenXmlElement[] newValueElements)
        {
            RemoveElementsBetween(resultSeparator, fieldEnd);
            foreach (var newValueElement in newValueElements)
            {
                fieldEnd.InsertBeforeSelf(newValueElement);
            }
        }

        /// <summary>
        /// separateとendを含むrunの間にある古い結果を、新しい表示値のrunで置き換えます。
        /// 境界runに同居する表示要素も除去し、境界run自体とその外側の本文は残します。
        /// </summary>
        /// <param name="resultSeparatorRun">separateを含むrun。</param>
        /// <param name="fieldEndRun">endを含むrun。</param>
        /// <param name="newValueElements">新しい表示値を構成する要素。</param>
        void ReplaceResultBetweenRuns(
            OpenXmlElement resultSeparatorRun,
            OpenXmlElement fieldEndRun,
            OpenXmlElement[] newValueElements)
        {
            foreach (var element in valueElements)
            {
                element.Remove();
            }
            RemoveElementsBetween(resultSeparatorRun, fieldEndRun);
            fieldEndRun.InsertBeforeSelf(new Wordprocessing.Run(newValueElements));
        }

        /// <summary>
        /// 同じ親を持つ境界の間だけを削除し、両境界は残します。
        /// OOXML要素を削除すると次の兄弟をたどれないため、削除対象を先に配列へ確定します。
        /// </summary>
        /// <param name="start">削除範囲の直前にある境界要素。</param>
        /// <param name="end">削除範囲の直後にある境界要素。</param>
        static void RemoveElementsBetween(OpenXmlElement start, OpenXmlElement end)
        {
            foreach (var element in start.ElementsAfter().TakeWhile(it => it != end).ToArray())
            {
                element.Remove();
            }
        }
    }
}
