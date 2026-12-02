using System.Diagnostics;
using System.Text;

namespace Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

/// <summary>
/// PowerShellの終了コードと診断出力を保持します。
/// </summary>
/// <param name="ExitCode">プロセスの終了コード。</param>
/// <param name="Output">標準出力と標準エラー。</param>
sealed record PowerShell実行結果(int ExitCode, string Output)
{
    /// <summary>
    /// スクリプトを別プロセスで実行し、両方の出力を同時に読み出してバッファ待ちを防ぎます。
    /// </summary>
    /// <param name="scriptFilePath">実行するスクリプト。</param>
    /// <param name="workingDirectory">MSBuildの作業ディレクトリ。</param>
    /// <param name="timeout">スクリプトの終了を待つ期限。</param>
    /// <returns>終了コードと出力。</returns>
    internal static PowerShell実行結果 Run(string scriptFilePath, string workingDirectory, TimeSpan? timeout = null)
    {
        using var process =
            new Process
            {
                StartInfo =
                    new ProcessStartInfo
                    {
                        FileName = "pwsh",
                        ArgumentList = { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", scriptFilePath },
                        WorkingDirectory = workingDirectory,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
            };
        process.Start();
        var output = new StringBuilder();
        var error = new StringBuilder();
        var outputLock = new object();
        using var deadline = new CancellationTokenSource(timeout ?? TimeSpan.FromMinutes(5));
        var cancellationToken = deadline.Token;
        var completed =
            Task.WhenAll(
                ReadOutput(process.StandardOutput, output),
                ReadOutput(process.StandardError, error),
                process.WaitForExitAsync(cancellationToken));
        int exitCode;
        try
        {
            completed.WaitAsync(cancellationToken).GetAwaiter().GetResult();
            exitCode = process.ExitCode;
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            exitCode = -1;
        }
        lock (outputLock)
        {
            return new(exitCode, output.ToString() + error);
        }

        async Task ReadOutput(StreamReader reader, StringBuilder destination)
        {
            var buffer = new char[4096];
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
            {
                lock (outputLock)
                {
                    destination.Append(buffer, 0, count);
                }
            }
        }
    }
}
