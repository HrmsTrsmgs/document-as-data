namespace Marimo.DocumentAsData.CodeGeneration;

/// <summary>
/// Word文書からC#コードを生成する前に検出された問題を表します。
/// </summary>
/// <param name="IsError">コード生成を継続できないエラーである場合は <see langword="true"/>。</param>
/// <param name="GeneratedName">診断対象になった生成後のC#名。</param>
/// <param name="SourceNames">問題の生成名に対応する文書上の元名。予約名との衝突では元名が1件でも診断されます。</param>
/// <param name="InvalidSourceName">生成する型名の元になる文書名が空文字列へ変換された場合の元名。それ以外は <see langword="null"/>。</param>
public sealed record CodeGenerationDiagnostic(
    bool IsError,
    string GeneratedName,
    string[] SourceNames,
    string? InvalidSourceName = null);
