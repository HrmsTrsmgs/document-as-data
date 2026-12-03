using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// PowerShell の実行期限と診断出力の扱いを検証します。
/// </summary>
public sealed class PowerShell実行結果のテスト
{
    /// <summary>
    /// 応答しないスクリプトを期限内に打ち切り、終了前の標準出力と標準エラーの両方が診断に残ることを確認します。
    /// </summary>
    [Fact]
    public void PowerShellの実行期限を過ぎると待機を打ち切りそれまでの診断を返します()
    {
        var (directory, script) = ArrangeForPowerShellの実行期限を過ぎると待機を打ち切りそれまでの診断を返します();
        try
        {
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            var tested = PowerShell実行結果.Run(script, directory.FullName, timeout: TimeSpan.FromSeconds(4));
            elapsed.Stop();

            tested.ExitCode.Should().NotBe(0, tested.Output);
            tested.Output.Should().Contain("stdout-before-wait").And.Contain("stderr-before-wait");
            elapsed.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(12));
        }
        finally
        {
            File.Delete(script);
            directory.Delete();
        }
    }

    /// <summary>標準出力と標準エラーを書いた後に待機するスクリプトを用意します。</summary>
    /// <returns>スクリプトの作業ディレクトリとファイルパス。</returns>
    static (DirectoryInfo Directory, string Script) ArrangeForPowerShellの実行期限を過ぎると待機を打ち切りそれまでの診断を返します()
    {
        var directory = Directory.CreateTempSubdirectory("DocumentAsData-PowerShell-");
        var script = Path.Combine(directory.FullName, "wait.ps1");
        try
        {
            File.WriteAllText(script, """
                [Console]::Out.WriteLine('stdout-before-wait')
                [Console]::Error.WriteLine('stderr-before-wait')
                Start-Sleep -Seconds 15
                exit 0
                """);
        }
        catch
        {
            File.Delete(script);
            directory.Delete();
            throw;
        }
        return (directory, script);
    }
}
