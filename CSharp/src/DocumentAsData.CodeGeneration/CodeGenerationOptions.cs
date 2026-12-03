namespace Marimo.DocumentAsData.CodeGeneration;

/// <summary>
/// Word文書からC#ラッパーコードを生成するときの設定を表します。
/// </summary>
public sealed class CodeGenerationOptions
{
    /// <summary>設定を省略した場合に生成型を配置する名前空間です。</summary>
    internal const string DefaultNamespace = "Generated";

    /// <summary>
    /// 生成する文書型とデータ型の名前空間を取得または設定します。既定値は <c>Generated</c> です。
    /// </summary>
    public string Namespace { get; set; } = DefaultNamespace;

    /// <summary>
    /// 文書名、項目名、タグに対応するC#名を指定します。辞書にない名前には通常の識別子変換を適用します。
    /// </summary>
    public Dictionary<string, string> NameMappings { get; set; } = [];
}
