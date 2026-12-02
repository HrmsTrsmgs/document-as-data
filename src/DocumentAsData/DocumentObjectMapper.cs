using System.Collections;
using System.Reflection;

using Marimo.DocumentAsData.CodeGeneration;

namespace Marimo.DocumentAsData;

/// <summary>
/// 文書内の名前付き項目とオブジェクトのプロパティを対応付けます。
/// </summary>
sealed class DocumentObjectMapper
{
    /// <summary>プロパティの型と、対応する文書項目への読み書きを一組として保持します。</summary>
    /// <param name="PropertyType">この対応付けで扱うプロパティの型。</param>
    /// <param name="Read">対象範囲から名前で項目を特定し、その値を返す操作。</param>
    /// <param name="Write">同じ範囲の項目へ、プロパティから取得した値を設定する操作。</param>
    sealed record ItemMapping(
        Type PropertyType,
        Func<DocumentObjectMapper, string, object> Read,
        Action<DocumentObjectMapper, string, object> Write);

    /// <summary>オブジェクトの読み書きで扱う各プロパティ型に、その型の文書項目を読み書きする操作を割り当てます。</summary>
    static readonly ItemMapping[] itemMappings =
    [
        new(
            typeof(string),
            (mapper, name) => (mapper.FindValueTarget(name) ?? throw new InvalidOperationException()).Text,
            (mapper, name, value) =>
                mapper.ValidateTypedWriteTarget(mapper.FindValueTarget(name), name)?.Text = (string)value),
        new(
            typeof(bool),
            (mapper, name) => (mapper.checkBoxes.FindByTag(name) ?? throw new DocumentMappingException()).IsChecked,
            (mapper, name, value) =>
                mapper.ValidateTypedWriteTarget(mapper.checkBoxes.FindByTag(name), name)?.IsChecked = (bool)value),
        new(
            typeof(DateTimeOffset),
            (mapper, name) => (mapper.datePickers.FindByTag(name) ?? throw new DocumentMappingException()).SelectedDateTime,
            (mapper, name, value) =>
                mapper.ValidateTypedWriteTarget(mapper.datePickers.FindByTag(name), name)?.SelectedDateTime = (DateTimeOffset)value)
    ];

    /// <summary>
    /// 対応付けの対象範囲にある文字列Content Controlです。
    /// </summary>
    readonly ContentControlCollection contentControls;

    /// <summary>
    /// 対応付けの対象範囲にあるMERGEFIELDです。
    /// </summary>
    readonly MergeFieldCollection mergeFields;

    /// <summary>
    /// 対応付けの対象範囲にあるチェックボックスです。
    /// </summary>
    readonly CheckBoxCollection checkBoxes;

    /// <summary>
    /// 対応付けの対象範囲にある日付選択Content Controlです。
    /// </summary>
    readonly DatePickerCollection datePickers;

    /// <summary>文書全体の繰り返しセクションです。</summary>
    readonly RepeatingSectionCollection? repeatingSections;

    /// <summary>
    /// 対応する文書項目がない場合に書き込みを飛ばすかを保持します。
    /// </summary>
    readonly bool allowMissingTargets;

    /// <summary>
    /// 対応する文書項目がない場合に書き込みを飛ばすかを取得します。
    /// </summary>
    internal bool AllowMissingTargets => allowMissingTargets;

    /// <summary>
    /// 指定した文書に対するオブジェクト対応付けを作成します。
    /// </summary>
    /// <param name="document">名前付き項目の読み書き対象となる文書。</param>
    /// <param name="allowMissingTargets">書き込み先の欠落を許す場合は<c>true</c>。</param>
    internal DocumentObjectMapper(Document document, bool allowMissingTargets)
        : this(
            document.ContentControls,
            document.MergeFields,
            document.CheckBoxes,
            document.DatePickers,
            allowMissingTargets)
    {
        repeatingSections = document.RepeatingSections;
    }

    /// <summary>
    /// 同じ検索範囲に属する項目を、オブジェクト対応付けの対象にします。
    /// </summary>
    /// <param name="contentControls">文字列Content Control。</param>
    /// <param name="mergeFields">MERGEFIELD。</param>
    /// <param name="checkBoxes">チェックボックス。</param>
    /// <param name="datePickers">日付選択Content Control。</param>
    /// <param name="allowMissingTargets">書き込み先の欠落を許す場合は<c>true</c>。</param>
    internal DocumentObjectMapper(
        ContentControlCollection contentControls,
        MergeFieldCollection mergeFields,
        CheckBoxCollection checkBoxes,
        DatePickerCollection datePickers,
        bool allowMissingTargets)
    {
        this.contentControls = contentControls;
        this.mergeFields = mergeFields;
        this.checkBoxes = checkBoxes;
        this.datePickers = datePickers;
        this.allowMissingTargets = allowMissingTargets;
    }

    /// <summary>
    /// 文書内のContent ControlまたはMERGEFIELDを、指定した型のpublicなインスタンスプロパティへ対応付けて読み込みます。
    /// 対応属性がない場合、文字列Content Control、CheckBox、日付選択のTagとMERGEFIELD名をC#識別子へ変換して照合します。
    /// </summary>
    /// <typeparam name="T">文書のデータを読み込む型。</typeparam>
    /// <returns>文書内のデータを読み込んだオブジェクト。</returns>
    /// <exception cref="InvalidOperationException">文字列の読み込み先に対応する項目がないか、名前から対象を一つに決められない場合。</exception>
    /// <exception cref="DocumentMappingException">
    /// 未対応のプロパティ型を含む場合、または bool・DateTimeOffset に対応する項目が見つからない場合。
    /// </exception>
    internal T Read<T>()
    {
        // 値型でも各SetValueが同じインスタンスを更新するよう、一度だけボックス化します。
        object? data = Activator.CreateInstance<T>();

        foreach (var (property, value) in
            from property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            let name = property.GetCustomAttribute<DocumentItemNameAttribute>()?.Name
                ?? ResolveItemName(property.Name)
            select (property, ReadValue(name, property.PropertyType)))
        {
            property.SetValue(data, value);
        }

        // Tとして生成した値を戻します。nullの場合も、元のTが許すnullのまま返します。
        return (T)data!;
    }

    /// <summary>
    /// 読み込み先のプロパティ型に対応する種類の項目を、指定された名前で読み取ります。
    /// </summary>
    /// <param name="name">読み込む名前。</param>
    /// <param name="propertyType">読み込み先のプロパティ型。</param>
    /// <returns>文書から読み込んだ値。</returns>
    object ReadValue(string name, Type propertyType) =>
        (FindItemMapping(propertyType) ?? throw new DocumentMappingException()).Read(this, name);

    /// <summary>
    /// 指定したオブジェクトのプロパティを、対応するContent ControlまたはMERGEFIELDへ書き込みます。
    /// 対応属性がない場合、文字列Content Control、CheckBox、日付選択のTagとMERGEFIELD名をC#識別子へ変換して照合します。
    /// </summary>
    /// <typeparam name="T">文書へ書き込むデータの型。</typeparam>
    /// <param name="data">文書へ書き込むデータ。</param>
    /// <exception cref="DocumentMappingException">
    /// プロパティに対応する文書項目が存在しないか、
    /// 複数のプロパティが同じ文書項目に対応するか、
    /// DocumentItemName属性を指定したプロパティにpublicなgetterがないか、
    /// プロパティの型に対応していない場合。
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// 複数の文書項目がプロパティ名に一致し、対象を一つに決められない場合。
    /// </exception>
    internal void Replace<T>(T data) => Replace(data, typeof(T));

    /// <summary>指定した型のプロパティを文書へ書き込みます。</summary>
    /// <param name="data">書き込むデータ。</param>
    /// <param name="dataType">対応付けるプロパティを持つ型。</param>
    internal void Replace(object? data, Type dataType)
    {
        var mappings = GetReplacementMappings(dataType);
        var repeatingValues =
            !allowMissingTargets && repeatingSections is { } sections
                ? PrepareRepeatingValues(sections).ToDictionary()
                : null;

        foreach (var (property, itemName, write) in mappings)
        {
            // 未対応の型は検証済みで、nullの値も書き込み先へそのまま渡します。
            write!(this, itemName, repeatingValues is not null && repeatingValues.TryGetValue(property, out var value)
                ? value!
                : property.GetValue(data)!);
        }

        IEnumerable<(PropertyInfo Property, object[]? Items)> PrepareRepeatingValues(RepeatingSectionCollection sectionTargets)
        {
            foreach (var (property, itemName, _) in
                from mapping in mappings
                where IsRepeatingSectionPropertyType(mapping.Property.PropertyType)
                select mapping)
            {
                var items = (IEnumerable?)property.GetValue(data);
                var preparedItems = items?.Cast<object>().ToArray();
                if (preparedItems is not null)
                {
                    sectionTargets[itemName].ValidateRequiredTargets(preparedItems);
                }

                yield return (property, preparedItems);
            }
        }
    }

    /// <summary>
    /// 指定されたデータ型の書き込み先を、この明細内で確認します。
    /// </summary>
    /// <param name="dataType">明細へ書き込むデータの型。</param>
    internal void ValidateRequiredTargets(Type dataType) =>
        _ = GetReplacementMappings(dataType);

    /// <summary>
    /// 書き込み前に名前・型・必須書き込み先を検証した対応付けを取得します。
    /// </summary>
    /// <param name="dataType">文書へ書き込むデータの型。</param>
    /// <returns>検証済みのプロパティ、文書項目名、書き込み操作。</returns>
    (PropertyInfo Property, string ItemName, Action<DocumentObjectMapper, string, object>? Write)[]
        GetReplacementMappings(Type dataType)
    {
        // 対応属性で名前が決まらない最初のプロパティを処理するときに、今回の名前解決用の索引を作ります。
        ILookup<string, string>? namesByIdentifier = null;

        string ResolveReplacementItemName(string propertyName)
        {
            namesByIdentifier ??= GetItemNames()
                .ToLookup(it => it.ToCSharpIdentifier(), StringComparer.Ordinal);

            return namesByIdentifier[propertyName].SingleOrDefault() ?? propertyName;
        }

        var mappings = (
            from property in dataType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            let attribute = property.GetCustomAttribute<DocumentItemNameAttribute>()
            where attribute is not null || property.GetMethod?.IsPublic == true
            select (Property: property,
                ItemName: attribute?.Name ?? ResolveReplacementItemName(property.Name),
                Write: FindPropertyWriter(property.PropertyType))
        ).ToArray();

        if (mappings.Any(it => it.Property.GetMethod?.IsPublic != true))
        {
            throw new DocumentMappingException();
        }

        if (mappings.Any(it => it.Write is null))
        {
            throw new DocumentMappingException();
        }

        if (mappings.Select(it => it.ItemName).Distinct().Count() != mappings.Length)
        {
            throw new DocumentMappingException();
        }

        if (!allowMissingTargets)
        {
            var (missingProperty, missingItemName, _) =
                mappings.FirstOrDefault(
                    it =>
                        it.Property.PropertyType == typeof(string) && FindValueTarget(it.ItemName) is null ||
                        it.Property.PropertyType == typeof(bool) && checkBoxes.FindByTag(it.ItemName) is null ||
                        it.Property.PropertyType == typeof(DateTimeOffset) && datePickers.FindByTag(it.ItemName) is null ||
                        repeatingSections is { } sections &&
                            IsRepeatingSectionPropertyType(it.Property.PropertyType) &&
                            sections.FindByTag(it.ItemName) is null);

            if (missingProperty is not null)
            {
                throw new DocumentMappingException("文書項目が不足しています: " + missingItemName);
            }
        }

        return mappings;
    }

    /// <summary>
    /// 読み込み時は、プロパティのsetterで文書が変わり得るため、文書項目名をプロパティごとに取得します。
    /// </summary>
    /// <param name="propertyName">読み込み先のプロパティ名。</param>
    /// <returns>対応するTagまたはMERGEFIELD名、該当しなければ元のプロパティ名。</returns>
    string ResolveItemName(string propertyName) =>
        (
            from name in GetItemNames()
            where name.ToCSharpIdentifier() == propertyName
            select name
        ).SingleOrDefault() ?? propertyName;

    /// <summary>
    /// 識別子に変換する前に、対象のTagとMERGEFIELD名をすべて読み出します。
    /// </summary>
    IEnumerable<string> GetItemNames() =>
    [
        .. contentControls.Select(it => it.Tag),
        .. mergeFields.Select(it => it.Name),
        .. checkBoxes.Select(it => it.Tag),
        .. datePickers.Select(it => it.Tag)
    ];

    /// <summary>
    /// プロパティの型と対象範囲に対応する書き込み操作を取得します。
    /// 明細リストは繰り返しセクションを検索できる文書全体の対応付けで扱います。
    /// </summary>
    /// <param name="type">対応付けるプロパティの型。</param>
    /// <returns>書き込み操作。未対応の型の場合は<see langword="null"/>。</returns>
    Action<DocumentObjectMapper, string, object>? FindPropertyWriter(Type type)
    {
        if (FindItemMapping(type) is { } mapping)
        {
            return mapping.Write;
        }

        if (repeatingSections is { } sections && IsRepeatingSectionPropertyType(type))
        {
            return (_, name, value) =>
                ValidateTypedWriteTarget(sections.FindByTag(name), name)?.ReplaceObjects((IEnumerable)value);
        }

        return null;
    }

    /// <summary>
    /// 指定した型が繰り返しセクションを書き込む型かを判定します。
    /// </summary>
    /// <param name="type">判定するプロパティ型。</param>
    /// <returns>文字列などの項目型に該当せず、列挙可能な型の場合はtrue。</returns>
    static bool IsRepeatingSectionPropertyType(Type type) =>
        FindItemMapping(type) is null && typeof(IEnumerable).IsAssignableFrom(type);

    /// <summary>型が完全に一致する読み書き規則を取得します。未対応の型をどう扱うかは呼び出し側が決めます。</summary>
    /// <param name="type">規則を探すプロパティ型。</param>
    /// <returns>一致する規則。未対応の型の場合は <see langword="null"/>。</returns>
    static ItemMapping? FindItemMapping(Type type) =>
        itemMappings.FirstOrDefault(it => it.PropertyType == type);

    /// <summary>
    /// 書き込み先が必須の場合に、欠落をエラーにします。
    /// </summary>
    /// <typeparam name="TTarget">書き込み先の項目型。</typeparam>
    /// <param name="target">文書で見つかった書き込み先。</param>
    /// <returns>書き込み先。欠落を許可しており対応先がない場合はnull。</returns>
    /// <exception cref="DocumentMappingException">欠落を許可しておらず、書き込み先が存在しない場合。</exception>
    TTarget? ValidateWriteTarget<TTarget>(TTarget? target)
        where TTarget : class =>
        target ?? (allowMissingTargets ? null : throw new DocumentMappingException());

    /// <summary>
    /// 値を書き込むとき、書き込み先の欠落が別種類の項目との名前衝突でないことを確認します。
    /// </summary>
    /// <typeparam name="TTarget">書き込み先の項目型。</typeparam>
    /// <param name="target">文書で見つかった書き込み先。</param>
    /// <param name="name">書き込み対象の名前。</param>
    /// <returns>書き込み先。欠落を許可しており対応先がない場合はnull。</returns>
    /// <exception cref="DocumentMappingException">同名の別種類項目が存在する場合。</exception>
    TTarget? ValidateTypedWriteTarget<TTarget>(TTarget? target, string name)
        where TTarget : class
    {
        var writeTarget = ValidateWriteTarget(target);

        if (writeTarget is null &&
            (GetItemNames().Contains(name) || repeatingSections?.FindByTag(name) is not null))
        {
            throw new DocumentMappingException();
        }

        return writeTarget;
    }

    /// <summary>
    /// 同じ名前のContent ControlとMERGEFIELDから、一件だけある読み書き対象を取得します。
    /// </summary>
    /// <param name="name">取得する名前。</param>
    /// <returns>取得した文字列データ項目。存在しない場合はnull。</returns>
    /// <exception cref="InvalidOperationException">同じ名前の対象が複数存在する場合。</exception>
    IDocumentTextItem? FindValueTarget(string name)
    {
        IEnumerable<IDocumentTextItem> targets =
        [
            .. from contentControl in contentControls
               where contentControl.Tag == name
               select contentControl,
            .. from mergeField in mergeFields
               where mergeField.Name == name
               select mergeField
        ];

        return targets.SingleOrDefault();
    }
}
