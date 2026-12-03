namespace Marimo.DocumentAsData;

/// <summary>
/// 文書項目の元の名前を指定し、プロパティ名からの自動照合より優先して読み書きします。
/// </summary>
/// <param name="name">Wordで指定したContent ControlのTagまたはMERGEFIELD名。</param>
[AttributeUsage(AttributeTargets.Property)]
public sealed class DocumentItemNameAttribute(string name) : Attribute
{
    /// <summary>
    /// 文書項目の名前を取得します。
    /// </summary>
    public string Name { get; } = name;
}
