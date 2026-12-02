using static Marimo.DocumentAsData.CodeGeneration.DocumentItemScopes;

namespace Marimo.DocumentAsData.CodeGeneration;

/// <summary>
/// Documentラッパー生成で使用するテンプレート部品です。
/// </summary>
static partial class DocumentWrapperComponents
{
    /// <summary>生成Document型の必須項目検査メソッド名です。</summary>
    internal const string ValidateRequiredItemsName = "ValidateRequiredItems";

    /// <summary>
    /// 生成するC#ソースファイル全体を表すテンプレート部品です。
    /// </summary>
    /// <param name="filePath">生成元のWord文書のパス。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <param name="document">コード生成元の文書。</param>
    /// <returns>名前空間と文書型・データ型の宣言を含むC#コード。</returns>
    internal static string SourceFile(
        string filePath,
        CodeGenerationOptions options,
        Document document)
    {
        var documentName = Path.GetFileNameWithoutExtension(filePath);

        return
            $$"""
            using System;
            using System.IO;
            using System.Linq;
            using Marimo.DocumentAsData;

            namespace {{options.Namespace}};

            {{DocumentDeclaration(documentName, options, document)}}

            {{DataDeclaration(documentName, options, document)}}
            """;
    }

    /// <summary>
    /// 型付き文書の宣言を生成します。ファイルの構成とは分け、Open・項目検証・データ入出力をまとめます。
    /// </summary>
    /// <param name="documentName">拡張子を除いた生成元の文書名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <param name="document">コード生成元の文書。</param>
    /// <returns>型付き文書のC#コード。</returns>
    static string DocumentDeclaration(
        string documentName,
        CodeGenerationOptions options,
        Document document)
    {
        var typeName = options.DocumentTypeName(documentName);
        var dataTypeName = options.DataTypeName(documentName);

        return
            $$"""
            /// <summary>
            /// Word文書「{{documentName.EscapeAmpersands()}}」を型付きで表します。
            /// </summary>
            public partial class {{typeName}} : Document
            {
            {{OpenDeclarations(
                typeName,
                inputType: "string",
                inputName: "filePath",
                summary: "指定したファイルパスのWord文書を型付きで開きます。",
                inputDescription: "開くWord文書のファイルパス。")}}

            {{OpenDeclarations(
                typeName,
                inputType: "Stream",
                inputName: "stream",
                summary: "指定したStream上のWord文書を型付きで開きます。",
                inputDescription: "Word文書を保持するStream。")}}

            {{Validation.Declaration(document)}}

                /// <summary>
                /// Word文書全体のデータを読み込みます。
                /// </summary>
                /// <returns>文書内のデータを読み込んだオブジェクト。</returns>
                public global::{{options.Namespace}}.{{dataTypeName}} Read() =>
                    base.Read<global::{{options.Namespace}}.{{dataTypeName}}>();

                /// <summary>
                /// Word文書全体のデータを置換します。
                /// </summary>
                /// <param name="data">文書へ書き込むデータ。</param>
                public void Replace(global::{{options.Namespace}}.{{dataTypeName}} data) =>
                    base.Replace(data);
            {{ForEach([
                .. from itemGroup in TopLevelItems(document)
                   from name in itemGroup.Names
                   select DocumentPropertyDeclaration(itemGroup.Kind, name, options),
                .. from section in document.RepeatingSections
                   select RepeatingSectionDeclaration(section, options)
            ])}}
            }
            """;
    }

    /// <summary>
    /// 繰り返しセクションの明細データ型と、型付きで列挙・置換するプロパティを生成します。
    /// 最初の明細を、生成するプロパティの見本として使用します。
    /// </summary>
    /// <param name="section">生成元の繰り返しセクション。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>明細データ型と列挙プロパティのC#コード。</returns>
    static string RepeatingSectionDeclaration(RepeatingSection section, CodeGenerationOptions options)
    {
        var dataTypeName = options.DataTypeName(section.Tag);

        return $$"""

            /// <summary>
            /// 繰り返しセクション「{{section.Tag.EscapeAmpersands().EscapeLineBreaks()}}」を型付きで取得します。
            /// </summary>
            public RepeatingSection<{{dataTypeName}}> {{options.GeneratedName(section.Tag)}} =>
                new(RepeatingSections[{{StringLiteral(section.Tag)}}]);

            /// <summary>
            /// 繰り返しセクション「{{section.Tag.EscapeAmpersands().EscapeLineBreaks()}}」の明細1件分のデータです。
            /// </summary>
            public class {{dataTypeName}}
            {
            {{DataPropertyDeclarations(DetailItems(section), options)}}
            }
        """;
    }

    /// <summary>
    /// パスとStreamに共通するコンストラクターとOpenの宣言を生成します。
    /// 検証に失敗した文書は解放し、成功した文書だけを呼び出し元へ返します。
    /// </summary>
    /// <param name="typeName">生成するDocument型の名前。</param>
    /// <param name="inputType">文書を開くための引数の型名。</param>
    /// <param name="inputName">文書を開くための引数名。</param>
    /// <param name="summary">Openの概要を表すXMLコメント。</param>
    /// <param name="inputDescription">文書を開くための引数を説明するXMLコメント。</param>
    /// <returns>型付き文書内に配置するコンストラクターとOpenのC#コード。</returns>
    static string OpenDeclarations(
        string typeName,
        string inputType,
        string inputName,
        string summary,
        string inputDescription) =>
        $$"""
            {{typeName}}({{inputType}} {{inputName}}, bool allowMissingTargets)
                : base({{inputName}}, allowMissingTargets)
            {
            }

            /// <summary>
            /// {{summary}}
            /// </summary>
            /// <param name="{{inputName}}">{{inputDescription}}</param>
            /// <returns>開いた型付きWord文書。</returns>
            /// <exception cref="DocumentMappingException">
            /// 生成元の文書に対応する項目が不足している場合。
            /// 文字列項目は同名のMERGEFIELDまたは文字列Content Controlで読み取れます。
            /// </exception>
            public static new {{typeName}} Open({{inputType}} {{inputName}})
            {
                return Open({{inputName}}, allowMissingTargets: false);
            }

            /// <summary>
            /// {{summary}}
            /// </summary>
            /// <param name="{{inputName}}">{{inputDescription}}</param>
            /// <param name="allowMissingTargets">生成元にあった項目の欠落を許す場合はtrue。</param>
            /// <returns>開いた型付きWord文書。</returns>
            /// <exception cref="DocumentMappingException">
            /// 生成元にあった項目の欠落を許さない場合に、対応する項目が不足しているとき。
            /// </exception>
            public static new {{typeName}} Open({{inputType}} {{inputName}}, bool allowMissingTargets)
            {
                var document = new {{typeName}}({{inputName}}, allowMissingTargets);

                try
                {
                    document.{{ValidateRequiredItemsName}}(allowMissingTargets);
                    return document;
                }
                catch
                {
                    document.Dispose();
                    throw;
                }
            }
        """;

    /// <summary>
    /// Word文書全体のデータを表す型の宣言を生成します。
    /// </summary>
    /// <param name="documentName">拡張子を除いた生成元の文書名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <param name="document">コード生成元の文書。</param>
    /// <returns>文書データ型のC#コード。</returns>
    static string DataDeclaration(
        string documentName,
        CodeGenerationOptions options,
        Document document) =>
        $$"""
        /// <summary>
        /// Word文書「{{documentName.EscapeAmpersands()}}」のデータを表します。
        /// </summary>
        public partial class {{options.DataTypeName(documentName)}}
        {
        {{DataPropertyDeclarations(TopLevelItems(document), options)}}
        }
        """;

    /// <summary>
    /// 通常項目の種類に応じた読み書きのプロパティ宣言を選びます。
    /// </summary>
    static string DocumentPropertyDeclaration(ItemKind kind, string name, CodeGenerationOptions options) =>
        kind switch
        {
            ItemKind.MergeField => MergeFieldPropertyDeclaration(name, options),
            ItemKind.TextContentControl => TextContentControlPropertyDeclaration(name, options),
            ItemKind.CheckBox => CheckBoxPropertyDeclaration(name, options),
            ItemKind.DatePicker => DatePickerPropertyDeclaration(name, options),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

    /// <summary>
    /// 文書全体と明細のデータ型に共通する、値プロパティの並びを生成します。
    /// MERGEFIELDと文字列Content Controlは同じデータ型を使います。
    /// </summary>
    static string DataPropertyDeclarations(IEnumerable<ItemGroup> groups, CodeGenerationOptions options) =>
        ForEach(
            from itemGroup in groups
            from name in itemGroup.Names
            select itemGroup.Kind switch
            {
                ItemKind.MergeField or ItemKind.TextContentControl => DataTextPropertyDeclaration(name, options),
                ItemKind.CheckBox => DataCheckBoxPropertyDeclaration(name, options),
                ItemKind.DatePicker => DataDatePickerPropertyDeclaration(name, options),
                _ => throw new ArgumentOutOfRangeException(nameof(groups))
            });

    /// <summary>
    /// 文書データ型に、文字列項目を表すプロパティ宣言を生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する文書項目の名前。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>文字列項目プロパティのC#コード。</returns>
    static string DataTextPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options)
    {
        var propertyName = options.GeneratedName(itemName);

        return $$"""

            /// <summary>
            /// 文書項目「{{itemName.EscapeXmlCommentText()}}」の文字列を取得または設定します。
            /// </summary>
            {{DataItemNameAttributeDeclaration(itemName, propertyName)}}public string {{propertyName}} { get; set; } = "";
        """;
    }

    /// <summary>
    /// 文書データ型に、CheckBoxを表すプロパティ宣言を生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>CheckBoxプロパティのC#コード。</returns>
    static string DataCheckBoxPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options)
    {
        var propertyName = options.GeneratedName(itemName);

        return $$"""

            /// <summary>
            /// CheckBox「{{itemName.EscapeAmpersands().EscapeLineBreaks()}}」のチェック状態を取得または設定します。
            /// </summary>
            {{DataItemNameAttributeDeclaration(itemName, propertyName)}}public bool {{propertyName}} { get; set; }
        """;
    }

    /// <summary>
    /// 文書データ型に、DatePickerを表すプロパティ宣言を生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>DatePickerプロパティのC#コード。</returns>
    static string DataDatePickerPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options)
    {
        var propertyName = options.GeneratedName(itemName);

        return $$"""

            /// <summary>
            /// DatePicker「{{itemName.EscapeXmlCommentText()}}」の日時を取得または設定します。
            /// </summary>
            {{DataItemNameAttributeDeclaration(itemName, propertyName)}}public DateTimeOffset {{propertyName}} { get; set; }
        """;
    }

    /// <summary>
    /// 生成Dataプロパティ名が文書項目名と異なる場合に、ReadとReplaceへ元名を伝える属性を生成します。
    /// 先頭の@と書式文字はコンパイル後の識別子では無視されるため、元名と比較して属性を付けます。
    /// </summary>
    /// <param name="itemName">文書内の項目名またはTag。</param>
    /// <param name="propertyName">生成するC#プロパティ名。</param>
    /// <returns>属性と次行のインデント。元名を補う必要がない場合は空文字列。</returns>
    static string DataItemNameAttributeDeclaration(string itemName, string propertyName) =>
        itemName == propertyName.IdentifierComparisonKey
            ? ""
            : $"[DocumentItemName({StringLiteral(itemName)})]{Environment.NewLine}    ";

    /// <summary>
    /// MERGEFIELDを優先して文書の文字列を読み書きするプロパティを生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>MERGEFIELDプロパティのC#コード。</returns>
    static string MergeFieldPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options) =>
        $$"""

            /// <summary>
            /// MERGEFIELD「{{itemName.EscapeLineFeed()}}」の文字列を取得または設定します。
            /// </summary>
            /// <remarks>
            /// 読み取りと書き込みはMERGEFIELDを優先し、存在しない場合に同名の文字列Content Controlを使用します。
            /// どちらの種類も繰り返しセクション内の項目は対象にしません。
            /// </remarks>
            public string {{options.GeneratedName(itemName)}}
            {
        {{PropertyAccessors(
            $$"""
            (MergeFields.SingleOrDefault(it => !it.IsInRepeatingSection && it.Name == {{StringLiteral(itemName)}}) as IDocumentTextItem
                ?? ContentControls.Single(it => !it.IsInRepeatingSection && it.Tag == {{StringLiteral(itemName)}})).Text
            """)}}
            }
        """;

    /// <summary>
    /// 文書直下の日付入力欄で選択した日時を読み書きするプロパティを生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>DatePickerプロパティのC#コード。</returns>
    static string DatePickerPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options) =>
        $$"""

            /// <summary>
            /// DatePicker「{{itemName.EscapeXmlCommentText()}}」の日時を取得または設定します。
            /// </summary>
            /// <remarks>繰り返しセクション内の項目は対象にしません。</remarks>
            public DateTimeOffset {{options.GeneratedName(itemName)}}
            {
        {{PropertyAccessors(
            $"DatePickers.Single(it => !it.IsInRepeatingSection && it.Tag == {StringLiteral(itemName)}).SelectedDateTime")}}
            }
        """;

    /// <summary>
    /// 文書直下のチェックボックスの選択状態を読み書きするプロパティを生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>CheckBoxプロパティのC#コード。</returns>
    static string CheckBoxPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options) =>
        $$"""

            /// <summary>
            /// CheckBox「{{itemName.EscapeAmpersands().EscapeLineBreaks()}}」のチェック状態を取得または設定します。
            /// </summary>
            /// <remarks>繰り返しセクション内の項目は対象にしません。</remarks>
            public bool {{options.GeneratedName(itemName)}}
            {
        {{PropertyAccessors(
            $"CheckBoxes.Single(it => !it.IsInRepeatingSection && it.Tag == {StringLiteral(itemName)}).IsChecked")}}
            }
        """;

    /// <summary>
    /// 文字列Content Controlを優先して文書の文字列を読み書きするプロパティを生成します。
    /// </summary>
    /// <param name="itemName">プロパティとして公開する項目の元名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>文字列Content ControlプロパティのC#コード。</returns>
    static string TextContentControlPropertyDeclaration(
        string itemName,
        CodeGenerationOptions options) =>
        $$"""

            /// <summary>
            /// 文字列Content Control「{{itemName.EscapeXmlCommentText()}}」の文字列を取得または設定します。
            /// </summary>
            /// <remarks>
            /// 読み取りと書き込みは文字列Content Controlを優先し、存在しない場合に同名のMERGEFIELDを使用します。
            /// どちらの種類も繰り返しセクション内の項目は対象にしません。
            /// </remarks>
            public string {{options.GeneratedName(itemName)}}
            {
        {{PropertyAccessors(
            $$"""
            (ContentControls.SingleOrDefault(it => !it.IsInRepeatingSection && it.Tag == {{StringLiteral(itemName)}}) as IDocumentTextItem
                ?? MergeFields.Single(it => !it.IsInRepeatingSection && it.Name == {{StringLiteral(itemName)}})).Text
            """)}}
            }
        """;

    /// <summary>
    /// 同じ値へのアクセス式からgetterとsetterを生成し、検索条件のずれを防ぎます。
    /// 生成先へメンバーやキャッシュは追加せず、アクセスごとの検索を維持します。
    /// </summary>
    /// <param name="valueExpression">読み取りと代入の両方に使うC#式。続行の字下げは相対指定です。</param>
    /// <returns>プロパティ本体のインデントを含むアクセサー宣言。</returns>
    static string PropertyAccessors(string valueExpression)
    {
        var indentedExpression = valueExpression.Replace(Environment.NewLine, Environment.NewLine + "        ");

        return $$"""
                get => {{indentedExpression}};
                set => {{indentedExpression}} = value;
        """;
    }

    /// <summary>
    /// 複数のテンプレート部品を、生成ソース上の行単位で連結します。
    /// </summary>
    static string ForEach(IEnumerable<string> generatedBlocks) =>
        string.Join(Environment.NewLine, generatedBlocks);

    /// <summary>
    /// 生成コード内へ埋め込む文字列リテラルを作ります。
    /// </summary>
    static string StringLiteral(string value) =>
        "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").EscapeLineBreaks() + "\"";

    /// <summary>文書の名前をC#の文字列リテラルやXMLコメントに埋め込む際のエスケープを扱います。</summary>
    /// <param name="self">生成ソースに含める文書の名前またはタグ。</param>
    extension(string self)
    {
        /// <summary>
        /// XMLコメントのテキストとして解釈でき、生成ソースの行を分断しない形に変換します。
        /// </summary>
        string EscapeXmlCommentText() =>
            self.EscapeAmpersands().Replace("<", "&lt;").EscapeLineBreaks();

        /// <summary>
        /// LFを可視のエスケープ表記へ変換し、生成ソースの行が分断されるのを防ぎます。
        /// </summary>
        string EscapeLineFeed() =>
            self.Replace("\n", "\\n");

        /// <summary>
        /// CR、LF、U+0085、Unicode行区切りと段落区切りを可視のエスケープ表記へ変換します。
        /// 文字列リテラルでは、元のバックスラッシュをエスケープした後に呼び出します。
        /// </summary>
        string EscapeLineBreaks() =>
            self.Replace("\r", "\\r")
                .EscapeLineFeed()
                .Replace("\u0085", "\\u0085")
                .Replace("\u2028", "\\u2028")
                .Replace("\u2029", "\\u2029");

        /// <summary>
        /// 名前に含まれるアンパサンドがXMLコメントでエンティティとして解釈されるのを防ぎます。
        /// </summary>
        string EscapeAmpersands() =>
            self.Replace("&", "&amp;");
    }
}
