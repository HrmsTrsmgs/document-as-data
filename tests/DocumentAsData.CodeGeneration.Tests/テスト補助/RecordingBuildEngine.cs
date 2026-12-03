using System.Collections;
using Microsoft.Build.Framework;

namespace Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

/// <summary>
/// MSBuildタスクが出力した警告とエラーを記録します。
/// </summary>
sealed class RecordingBuildEngine : IBuildEngine
{
    /// <summary>
    /// タスクが記録した警告です。
    /// </summary>
    internal List<BuildWarningEventArgs> Warnings { get; } = [];

    /// <summary>
    /// タスクが記録したエラーです。
    /// </summary>
    internal List<BuildErrorEventArgs> Errors { get; } = [];

    /// <summary>
    /// タスクエラーでテストのビルドが失敗する設定を表します。
    /// </summary>
    public bool ContinueOnError => false;

    /// <summary>
    /// プロジェクトファイル上の行を割り当てていないため、0 を返します。
    /// </summary>
    public int LineNumberOfTaskNode => 0;

    /// <summary>
    /// プロジェクトファイル上の列を割り当てていないため、0 を返します。
    /// </summary>
    public int ColumnNumberOfTaskNode => 0;

    /// <summary>
    /// タスクを単独で実行するため、プロジェクトファイル名として空文字列を返します。
    /// </summary>
    public string ProjectFileOfTaskNode => "";

    /// <summary>
    /// このテスト補助では別のMSBuildプロジェクトをビルドしません。
    /// </summary>
    /// <param name="projectFileName">要求されたビルド対象のプロジェクト。</param>
    /// <param name="targetNames">要求されたターゲット名。</param>
    /// <param name="globalProperties">ビルドに渡されたグローバルプロパティ。</param>
    /// <param name="targetOutputs">ターゲットの出力を受け取る辞書。</param>
    /// <exception cref="NotImplementedException">単体テスト用のエンジンで別プロジェクトのビルドを要求した場合。</exception>
    public bool BuildProjectFile(
        string projectFileName,
        string[] targetNames,
        IDictionary globalProperties,
        IDictionary targetOutputs) =>
        throw new NotImplementedException();

    /// <summary>
    /// 診断の検証には使わないカスタムイベントを読み捨てます。
    /// </summary>
    /// <param name="e">タスクが通知したイベント。</param>
    public void LogCustomEvent(CustomBuildEventArgs e)
    {
    }

    /// <summary>
    /// タスクのエラーを、発生順にテストから参照できるよう記録します。
    /// </summary>
    /// <param name="e">タスクが通知したイベント。</param>
    public void LogErrorEvent(BuildErrorEventArgs e)
    {
        Errors.Add(e);
    }

    /// <summary>
    /// 警告・エラーに含まれない情報メッセージを読み捨てます。
    /// </summary>
    /// <param name="e">タスクが通知したイベント。</param>
    public void LogMessageEvent(BuildMessageEventArgs e)
    {
    }

    /// <summary>
    /// タスクの警告を、発生順にテストから参照できるよう記録します。
    /// </summary>
    /// <param name="e">タスクが通知したイベント。</param>
    public void LogWarningEvent(BuildWarningEventArgs e)
    {
        Warnings.Add(e);
    }
}
