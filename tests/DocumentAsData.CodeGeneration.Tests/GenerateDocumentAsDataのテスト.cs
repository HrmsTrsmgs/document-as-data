using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// MSBuild タスクを直接実行し、コード生成と診断を検証します。
/// </summary>
public sealed class GenerateDocumentAsDataのテスト : IDisposable
{
    /// <summary>各テストを独立したディレクトリで、共通の SDK 設定で実行します。</summary>
    readonly MSBuild連携テストプロジェクト project = MSBuild連携テストプロジェクト.Create();

    /// <summary>
    /// タスクに渡した文書と同じディレクトリに C# ソースが出力され、結果からそのファイルを取得できることを確認します。
    /// </summary>
    [Fact]
    public void DocumentAsData項目からWord文書の隣へ生成コードを出力します()
    {
        var documentFilePath = ArrangeBasicStructureDocument();

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.Warnings.Should().BeEmpty();
        tested.GeneratedFilePaths.Should().ContainSingle();
        tested.SingleGeneratedFilePath
            .Should().Be(
                project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
        tested.SingleGeneratedSource
            .Should().Contain(
                "public partial class BasicStructureDocument : Document");
    }

    /// <summary>
    /// 内容に差がない再生成では出力ファイルの最終更新日時が保たれることを確認します。
    /// </summary>
    [Fact]
    public void 生成内容が同じ場合は生成ファイルの更新日時を変更しません()
    {
        var lastWriteTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var (documentFilePath, generatedFilePath) = ArrangeFor生成内容が同じ場合は生成ファイルの更新日時を変更しません(lastWriteTime);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        File.GetLastWriteTimeUtc(generatedFilePath).Should().Be(lastWriteTime);
    }

    /// <summary>正常な文書から生成済みソースを用意し、変更前の日時を設定します。</summary>
    /// <param name="lastWriteTime">保存した生成ソースに設定する比較用の日時。</param>
    /// <returns>再生成の入力文書と、更新日時を比較する出力ソースのパス。</returns>
    (string DocumentPath, string GeneratedPath) ArrangeFor生成内容が同じ場合は生成ファイルの更新日時を変更しません(DateTime lastWriteTime)
    {
        var documentPath = ArrangeBasicStructureDocument();
        project.Generate(documentPath).Succeeded.Should().BeTrue();
        var generatedPath = project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx");
        File.SetLastWriteTimeUtc(generatedPath, lastWriteTime);
        return (documentPath, generatedPath);
    }

    /// <summary>
    /// 生成ファイルの MSBuild 項目から、生成元文書への対応と自動生成フラグを取得できることを確認します。
    /// </summary>
    [Fact]
    public void 生成コードは元Word文書へ紐づくメタデータを返します()
    {
        var documentFilePath = ArrangeBasicStructureDocument();

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedFile.GetMetadata("DependentUpon")
            .Should().Be("BasicStructure.docx");
        tested.SingleGeneratedFile.GetMetadata("DesignTimeSharedInput")
            .Should().Be("true");
    }

    /// <summary>
    /// プロジェクト直下の変換辞書で指定したプロパティ名が生成されることを確認します。
    /// </summary>
    [Fact]
    public void プロジェクト直下の辞書を使用します()
    {
        var documentFilePath = ArrangeForプロジェクト直下の辞書を使用します("ClientName");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource
            .Should().Contain("public string ClientName");
    }

    /// <summary>顧客名を生成する文書と、プロジェクト直下の辞書を配置します。</summary>
    /// <param name="generatedName">直下の辞書で顧客名に割り当てる生成名。</param>
    /// <returns>辞書の適用対象となる文書のパス。</returns>
    string ArrangeForプロジェクト直下の辞書を使用します(string generatedName)
    {
        var documentPath = ArrangeCustomerDocument();
        project.WriteProjectNameMapping("customerData.docx", "customerName", generatedName);
        return documentPath;
    }

    /// <summary>
    /// 元文書の隣とプロジェクト直下の辞書に異なる名前がある場合、文書の隣の指定が採用されることを確認します。
    /// </summary>
    [Fact]
    public void Word文書と同じディレクトリの辞書をプロジェクト直下の辞書より優先します()
    {
        var documentFilePath = ArrangeForWord文書と同じディレクトリの辞書をプロジェクト直下の辞書より優先します(
            projectRootName: "ProjectRootClientName", documentDirectoryName: "SameDirectoryClientName");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource
            .Should().Contain("public string SameDirectoryClientName");
    }

    /// <summary>一つの文書に、置き場所が異なる二つの辞書を用意します。</summary>
    /// <param name="projectRootName">プロジェクト直下の辞書が指定する名前。</param>
    /// <param name="documentDirectoryName">文書の隣の辞書が指定する名前。</param>
    /// <returns>二つの辞書が対応する顧客文書のパス。</returns>
    string ArrangeForWord文書と同じディレクトリの辞書をプロジェクト直下の辞書より優先します(string projectRootName, string documentDirectoryName)
    {
        var documentPath = ArrangeCustomerDocument();
        project.WriteProjectNameMapping("customerData.docx", "customerName", projectRootName);
        project.WriteDocumentNameMapping(@"Schemas\customerData.docx", "customerName", documentDirectoryName);
        return documentPath;
    }

    /// <summary>
    /// 辞書だけを書き換えて再生成した場合に、新しいプロパティ名がソースへ反映されることを確認します。
    /// </summary>
    [Fact]
    public void 辞書を変更して再生成すると生成プロパティ名を更新します()
    {
        var documentFilePath = ArrangeFor辞書を変更して再生成すると生成プロパティ名を更新します();

        project.WriteProjectNameMapping("customerData.docx", "customerName", "RecipientName");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource.Should().Contain("public string RecipientName")
            .And.NotContain("public string ClientName");
    }

    /// <summary>既存の辞書と、その辞書を適用済みの生成ソースを用意します。</summary>
    /// <returns>後から辞書の内容を変えて再生成する文書のパス。</returns>
    string ArrangeFor辞書を変更して再生成すると生成プロパティ名を更新します()
    {
        var documentPath = ArrangeCustomerDocument();
        project.WriteProjectNameMapping("customerData.docx", "customerName", "ClientName");
        ArrangeGeneratedClientName(documentPath);
        return documentPath;
    }

    /// <summary>
    /// 辞書を削除した後に再生成すると、元名の規定の変換結果に戻ることを確認します。
    /// </summary>
    [Fact]
    public void 辞書を削除して再生成すると辞書なしのプロパティ名へ戻ります()
    {
        var (documentFilePath, dictionaryFilePath, sourceWithoutDictionary) =
            ArrangeFor辞書を削除して再生成すると辞書なしのプロパティ名へ戻ります();

        File.Delete(dictionaryFilePath);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource.Should().Be(sourceWithoutDictionary);
    }

    /// <summary>辞書なしのソースを取得し、辞書を追加して再生成します。</summary>
    /// <returns>再生成する文書、削除する辞書、辞書追加前のソース。</returns>
    (string DocumentPath, string DictionaryPath, string SourceWithoutDictionary) ArrangeFor辞書を削除して再生成すると辞書なしのプロパティ名へ戻ります()
    {
        var documentPath = ArrangeCustomerDocument();
        project.Generate(documentPath).Succeeded.Should().BeTrue();
        var sourceWithoutDictionary = File.ReadAllText(project.GeneratedFilePathFor(@"Schemas\customerData.docx"));
        var dictionaryPath = project.WriteProjectNameMapping("customerData.docx", "customerName", "ClientName");
        ArrangeGeneratedClientName(documentPath);
        return (documentPath, dictionaryPath, sourceWithoutDictionary);
    }

    /// <summary>
    /// 生成名が衝突するとタスクが失敗し、診断に元文書のパスと衝突情報が含まれることを確認します。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が衝突した場合は対象文書を示して失敗します()
    {
        var documentFilePath = project.ArrangeMergeFieldNameCollisionDocument(@"Schemas\NameCollision.docx");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeFalse();
        tested.Errors.Should().ContainSingle();
        tested.Errors.Single().File.Should().Be(documentFilePath);
        tested.Errors.Single().Message.Should().Contain("CustomerId")
            .And.Contain("customer_id").And.Contain("customer-id");
        File.Exists(project.GeneratedFilePathFor(@"Schemas\NameCollision.docx"))
            .Should().BeFalse();
    }

    /// <summary>
    /// 衝突する元名の片方を辞書で変更すると、エラーなしで別のプロパティを生成できることを確認します。
    /// </summary>
    [Fact]
    public void 辞書で生成プロパティ名の衝突を解消するとコード生成できます()
    {
        var documentFilePath = ArrangeFor辞書で生成プロパティ名の衝突を解消するとコード生成できます("customer-id", "CustomerIdDash");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.Errors.Should().BeEmpty();
        tested.SingleGeneratedSource.Should().Contain("public string CustomerIdDash");
    }

    /// <summary>名前が衝突する文書と、その片方を改名する辞書を用意します。</summary>
    /// <param name="originalName">割り当てを変更する項目の名前。</param>
    /// <param name="generatedName">変更先の生成名。</param>
    /// <returns>名前変換を適用する文書のパス。</returns>
    string ArrangeFor辞書で生成プロパティ名の衝突を解消するとコード生成できます(string originalName, string generatedName)
    {
        var documentPath = project.ArrangeMergeFieldNameCollisionDocument(@"Schemas\NameCollision.docx");
        project.WriteDocumentNameMapping(@"Schemas\NameCollision.docx", originalName, generatedName);
        return documentPath;
    }

    /// <summary>
    /// 指定した文書が存在しない場合、タスクが失敗して対象パスをエラーとして報告することを確認します。
    /// </summary>
    [Fact]
    public void 存在しないWord文書を指定すると対象文書を示して失敗します()
    {
        var documentFilePath = Path.Combine(project.DirectoryPath, "Missing.docx");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeFalse();
        tested.Errors.Should().ContainSingle();
        tested.Errors.Single().File.Should().Be(documentFilePath);
        tested.Errors.Single().Message.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// 名前変換辞書を JSON として読み取れない場合、その辞書のパスがエラーに記録されることを確認します。
    /// </summary>
    [Fact]
    public void 不正な辞書JSONでは辞書ファイルを示して失敗します()
    {
        var (documentFilePath, dictionaryFilePath) = ArrangeFor不正な辞書JSONでは辞書ファイルを示して失敗します("{");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeFalse();
        tested.Errors.Should().ContainSingle();
        tested.Errors.Single().File.Should().Be(dictionaryFilePath);
    }

    /// <summary>生成元文書の隣に指定された辞書ファイルの内容を置きます。</summary>
    /// <param name="json">エラーになる辞書ファイルの内容。</param>
    /// <returns>生成元文書と辞書のパス。</returns>
    (string DocumentPath, string DictionaryPath) ArrangeFor不正な辞書JSONでは辞書ファイルを示して失敗します(string json)
    {
        var documentPath = ArrangeBasicStructureDocument();
        var dictionaryPath = project.AddDocumentDictionaryFor(@"Schemas\BasicStructure.docx", json);
        return (documentPath, dictionaryPath);
    }

    /// <summary>
    /// 異なるフォルダーに同名の文書があっても、それぞれの文書の隣に独立した生成ソースが得られることを確認します。
    /// </summary>
    [Fact]
    public void 異なるディレクトリにある同名Word文書の生成ファイルは衝突しません()
    {
        var orderFilePath =
            project.ArrangeBasicStructureDocument(@"Orders\Master.docx");
        var archiveFilePath =
            project.ArrangeBasicStructureDocument(@"Archive\Master.docx");

        var tested = project.Generate(orderFilePath, archiveFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.GeneratedFilePaths
            .Should().Equal(
                [
                    project.GeneratedFilePathFor(@"Orders\Master.docx"),
                    project.GeneratedFilePathFor(@"Archive\Master.docx")
                ]);
    }

    /// <summary>診断より前に処理した正常な文書だけを生成結果に残します。</summary>
    /// <param name="diagnosticFirst">診断対象の文書を先に処理するかどうか。</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 生成の途中で衝突を診断した後は後続の正常な文書を出力しません(bool diagnosticFirst)
    {
        var valid = project.ArrangeBasicStructureDocument("Valid.docx");
        var conflicting = project.ArrangeMergeFieldNameCollisionDocument("Conflicting.docx");
        string[] inputs = diagnosticFirst ? [conflicting, valid] : [valid, conflicting];

        var tested = project.Generate(inputs);

        tested.Succeeded.Should().BeFalse();
        tested.Errors.Should().ContainSingle().Which.File.Should().Be(conflicting);
        var validOutput = project.GeneratedFilePathFor("Valid.docx");
        string[] expectedPaths = diagnosticFirst ? [] : [validOutput];
        tested.GeneratedFilePaths.Should().Equal(expectedPaths);
        File.Exists(validOutput).Should().Be(!diagnosticFirst);
        File.Exists(project.GeneratedFilePathFor("Conflicting.docx")).Should().BeFalse();
    }

    /// <summary>ケースに割り当てた一時プロジェクトを削除します。</summary>
    public void Dispose()
    {
        project.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>タスクの正常な入力となる基本構造の文書を既定の位置に配置します。</summary>
    /// <returns>入力文書のパス。</returns>
    string ArrangeBasicStructureDocument() => project.ArrangeBasicStructureDocument(@"Schemas\BasicStructure.docx");

    /// <summary>辞書の適用対象になる顧客文書を既定の場所に用意します。</summary>
    /// <returns>入力文書のパス。</returns>
    string ArrangeCustomerDocument() => project.ArrangeCustomerDataDocument(@"Schemas\customerData.docx");

    /// <summary>既定の辞書を適用した生成ソースが存在することを確かめます。</summary>
    /// <param name="documentPath">既定の辞書を適用する顧客文書。</param>
    void ArrangeGeneratedClientName(string documentPath)
    {
        project.Generate(documentPath).Succeeded.Should().BeTrue();
        File.ReadAllText(project.GeneratedFilePathFor(@"Schemas\customerData.docx"))
            .Should().Contain("public string ClientName");
    }
}
