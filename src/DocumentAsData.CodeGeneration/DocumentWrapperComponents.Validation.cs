using static Marimo.DocumentAsData.CodeGeneration.DocumentItemScopes;

namespace Marimo.DocumentAsData.CodeGeneration;

/// <remarks>型付き文書を開く際には、生成元のテンプレートで定義した項目を照合します。その検査コードを <see cref="Validation"/> で組み立てます。</remarks>
static partial class DocumentWrapperComponents
{
    /// <summary>
    /// 型付き文書を開くときの必須項目検査を生成します。
    /// 文書直下の検査と明細ごとの検査をまとめ、宣言の生成とは分離します。
    /// </summary>
    static class Validation
    {
        /// <summary>
        /// 文書直下の検査ブロック間には、テンプレート本体と同じ改行を使います。
        /// </summary>
        const string TemplateLineBreak =
            """


            """;

        /// <summary>
        /// 文書直下のMERGEFIELDと文字列Content Controlから名前を取得する生成コードです。
        /// </summary>
        const string TopLevelTextItemNames =
            """
            [
                .. from item in MergeFields
                   where !item.IsInRepeatingSection
                   select item.Name,
                .. from item in ContentControls
                   where !item.IsInRepeatingSection
                   select item.Tag
            ]
            """;

        /// <summary>
        /// 文書直下にある全種類の項目名を取得する生成コードです。
        /// </summary>
        static string TopLevelItemNames =>
            $$"""
            Enumerable.Empty<string>()
                .Concat({{TopLevelTextItemNames}})
                .Concat({{TopLevelTagNames(nameof(Document.CheckBoxes))}})
                .Concat({{TopLevelTagNames(nameof(Document.DatePickers))}})
            """;

        /// <summary>
        /// 指定したContent Controlコレクションから文書直下のTagを取得する生成コードです。
        /// </summary>
        /// <param name="collectionName">生成コード内のContent Controlコレクション名。</param>
        /// <returns>文書直下のTagを取得する生成コード。</returns>
        static string TopLevelTagNames(string collectionName) =>
            $$"""
            [
                .. from item in {{collectionName}}
                   where !item.IsInRepeatingSection
                   select item.Tag
            ]
            """;

        /// <summary>
        /// 繰り返し明細内の指定したContent ControlからTagを取得する生成コードです。
        /// </summary>
        /// <param name="collectionName">生成コード内のContent Controlコレクション名。</param>
        /// <returns>明細内のTagを取得する生成コード。</returns>
        static string RepeatingItemTagNames(string collectionName) =>
            $$"""
            [
                .. from control in item.{{collectionName}}
                   select control.Tag
            ]
            """;

        /// <summary>
        /// 繰り返し明細内のMERGEFIELDと文字列Content Controlから名前を取得する生成コードです。
        /// </summary>
        const string RepeatingItemTextItemNames =
            """
            [
                .. from field in item.MergeFields
                   select field.Name,
                .. from control in item.ContentControls
                   select control.Tag
            ]
            """;

        /// <summary>
        /// 生成元の文書に必要な項目を、種類ごと、次に明細ごとの順で検査するメソッドを生成します。
        /// </summary>
        /// <param name="document">必要な項目の見本を持つ生成元の文書。</param>
        /// <returns>型付き文書内に配置する検査メソッドのC#コード。</returns>
        internal static string Declaration(Document document) =>
            $$"""
                /// <summary>
                /// 生成元の文書にあったMERGEFIELD、文字列Content Control、CheckBox、DatePickerが存在することを検証します。
                /// 文字列項目は同名のMERGEFIELDと文字列Content Controlを読み取り先として認めます。
                /// 繰り返しセクション自体と、各明細にある4種類の必須項目も検証します。
                /// 文書の生成、返却、解放は呼び出し元のOpenで行います。
                /// </summary>
                /// <exception cref="DocumentMappingException">
                /// 生成元の文書に対応する項目が不足している場合。
                /// </exception>
                void {{ValidateRequiredItemsName}}(bool allowMissingTargets)
                {
            {{string.Join(TemplateLineBreak, ItemValidationBlocks(TopLevelItems(document), isDetail: false))}}
                    if (allowMissingTargets)
                    {
                        return;
                    }

            {{RequiredItemsValidation(
                [.. document.RepeatingSections.Select(it => it.Tag)],
                "RepeatingSections.Select(it => it.Tag)",
                "繰り返しセクション",
                null)}}
            {{ForEach(
                from section in document.RepeatingSections
                select RepeatingSectionValidation(section))}}
                }
            """;

        /// <summary>
        /// 各明細に必要な項目を、生成元の最初の明細と照合する検査を生成します。
        /// </summary>
        /// <param name="section">必要な項目の見本を持つ生成元のセクション。</param>
        /// <returns>各明細に既存の必須項目検査を適用するC#コード。</returns>
        static string RepeatingSectionValidation(RepeatingSection section) =>
            $$"""
                    foreach (var item in RepeatingSections[{{StringLiteral(section.Tag)}}].Items)
                    {
            {{Indent(ForEach(ItemValidationBlocks(DetailItems(section), isDetail: true)))}}
                    }
            """;

        /// <summary>
        /// 必須の名前を、文書直下または明細内の対応する項目と照合する検査を生成します。
        /// 文字列項目はMERGEFIELDと文字列Content Controlの両方に照合します。
        /// </summary>
        static IEnumerable<string> ItemValidationBlocks(IEnumerable<ItemGroup> groups, bool isDetail)
        {
            var requiredGroups =
                (from itemGroup in groups
                 let requiredNames = itemGroup.Names.ToArray()
                 where requiredNames.Length > 0
                 select (itemGroup.Kind, RequiredNames: requiredNames)).ToArray();
            var reuseTextNames = requiredGroups.Count(it => IsTextItem(it.Kind)) > 1;
            var textNamesVariable = isDetail ? "detailTextNames" : "documentTextNames";
            var textNamesDeclared = false;

            foreach (var (kind, requiredNames) in requiredGroups)
            {
                var (actualNames, label) = ValidationTarget(kind, isDetail);
                if (reuseTextNames && IsTextItem(kind))
                {
                    if (!textNamesDeclared)
                    {
                        yield return $"        string[] {textNamesVariable} = {actualNames};";
                        textNamesDeclared = true;
                    }

                    actualNames = textNamesVariable;
                }

                yield return RequiredItemsValidation(
                    requiredNames,
                    actualNames,
                    label,
                    isDetail ? null : TopLevelItemNames);
            }
        }

        /// <summary>同じ名前なら相互に代用できる文字列項目か確認します。</summary>
        /// <param name="kind">必須項目の種類。</param>
        /// <returns>文字列項目のいずれかならtrue。</returns>
        static bool IsTextItem(ItemKind kind) => kind is ItemKind.MergeField or ItemKind.TextContentControl;

        /// <summary>
        /// 開いた文書での照合先と、不足時の例外メッセージに表示する種類名を取得します。
        /// </summary>
        static (string NamesExpression, string ItemKindLabel) ValidationTarget(ItemKind kind, bool isDetail)
        {
            var textItemNames = isDetail ? RepeatingItemTextItemNames : TopLevelTextItemNames;

            return kind switch
            {
                ItemKind.MergeField =>
                    (textItemNames, "MERGEFIELD"),
                ItemKind.TextContentControl =>
                    (textItemNames, "文字列Content Control"),
                ItemKind.CheckBox =>
                    (isDetail ? RepeatingItemTagNames(nameof(RepeatingSectionItem.CheckBoxes))
                        : TopLevelTagNames(nameof(Document.CheckBoxes)), "CheckBox"),
                ItemKind.DatePicker =>
                    (isDetail ? RepeatingItemTagNames(nameof(RepeatingSectionItem.DatePickers))
                        : TopLevelTagNames(nameof(Document.DatePickers)), "DatePicker"),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
        }

        /// <summary>
        /// 不足した名前と種類を例外メッセージへ含める検査コードを生成します。
        /// </summary>
        /// <param name="requiredNames">生成元の文書に存在する、その種類の項目名またはTag。</param>
        /// <param name="actualNamesExpression">開いた文書から照合先の名前を列挙するC#式。</param>
        /// <param name="itemKind">メッセージに表示する項目の種類。</param>
        /// <param name="allItemNamesExpression">欠落時の別種類項目の照合に使うC#式。対象外の場合はnull。</param>
        /// <returns>詳細メッセージ付きの検査コード。対象が0件なら空文字列。</returns>
        static string RequiredItemsValidation(
            string[] requiredNames,
            string actualNamesExpression,
            string itemKind,
            string? allItemNamesExpression) =>
            requiredNames.IsEmpty()
                ? ""
                : $$"""
                          {
                              var missingNames = new[] { {{string.Join(", ", requiredNames.Select(StringLiteral))}} }
                                  .Except({{actualNamesExpression}})
                                  .ToArray();

                              {{MissingNamesFilter(allItemNamesExpression)}}

                              if (missingNames.Length > 0)
                              {
                                  throw new DocumentMappingException(
                                      {{StringLiteral($"{itemKind}が不足しています: ")}} + string.Join(", ", missingNames));
                              }
                          }
                  """;

        /// <summary>
        /// 欠落を許す場合に、別種類で存在する名前だけ検査対象へ戻す生成コードです。
        /// </summary>
        static string MissingNamesFilter(string? allItemNamesExpression) =>
            allItemNamesExpression is null
                ? ""
                : $$"""
                              if (allowMissingTargets)
                              {
                                  missingNames = missingNames
                                      .Intersect({{allItemNamesExpression}})
                                      .ToArray();
                              }
                  """;

        /// <summary>
        /// 文書直下と同じ検査ブロックを明細ループ内へ配置できるよう、各行を1段深くします。
        /// </summary>
        /// <param name="source">インデントを追加する生成コード。</param>
        /// <returns>各行に4文字の空白を追加したC#コード。</returns>
        static string Indent(string source) =>
            "    " + source.Replace(Environment.NewLine, Environment.NewLine + "    ");
    }
}
