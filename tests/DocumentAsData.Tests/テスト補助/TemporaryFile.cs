namespace Marimo.DocumentAsData.Test.テスト補助;

/// <summary>
/// テストで作成した一時ファイルを使用後に削除します。
/// </summary>
/// <param name="filePath">テスト終了時に削除するファイルのパスです。</param>
sealed class TemporaryFile(string filePath) : IDisposable
{
    /// <summary>このインスタンスに渡されたパスの一時ファイルを削除します。</summary>
    public void Dispose() => File.Delete(filePath);
}
