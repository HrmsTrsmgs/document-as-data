using System.Text.Json.Nodes;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 一時プロジェクトの SDK 選択設定を検証します。
/// </summary>
public sealed class MSBuild連携テストプロジェクトのテスト : IDisposable
{
    /// <summary>各テストを独立したディレクトリで、共通の SDK 設定で実行します。</summary>
    readonly MSBuild連携テストプロジェクト project = MSBuild連携テストプロジェクト.Create();

    /// <summary>
    /// 一時プロジェクトの global.json にリポジトリと同じ SDK 選択設定が渡ることを確認します。
    /// </summary>
    [Fact]
    public void 一時プロジェクトはリポジトリのSDK選択設定を引き継ぎます()
    {
        var repositorySettings = Path.Combine(MSBuild連携テストプロジェクト.RepositoryRoot, "global.json");
        var projectSettings = Path.Combine(project.DirectoryPath, "global.json");

        File.Exists(projectSettings).Should().BeTrue();
        var expectedSdk = JsonNode.Parse(File.ReadAllText(repositorySettings))?["sdk"];
        var projectSdk = JsonNode.Parse(File.ReadAllText(projectSettings))?["sdk"];
        JsonNode.DeepEquals(projectSdk, expectedSdk).Should().BeTrue();
    }

    /// <summary>ケースに割り当てた一時プロジェクトを削除します。</summary>
    public void Dispose()
    {
        project.Dispose();
        GC.SuppressFinalize(this);
    }
}
