using static Marimo.DocumentAsData.CodeGeneration.DocumentItemScopes;

namespace Marimo.DocumentAsData.CodeGeneration;

/// <summary>
/// 生成する型とプロパティの元名を、生成先の範囲ごとに診断します。
/// 文書を開く責務やC#コードの出力とは分離します。
/// </summary>
static class GeneratedNameDiagnostics
{
    /// <summary>
    /// 既存の操作APIや生成メソッドとの重複、生成コードが参照するコレクションの隠蔽を防ぐために予約する名前です。
    /// </summary>
    static readonly string[] ReservedMemberNames =
    [
        nameof(Document.Open),
        nameof(Document.Replace),
        nameof(Document.Save),
        nameof(Document.SaveAs),
        nameof(Document.Close),
        nameof(Document.Dispose),
        nameof(Document.MergeFields),
        nameof(Document.ContentControls),
        nameof(Document.CheckBoxes),
        nameof(Document.DatePickers),
        nameof(Document.RepeatingSections),
        DocumentWrapperComponents.ValidateRequiredItemsName
    ];

    /// <summary>
    /// 開いた文書の生成名を、文書名・プロパティ・明細型名の順に診断します。
    /// </summary>
    /// <param name="filePath">生成元の文書パス。</param>
    /// <param name="document">呼び出し元が開いた診断対象の文書。解放は呼び出し元が行います。</param>
    /// <param name="options">名前変換の設定。</param>
    /// <returns>生成名が空の場合や生成先で名前が衝突する場合の診断。</returns>
    internal static CodeGenerationDiagnostic[] Diagnose(
        string filePath,
        Document document,
        CodeGenerationOptions options)
    {
        var ordinaryPropertyNames =
            (from itemGroup in TopLevelItems(document)
             from name in itemGroup.Names
             select name).ToArray();
        SectionNames[] sections =
        [
            .. from section in document.RepeatingSections
               let tag = section.Tag
               select new SectionNames(
                   tag,
                   options.GeneratedName(tag).IdentifierComparisonKey,
                   options.DataTypeName(tag).IdentifierComparisonKey,
                   [.. from itemGroup in DetailItems(section)
                       from name in itemGroup.Names
                       select name])
        ];

        string[] documentProperties = [.. ordinaryPropertyNames, .. sections.Select(it => it.Tag)];
        var ordinaryProperties =
            ordinaryPropertyNames.ToLookup(it => options.GeneratedName(it).IdentifierComparisonKey, StringComparer.Ordinal);

        var documentName = Path.GetFileNameWithoutExtension(filePath);
        HashSet<string> reservedNames =
        [
            with(StringComparer.Ordinal),
            .. ReservedMemberNames,
            options.DocumentTypeName(documentName).IdentifierComparisonKey,
            options.DataTypeName(documentName).IdentifierComparisonKey
        ];

        HashSet<string> documentReservedNames = [with(StringComparer.Ordinal), .. reservedNames, nameof(Document.Read)];

        return
        [
            .. InvalidDocumentNameDiagnostics(documentName, options),
            .. PropertyNameDiagnostics(documentProperties, documentReservedNames, options),
            .. from section in sections
               from diagnostic in
                   PropertyNameDiagnostics(section.PropertyNames, reservedNames, options)
               select diagnostic,
            .. from section in sections
               let generatedTypeName = section.DetailTypeName
               from propertySection in sections
               where propertySection.DocumentPropertyName == generatedTypeName
               select new CodeGenerationDiagnostic(
                   true,
                   generatedTypeName,
                   [section.Tag, propertySection.Tag]),
            .. from section in sections
               from propertyName in ordinaryProperties[section.DetailTypeName]
               select new CodeGenerationDiagnostic(
                   true,
                   section.DetailTypeName,
                   [section.Tag, propertyName]),
            .. from section in sections
               let generatedTypeName = section.DetailTypeName
               from sourceNames in
                   from sourceName in section.PropertyNames
                   group sourceName by options.GeneratedName(sourceName).IdentifierComparisonKey
               where sourceNames.Key == generatedTypeName
                   && !RequiresPropertyNameDiagnostic(sourceNames, reservedNames)
               select new CodeGenerationDiagnostic(
                   true,
                   generatedTypeName,
                   [.. sourceNames]),
            .. from section in sections
               group section.Tag by section.DetailTypeName
               into sourceNames
               where sourceNames.Count() > 1
               select new CodeGenerationDiagnostic(
                   true,
                   sourceNames.Key,
                   [.. sourceNames])
        ];
    }

    /// <summary>セクションの生成先で比較する名前と、最初の明細の項目名を保持します。</summary>
    /// <param name="Tag">セクションの元Tag。</param>
    /// <param name="DocumentPropertyName">文書型に生成するプロパティの比較キー。</param>
    /// <param name="DetailTypeName">明細型の比較キー。</param>
    /// <param name="PropertyNames">明細型へ生成するプロパティの元名。</param>
    sealed record SectionNames(string Tag, string DocumentPropertyName, string DetailTypeName, string[] PropertyNames);

    /// <summary>
    /// 同じ生成先に属する元名だけをまとめ、重複・空名・予約名との衝突を診断します。
    /// </summary>
    /// <param name="propertyNames">同じ型へ生成するプロパティの元名。</param>
    /// <param name="reservedNames">既存メンバー名と生成型名。</param>
    /// <param name="options">識別子への変換設定。</param>
    /// <returns>元名の順に並ぶ診断。</returns>
    static IEnumerable<CodeGenerationDiagnostic> PropertyNameDiagnostics(
        IEnumerable<string> propertyNames,
        HashSet<string> reservedNames,
        CodeGenerationOptions options) =>
        from sourceName in propertyNames
        group sourceName by options.GeneratedName(sourceName).IdentifierComparisonKey
        into sourceNames
        where RequiresPropertyNameDiagnostic(sourceNames, reservedNames)
        select new CodeGenerationDiagnostic(
            true,
            sourceNames.Key,
            [.. sourceNames]);

    /// <summary>同じ生成名の項目群を通常のプロパティ名診断へ含めるか判定します。</summary>
    /// <param name="sourceNames">同じ生成名になる元名のグループ。</param>
    /// <param name="reservedNames">既存メンバー名と生成型名。</param>
    /// <returns>重複、空名、予約名との衝突がある場合は <see langword="true"/>。</returns>
    static bool RequiresPropertyNameDiagnostic(
        IGrouping<string, string> sourceNames,
        HashSet<string> reservedNames) =>
        sourceNames.Count() > 1
            || sourceNames.Key.IsEmpty()
            || reservedNames.Contains(sourceNames.Key);

    /// <summary>
    /// 生成Document型の名前を作れない文書ファイル名を診断します。
    /// </summary>
    /// <param name="sourceName">拡張子を除いた生成元の文書名。</param>
    /// <param name="options">コード生成時に適用する設定。</param>
    /// <returns>文書名が無効な場合は、その名前を示す診断。</returns>
    static IEnumerable<CodeGenerationDiagnostic> InvalidDocumentNameDiagnostics(
        string sourceName,
        CodeGenerationOptions options)
    {
        var generatedName = options.GeneratedName(sourceName);

        if (!generatedName.IsEmpty())
        {
            yield break;
        }

        yield return new CodeGenerationDiagnostic(
            true,
            generatedName,
            [sourceName],
            sourceName);
    }
}
