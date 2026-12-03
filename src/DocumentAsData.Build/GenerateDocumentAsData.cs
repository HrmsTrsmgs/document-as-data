using System.Text.Json;
using Marimo.DocumentAsData.CodeGeneration;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace Marimo.DocumentAsData.Build;

/// <summary>
/// MSBuildのDocumentAsData項目から、型付きDocument用C#ソースを生成します。
/// </summary>
public sealed partial class GenerateDocumentAsData : Microsoft.Build.Utilities.Task
{
    /// <summary>
    /// コード生成対象のWord文書を取得または設定します。
    /// </summary>
    [Required]
    public ITaskItem[] DocumentFiles { get; set; } = [];

    /// <summary>
    /// 文書と同じディレクトリに名前変換辞書がない場合に、同名の辞書を探すプロジェクトディレクトリです。
    /// </summary>
    [Required]
    public string ProjectDirectory { get; set; } = "";

    /// <summary>
    /// 生成コードの名前空間を取得または設定します。既定値はGeneratedです。
    /// </summary>
    public string RootNamespace { get; set; } = CodeGenerationOptions.DefaultNamespace;

    /// <summary>
    /// 生成したC#ソースファイルをMSBuild項目として返します。各項目は元文書を <c>DependentUpon</c> に持ちます。
    /// </summary>
    [Output]
    public ITaskItem[] GeneratedFiles { get; set; } = [];

    /// <summary>
    /// コード生成を実行し、診断エラー、ファイルの不在、報告済みの辞書JSONエラーはタスクの失敗として返します。
    /// </summary>
    /// <returns>コード生成に成功した場合は <see langword="true"/>。</returns>
    public override bool Execute()
    {
        try
        {
            var generatedFiles = new List<ITaskItem>();
            foreach (var documentFile in DocumentFiles)
            {
                if (GenerateIfValid(documentFile) is { } generatedFile)
                {
                    generatedFiles.Add(generatedFile);
                }
            }

            GeneratedFiles = [.. generatedFiles];

            return !Log.HasLoggedErrors;
        }
        catch (JsonException) when (Log.HasLoggedErrors)
        {
            return false;
        }
        catch (FileNotFoundException exception)
        {
            LogFileError(exception.FileName, exception.Message);
            return false;
        }
    }

    /// <summary>
    /// 一つのWord文書を診断し、エラーがなければC#ソースを生成します。
    /// </summary>
    /// <param name="documentFile">コード生成対象のWord文書。</param>
    /// <returns>生成したC#ソースファイルを表すMSBuild項目。診断エラーがある場合は<c>null</c>です。</returns>
    TaskItem? GenerateIfValid(ITaskItem documentFile)
    {
        var documentFilePath = Path.GetFullPath(documentFile.ItemSpec);
        var generatedFilePath = Path.ChangeExtension(documentFilePath, GeneratedFileSuffix);
        var options =
            new CodeGenerationOptions
            {
                NameMappings = LoadNameMappings(documentFilePath),
                Namespace = RootNamespace
            };

        string source;
        using (var document = Document.Open(documentFilePath))
        {
            foreach (var diagnostic in
                from diagnostic in GeneratedNameDiagnostics.Diagnose(documentFilePath, document, options)
                where diagnostic.IsError
                select diagnostic)
            {
                LogFileError(
                    documentFilePath,
                    $"DocumentAsData のコード生成診断: 生成名 '{diagnostic.GeneratedName}'、元名 '{string.Join(", ", diagnostic.SourceNames)}'");
            }

            if (Log.HasLoggedErrors)
            {
                return null;
            }

            source = DocumentWrapperComponents.SourceFile(documentFilePath, options, document);
        }

        WriteIfChanged(generatedFilePath, source);

        var generatedFile = new TaskItem(generatedFilePath);
        generatedFile.SetMetadata(
            "DependentUpon",
            Path.GetFileName(documentFilePath));
        generatedFile.SetMetadata("DesignTimeSharedInput", "true");
        return generatedFile;
    }

    /// <summary>
    /// 内容が変わった場合だけ書き込み、同じ内容での更新日時の変更を防ぎます。
    /// </summary>
    /// <param name="path">生成ファイルのパス。</param>
    /// <param name="content">生成したソースコード。</param>
    static void WriteIfChanged(string path, string content)
    {
        if (File.Exists(path) && File.ReadAllText(path) == content)
        {
            return;
        }

        File.WriteAllText(path, content);
    }

    /// <summary>
    /// 文書隣またはプロジェクト直下の識別子名変換辞書を読み込みます。
    /// 不正なJSONは辞書のパス付きで報告し、再スローして生成を中断します。
    /// </summary>
    /// <param name="documentFilePath">コード生成対象のWord文書。</param>
    /// <returns>文書内の名前から生成後のC#名への対応表。</returns>
    Dictionary<string, string> LoadNameMappings(string documentFilePath)
    {
        var dictionaryFilePath = DictionaryFilePath(documentFilePath);

        if (dictionaryFilePath is null)
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(dictionaryFilePath))
                ?? [];
        }
        catch (JsonException exception)
        {
            LogFileError(dictionaryFilePath, exception.Message);
            throw;
        }
    }

    /// <summary>
    /// 行・列を特定しないファイル単位のエラーを、MSBuildのエラー一覧へ報告します。
    /// 失敗の返却や例外の再スローは呼び出し元で判断します。
    /// </summary>
    /// <param name="filePath">問題のあるファイルのパス。例外にパスがない場合はnull。</param>
    /// <param name="message">報告するエラーの内容。</param>
    void LogFileError(string? filePath, string message) =>
        Log.LogError(
            subcategory: null,
            errorCode: null,
            helpKeyword: null,
            file: filePath,
            lineNumber: 0,
            columnNumber: 0,
            endLineNumber: 0,
            endColumnNumber: 0,
            message: message);

    /// <summary>
    /// 文書隣を優先して、指定したWord文書用の識別子名変換辞書を探します。
    /// </summary>
    /// <param name="documentFilePath">コード生成対象のWord文書。</param>
    /// <returns>見つかった辞書ファイルのパス。存在しない場合は <see langword="null"/>。</returns>
    string? DictionaryFilePath(string documentFilePath)
    {
        var sameDirectoryDictionaryPath = Path.ChangeExtension(documentFilePath, "documentasdata.json");

        if (File.Exists(sameDirectoryDictionaryPath))
        {
            return sameDirectoryDictionaryPath;
        }

        var projectDirectoryDictionaryPath =
            Path.Combine(
                ProjectDirectory,
                Path.GetFileName(sameDirectoryDictionaryPath));

        return File.Exists(projectDirectoryDictionaryPath)
            ? projectDirectoryDictionaryPath
            : null;
    }
}
