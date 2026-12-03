using DocumentFormat.OpenXml;
using Validation = DocumentFormat.OpenXml.Validation;

namespace Marimo.DocumentAsData;

/// <summary>
/// ファイルまたはストリームから開いたDOCXの名前付き項目を読み書きします。
/// </summary>
public partial class Document : IDisposable
{
    /// <summary>
    /// SDK文書と入出力リソースを同じ生存期間で管理します。
    /// </summary>
    readonly DocumentSession session;

    /// <summary>
    /// 文書内の名前付き項目とオブジェクトのプロパティを対応付けます。
    /// </summary>
    readonly DocumentItemScope items;

    /// <summary>
    /// 項目の欠落を許す設定を取得します。
    /// </summary>
    internal bool AllowMissingTargets => items.Mapper.AllowMissingTargets;

    /// <summary>
    /// 同じOOXML要素を参照するMERGEFIELDを、文書内の各コレクションで共有します。
    /// </summary>
    internal OpenXmlElementCache<MergeField> MergeFieldCache { get; } = new();

    /// <summary>
    /// 派生した型付き文書から、指定したDOCXファイルを開きます。
    /// </summary>
    /// <param name="filePath">開くDOCXファイルのパス。</param>
    /// <exception cref="InvalidDataException">ファイルの内容が0バイトの場合。</exception>
    protected Document(string filePath)
        : this(filePath, allowMissingTargets: false)
    {
    }

    /// <summary>
    /// 欠落を許す設定とともに、派生した型付き文書から指定したDOCXファイルを開きます。
    /// </summary>
    /// <param name="filePath">開くDOCXファイルのパス。</param>
    /// <param name="allowMissingTargets">書き込み先の欠落を許す場合は<c>true</c>。</param>
    protected Document(string filePath, bool allowMissingTargets)
        : this(DocumentSession.Open(filePath), allowMissingTargets)
    {
    }

    /// <summary>
    /// 派生した型付き文書から、指定したストリーム上のDOCX文書を開きます。
    /// </summary>
    /// <param name="stream">現在位置からDOCXを同期読み取りできる、呼び出し側所有のストリーム。</param>
    /// <exception cref="InvalidDataException">現在位置以降にデータがない場合。</exception>
    /// <remarks>
    /// 入力の現在位置を文書の先頭として扱います。読み取り専用・非シークの入力も使用できます。
    /// 入力の内容は変更しません。文書を閉じるまで入力を開いておき、使用後は呼び出し側で破棄してください。
    /// <see cref="Save"/> を呼ぶと <see cref="NotSupportedException"/> が発生します。編集結果は別のファイルまたはストリームへ <c>SaveAs</c> で保存してください。
    /// </remarks>
    protected Document(Stream stream)
        : this(stream, allowMissingTargets: false)
    {
    }

    /// <summary>
    /// 欠落を許す設定とともに、派生した型付き文書から指定したストリーム上のDOCX文書を開きます。
    /// </summary>
    /// <param name="stream">現在位置からDOCX文書を読み取れるストリーム。</param>
    /// <param name="allowMissingTargets">書き込み先の欠落を許す場合は<c>true</c>。</param>
    protected Document(Stream stream, bool allowMissingTargets)
        : this(DocumentSession.Open(stream), allowMissingTargets)
    {
    }

    /// <summary>
    /// 開いた文書のセッションを保持し、名前付き項目とオブジェクトの対応付けを初期化します。
    /// </summary>
    /// <param name="session">SDK文書と入出力リソースを所有するセッション。</param>
    /// <param name="allowMissingTargets">書き込み先の欠落を許す場合は<c>true</c>。</param>
    Document(DocumentSession session, bool allowMissingTargets)
    {
        this.session = session;
        try
        {
            RepeatingSections = new(this);
            items = new(this, Elements, allowMissingTargets, RepeatingSections);
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    /// <summary>
    /// 本文に含まれるOOXML要素を文書順に取得します。
    /// </summary>
    internal IEnumerable<OpenXmlElement> Elements =>
        session.Document.MainDocumentPart?.Document?.Descendants() ?? [];

    /// <summary>
    /// 指定したDOCXファイルを、保存元を変更しない作業コピーとして開きます。
    /// </summary>
    /// <param name="filePath">開くDOCXファイルのパス。</param>
    /// <returns>元ファイルを開いたまま保持する文書。使用後は破棄してください。</returns>
    /// <exception cref="InvalidDataException">ファイルの内容が0バイトの場合。</exception>
    public static Document Open(string filePath) =>
        new(filePath);

    /// <summary>
    /// 指定したDOCXファイルを、必要に応じて検証し、保存元を変更しない作業コピーとして開きます。
    /// </summary>
    /// <param name="filePath">開くDOCXファイルのパス。</param>
    /// <param name="validate">開く文書をOpen XMLとして検証する場合は<c>true</c>。</param>
    /// <returns>元ファイルを開いたまま保持する文書。使用後は破棄してください。</returns>
    /// <exception cref="InvalidDataException">
    /// ファイルの内容が0バイト、または<paramref name="validate" />が<c>true</c>で文書にOpen XML検証エラーがある場合。
    /// </exception>
    public static Document Open(string filePath, bool validate) =>
        ValidateIfRequested(Open(filePath), validate);

    /// <summary>
    /// 指定したストリーム上のDOCX文書を開きます。
    /// </summary>
    /// <param name="stream">現在位置からDOCXを同期読み取りできる、呼び出し側所有のストリーム。</param>
    /// <returns>開いた文書。</returns>
    /// <exception cref="InvalidDataException">現在位置以降にデータがない場合。</exception>
    /// <remarks>
    /// 入力の現在位置を文書の先頭として扱います。読み取り専用・非シークの入力も使用できます。
    /// 入力の内容は変更しません。文書を閉じるまで入力を開いておき、使用後は呼び出し側で破棄してください。
    /// <see cref="Save"/> を呼ぶと <see cref="NotSupportedException"/> が発生します。編集結果は別のファイルまたはストリームへ <c>SaveAs</c> で保存してください。
    /// </remarks>
    public static Document Open(Stream stream) =>
        new(stream);

    /// <summary>
    /// 指定したストリーム上のDOCX文書を開きます。
    /// </summary>
    /// <param name="stream">現在位置からDOCXを同期読み取りできる、呼び出し側所有のストリーム。</param>
    /// <param name="validate">開く文書をOpen XMLとして検証する場合は<c>true</c>。</param>
    /// <returns>開いた文書。</returns>
    /// <exception cref="InvalidDataException">
    /// 現在位置以降にデータがない、または<paramref name="validate" />が<c>true</c>で文書にOpen XML検証エラーがある場合。
    /// </exception>
    /// <remarks>
    /// 入力の現在位置を文書の先頭として扱います。読み取り専用・非シークの入力も使用できます。
    /// 入力の内容は変更しません。文書を閉じるまで入力を開いておき、使用後は呼び出し側で破棄してください。
    /// <see cref="Save"/> を呼ぶと <see cref="NotSupportedException"/> が発生します。編集結果は別のファイルまたはストリームへ <c>SaveAs</c> で保存してください。
    /// </remarks>
    public static Document Open(Stream stream, bool validate) =>
        ValidateIfRequested(Open(stream), validate);

    /// <summary>
    /// 指定された場合だけ、チェックボックスと繰り返しセクションを含むOffice 2013のOpen XMLとして検証します。
    /// </summary>
    /// <param name="opened">検証対象の文書。</param>
    /// <param name="validate">文書を検証する場合は<c>true</c>。</param>
    /// <returns>検証が不要または検証に成功した文書。</returns>
    /// <exception cref="InvalidDataException">Open XML検証エラーがある場合。</exception>
    static Document ValidateIfRequested(Document opened, bool validate)
    {
        if (!validate || !new Validation.OpenXmlValidator(FileFormatVersions.Office2013)
                .Validate(opened.session.Document).Any())
        {
            return opened;
        }

        opened.Dispose();
        throw new InvalidDataException();
    }

    /// <summary>
    /// 文書内のContent ControlまたはMERGEFIELDを、指定した型のプロパティへ対応付けて読み込みます。
    /// </summary>
    /// <remarks>
    /// DocumentItemName属性に指定した元名を優先します。属性がない場合は文書内の名前・Tagを
    /// C#識別子へ変換してプロパティ名と照合し、該当がなければプロパティ名をそのまま使います。
    /// 読み込み先には、値を設定できる引数なしの public インスタンスプロパティを用意してください。
    /// string には文字列Content ControlまたはMERGEFIELD、bool にはチェックボックス、DateTimeOffset には日付選択が対応します。
    /// </remarks>
    /// <typeparam name="T">引数なしでインスタンスを生成できる読み込み先の型。</typeparam>
    /// <returns>文書内のデータを読み込んだオブジェクト。</returns>
    /// <exception cref="InvalidOperationException">文字列に対応する項目が見つからないか、対象を一つに決められない場合。</exception>
    /// <exception cref="NotSupportedException">読み込むコントロールまたは親の繰り返しセクションがWordのXMLマッピングを使用している場合。</exception>
    /// <exception cref="DocumentMappingException">
    /// 未対応のプロパティ型を含む場合、または bool・DateTimeOffset に対応する項目が見つからない場合。
    /// </exception>
    public T Read<T>() =>
        items.Mapper.Read<T>();

    /// <summary>
    /// 指定したオブジェクトのpublicなインスタンスプロパティを、対応するContent ControlまたはMERGEFIELDへ書き込みます。
    /// staticプロパティは書き込み元として使用しません。
    /// </summary>
    /// <remarks>
    /// DocumentItemName属性に指定した元名を優先します。属性がない場合は文書内の名前・Tagを
    /// C#識別子へ変換してプロパティ名と照合し、該当がなければプロパティ名をそのまま使います。
    /// 通常の文字列項目、CheckBox、またはDatePickerが欠けており欠落許容が無効な場合は、文書を書き換える前に失敗します。
    /// </remarks>
    /// <typeparam name="T">文書へ書き込むデータの型。</typeparam>
    /// <param name="data">文書へ書き込むデータ。</param>
    /// <exception cref="DocumentMappingException">
    /// プロパティに対応する文書項目が存在しないか、
    /// 複数のプロパティが同じ文書項目に対応するか、
    /// DocumentItemName属性を指定したプロパティにpublicなgetterがないか、
    /// プロパティの型に対応していない場合。
    /// </exception>
    /// <exception cref="NotSupportedException">書き込むコントロールまたは親の繰り返しセクションがWordのXMLマッピングを使用している場合。</exception>
    /// <exception cref="InvalidOperationException">
    /// 複数の文書項目がプロパティ名に一致し、対象を一つに決められない場合。
    /// </exception>
    public void Replace<T>(T data) =>
        items.Mapper.Replace(data);

    /// <summary>
    /// 本文のMERGEFIELDを名前で検索・列挙するためのコレクションです。
    /// </summary>
    public MergeFieldCollection MergeFields => items.MergeFields;

    /// <summary>
    /// 本文の文字列Content ControlをTagで検索・列挙するためのコレクションです。
    /// </summary>
    public ContentControlCollection ContentControls => items.ContentControls;

    /// <summary>
    /// 本文のチェックボックスをTagで検索・列挙するためのコレクションです。
    /// </summary>
    public CheckBoxCollection CheckBoxes => items.CheckBoxes;

    /// <summary>
    /// 本文の日付選択Content ControlをTagで検索・列挙するためのコレクションです。
    /// </summary>
    public DatePickerCollection DatePickers => items.DatePickers;

    /// <summary>
    /// 本文にある繰り返しセクションをTagで検索・列挙するためのコレクションです。
    /// </summary>
    public RepeatingSectionCollection RepeatingSections { get; }

    /// <summary>
    /// 開いた元のファイルへ変更を保存します。Streamから開いた文書には使用できません。
    /// </summary>
    /// <exception cref="NotSupportedException">Streamから開いた文書の場合。</exception>
    /// <exception cref="ObjectDisposedException">ファイルから開いた文書が既に閉じられている場合。</exception>
    public void Save() =>
        session.Save(GetType());

    /// <summary>
    /// 保存元を変更せず、文書を別のDOCXファイルとして保存します。
    /// </summary>
    /// <param name="filePath">保存元とは別のDOCXファイルのパス。</param>
    /// <exception cref="ObjectDisposedException">文書が既に閉じられている場合。</exception>
    public void SaveAs(string filePath) =>
        session.SaveAs(filePath);

    /// <summary>
    /// 保存元を変更せず、編集した文書をDOCXとしてStreamへ出力します。
    /// 現在位置にかかわらず先頭から全体を置き換え、出力先は閉じません。
    /// </summary>
    /// <param name="destination">入力とは別の、同期書き込み・シーク・長さ変更が可能な出力先。</param>
    /// <exception cref="ObjectDisposedException">文書が既に閉じられている場合。</exception>
    /// <exception cref="NotSupportedException">出力先が書き込み、シーク、長さ変更のいずれかをサポートしない場合、または固定容量の <see cref="MemoryStream"/> に文書が収まらない場合。</exception>
    /// <remarks>
    /// 保存後の位置は末尾です。読み直す場合は呼び出し側で先頭へ戻してください。
    /// 出力先への書き込みに失敗すると、出力先は途中まで変更される場合があります。
    /// </remarks>
    public void SaveAs(Stream destination) =>
        session.SaveAs(destination);

    /// <summary>
    /// 未保存の変更を保存せずに文書を閉じます。呼び出し側のStreamは閉じません。
    /// </summary>
    public void Close() =>
        Dispose();

    /// <summary>
    /// 未保存の変更を保存せずに文書を閉じて所有リソースを解放します。
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 文書が所有するリソースを解放します。派生型は独自のリソースを解放した後、基底の実装を呼び出します。
    /// </summary>
    /// <param name="disposing">明示的な破棄の場合はtrue、ファイナライザーから呼び出す場合はfalse。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            session.Dispose();
        }
    }
}
