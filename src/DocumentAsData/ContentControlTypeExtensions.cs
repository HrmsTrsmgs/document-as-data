using DocumentFormat.OpenXml;
using Word2010 = DocumentFormat.OpenXml.Office2010.Word;
using Word2013 = DocumentFormat.OpenXml.Office2013.Word;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData;

/// <summary>
/// OOXMLのContent Control種類を、DocumentAsDataが扱う値の種類へ分類する拡張プロパティを提供します。
/// </summary>
static class ContentControlTypeExtensions
{
    /// <summary>コントロール自身の種類指定に従って、対応する公開コレクションの対象かどうかを判定します。</summary>
    /// <param name="self">種類を判定するコントロール。</param>
    extension(Wordprocessing.SdtElement self)
    {
        /// <summary>
        /// このContent Controlが文字列値を扱う種類かを取得します。
        /// 型要素がない場合は、OOXMLの規定によりリッチテキストとして扱います。
        /// </summary>
        internal bool IsText =>
            !self.PropertyElements<OpenXmlElement>().Any(IsNonTextProperty);

        /// <summary>
        /// このContent Controlがチェックボックスかを取得します。
        /// </summary>
        internal bool IsCheckBox =>
            self.PropertyElements<Word2010.SdtContentCheckBox>().Any();

        /// <summary>
        /// このContent Controlが日付選択かを取得します。
        /// </summary>
        internal bool IsDatePicker =>
            self.PropertyElements<Wordprocessing.SdtContentDate>().Any();

        /// <summary>
        /// w15:repeatingSectionを持つ、繰り返し全体のContent Controlかを取得します。
        /// 個々の明細を示すw15:repeatingSectionItemとは区別します。
        /// </summary>
        internal bool IsRepeatingSection =>
            self.PropertyElements<Word2013.SdtRepeatedSection>().Any();
    }

    /// <summary>
    /// 文字列として扱えない種類を明示するプロパティかを判定します。
    /// </summary>
    /// <param name="property">Content Controlのプロパティ要素。</param>
    /// <returns>文字列以外の種類が明示されている場合は<c>true</c>。</returns>
    static bool IsNonTextProperty(OpenXmlElement property) => property is
        Wordprocessing.SdtContentEquation or
        Wordprocessing.SdtContentPicture or
        Wordprocessing.SdtContentCitation or
        Wordprocessing.SdtContentGroup or
        Wordprocessing.SdtContentBibliography or
        Wordprocessing.SdtContentComboBox or
        Wordprocessing.SdtContentDate or
        Wordprocessing.SdtContentDocPartObject or
        Wordprocessing.SdtContentDocPartList or
        Wordprocessing.SdtContentDropDownList or
        Word2010.EntityPickerEmpty or
        Word2010.SdtContentCheckBox or
        Word2013.SdtRepeatedSection or
        Word2013.SdtRepeatedSectionItem;
}
