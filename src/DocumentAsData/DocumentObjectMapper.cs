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

    /// <summary>文字列の読み書きでは、文字列Content ControlのTagとMERGEFIELD名の両方から一致する一件を探します。</summary>
    static readonly ItemMapping stringMapping = new(
        typeof(string),
        (mapper, name) => (mapper.FindValueTarget(name) ?? throw new InvalidOperationException()).Text,
        (mapper, name, value) =>
            (mapper.FindValueTarget(name) ?? throw new DocumentMappingException()).Text = (string)value);

    /// <summary>オブジェクトの読み書きで扱う各プロパティ型に、その型の文書項目を読み書きする操作を割り当てます。</summary>
    static readonly ItemMapping[] itemMappings =
    [
        stringMapping,
        new(
            typeof(bool),
            (mapper, name) => (mapper.checkBoxes.FindByTag(name) ?? throw new DocumentMappingException()).IsChecked,
            (mapper, name, value) =>
                (mapper.checkBoxes.FindByTag(name) ?? throw new DocumentMappingException()).IsChecked = (bool)value),
        new(
            typeof(DateTimeOffset),
            (mapper, name) => (mapper.datePickers.FindByTag(name) ?? throw new DocumentMappingException()).SelectedDateTime,
            (mapper, name, value) =>
                (mapper.datePickers.FindByTag(name) ?? throw new DocumentMappingException()).SelectedDateTime = (DateTimeOffset)value)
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
    /// 指定した文書に対するオブジェクト対応付けを作成します。
    /// </summary>
    /// <param name="document">名前付き項目の読み書き対象となる文書。</param>
    internal DocumentObjectMapper(Document document)
        : this(document.ContentControls, document.MergeFields, document.CheckBoxes, document.DatePickers)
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
    internal DocumentObjectMapper(
        ContentControlCollection contentControls,
        MergeFieldCollection mergeFields,
        CheckBoxCollection checkBoxes,
        DatePickerCollection datePickers)
    {
        this.contentControls = contentControls;
        this.mergeFields = mergeFields;
        this.checkBoxes = checkBoxes;
        this.datePickers = datePickers;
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
            select new
            {
                Property = property,
                ItemName = attribute?.Name ?? ResolveReplacementItemName(property.Name)
            }
        ).ToArray();

        if (mappings.Any(it => it.Property.GetMethod?.IsPublic != true))
        {
            throw new DocumentMappingException();
        }

        if (mappings.Any(it => !IsSupportedPropertyType(it.Property.PropertyType)
            && !(repeatingSections is not null && typeof(System.Collections.IEnumerable).IsAssignableFrom(it.Property.PropertyType))))
        {
            throw new DocumentMappingException();
        }

        if (mappings.Select(it => it.ItemName).Distinct().Count() != mappings.Length)
        {
            throw new DocumentMappingException();
        }

        foreach (var mapping in mappings)
        {
            if (!IsSupportedPropertyType(mapping.Property.PropertyType))
            {
                var items = (System.Collections.IEnumerable)mapping.Property.GetValue(data)!;
                repeatingSections![mapping.ItemName].ReplaceObjects(items);
            }
            else
            {
                ReplaceValue(mapping.ItemName, mapping.Property.GetValue(data)!);
            }
        }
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
    /// オブジェクトとの対応付けで扱えるプロパティ型かを取得します。
    /// </summary>
    /// <param name="type">確認するプロパティ型。</param>
    /// <returns>対応している型の場合は<c>true</c>。</returns>
    static bool IsSupportedPropertyType(Type type) => FindItemMapping(type) is not null;

    /// <summary>型が完全に一致する読み書き規則を取得します。未対応の型をどう扱うかは呼び出し側が決めます。</summary>
    /// <param name="type">規則を探すプロパティ型または値の実行時型。</param>
    /// <returns>一致する規則。未対応の型の場合は <see langword="null"/>。</returns>
    static ItemMapping? FindItemMapping(Type type) =>
        itemMappings.FirstOrDefault(it => it.PropertyType == type);

    /// <summary>
    /// 値の実行時型から書き込み先の種類を選び、指定された名前の文書項目へ書き込みます。
    /// </summary>
    /// <param name="name">書き込む名前。</param>
    /// <param name="value">書き込む値。</param>
    /// <exception cref="DocumentMappingException">対応する文書項目が存在しない場合。</exception>
    void ReplaceValue(string name, object value) =>
        // nullは文字列の書き込み先へ従来どおり渡します。
        (FindItemMapping(value?.GetType() ?? typeof(string)) ?? stringMapping).Write(this, name, value!);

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
