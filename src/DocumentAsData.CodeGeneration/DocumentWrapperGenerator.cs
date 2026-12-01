namespace Marimo.DocumentAsData.CodeGeneration;

/// <summary>
/// Word文書から、DocumentAsDataの型付きラッパーコードを生成します。
/// </summary>
public static class DocumentWrapperGenerator
{
    /// <summary>
    /// 指定したWord文書からC#ソースコードを生成します。
    /// </summary>
    /// <param name="filePath">生成元のWord文書のパス。</param>
    /// <param name="configure">名前空間や名前の対応表を設定する処理。省略すると既定の設定を使います。</param>
    /// <returns>生成したソースファイルごとのC#コード。文書型と対応するデータ型を含みます。</returns>
    /// <remarks>生成名を事前に診断するには、同じ文書と設定で <see cref="GenerateDiagnostics"/> を呼び出します。</remarks>
    /// <exception cref="FileNotFoundException">指定した文書ファイルが見つからない場合。</exception>
    /// <exception cref="InvalidDataException">指定した文書ファイルが空の場合。</exception>
    public static string[] GenerateSources(
        string filePath,
        Action<CodeGenerationOptions>? configure = null)
    {
        var options = new CodeGenerationOptions();
        configure?.Invoke(options);

        using var document = Document.Open(filePath);
        return
        [
            DocumentWrapperComponents.SourceFile(filePath, options, document)
        ];
    }

    /// <summary>
    /// 生成する型やプロパティの名前について、空の生成名やメンバー名の衝突を診断します。
    /// </summary>
    /// <param name="filePath">診断対象のWord文書のパス。</param>
    /// <param name="configure">名前空間や名前の対応表を設定する処理。省略すると既定の設定を使います。</param>
    /// <returns>検出した名前ごとの診断。問題が見つからなければ空の配列。</returns>
    /// <exception cref="FileNotFoundException">指定した文書ファイルが見つからない場合。</exception>
    /// <exception cref="InvalidDataException">指定した文書ファイルが空の場合。</exception>
    public static CodeGenerationDiagnostic[] GenerateDiagnostics(
        string filePath,
        Action<CodeGenerationOptions>? configure = null)
    {
        var options = new CodeGenerationOptions();
        configure?.Invoke(options);

        using var document = Document.Open(filePath);
        return GeneratedNameDiagnostics.Diagnose(filePath, document, options);
    }
}
