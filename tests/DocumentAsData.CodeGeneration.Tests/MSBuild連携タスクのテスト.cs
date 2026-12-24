using System.IO.Compression;
using System.Security.Cryptography;
using System.Xml.Linq;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 文書を含む一時プロジェクトで、MSBuild の項目評価、生成ソースのコンパイル、NuGet 配布時の依存関係を検証します。
/// </summary>
public sealed class MSBuild連携タスクのテスト : IDisposable
{
    /// <summary>各テストを独立したディレクトリで、共通の SDK 設定で実行します。</summary>
    readonly MSBuild連携テストプロジェクト project = MSBuild連携テストプロジェクト.Create();

    /// <summary>
    /// 共用ライブラリでビルド用の参照を非公開にした構成でも、利用アプリが生成型を使って文書を更新できることを確認します。
    /// </summary>
    [Fact]
    public void 共用ライブラリのBuild参照を非公開にしてもCoreは利用アプリへ渡ります()
    {
        var script = ArrangeFor共用ライブラリのBuild参照を非公開にしてもCoreは利用アプリへ渡ります(
            buildPrivateAssets: "all", runtimePackageId: "Marimo.DocumentAsData.Core");

        var tested = PowerShell実行結果.Run(script, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        tested.Output.Should().Contain("after:更新後/大阪府");
        File.ReadAllText(Path.Combine(project.DirectoryPath, "App", "obj", "App.csproj.nuget.g.targets"))
            .Should().NotContain("Marimo.DocumentAsData.Build");
        Directory.GetFiles(Path.Combine(project.DirectoryPath, "App", "bin", "Debug", "net11.0"))
            .Select(Path.GetFileName).Should().Contain("DocumentAsData.dll")
            .And.NotContain(["DocumentAsData.CodeGeneration.dll", "DocumentAsData.Build.dll"]);
    }

    /// <summary>利用ライブラリの Build 参照を制限し、別途実行時のパッケージを参照させます。</summary>
    /// <param name="buildPrivateAssets">Build 参照の PrivateAssets 設定。</param>
    /// <param name="runtimePackageId">利用アプリへ伝わる実行時パッケージの ID。</param>
    /// <returns>ライブラリを利用するアプリのビルドと実行を行うスクリプト。</returns>
    string ArrangeFor共用ライブラリのBuild参照を非公開にしてもCoreは利用アプリへ渡ります(string buildPrivateAssets, string runtimePackageId)
    {
        var script = ArrangePackageReferenceWithDocument(run: true, sharedLibrary: true);
        var projectPath = Path.Combine(project.DirectoryPath, "PackageReference.csproj");
        var projectXml = XDocument.Load(projectPath);
        var buildReference = projectXml.Descendants("PackageReference").Single();
        buildReference.SetAttributeValue("PrivateAssets", buildPrivateAssets);
        var corePackage = project.FindPackedPackage(runtimePackageId);
        buildReference.AddAfterSelf(new XElement("PackageReference",
            new XAttribute("Include", corePackage.Id),
            new XAttribute("Version", corePackage.Version)));
        projectXml.Save(projectPath);
        return script;
    }

    /// <summary>
    /// 共用ライブラリ経由で生成型を使う場合、実行に必要な Core は届き、生成用アセンブリは配布先に含まれないことを確認します。
    /// </summary>
    [Fact]
    public void 共用ライブラリの利用アプリにはCoreだけが渡り生成用DLLは配布されません()
    {
        var script = ArrangePackageReferenceWithDocument(run: true, sharedLibrary: true, useCombinedPackage: true);

        var tested = PowerShell実行結果.Run(script, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        tested.Output.Should().Contain("after:更新後/大阪府");
        Directory.GetFiles(Path.Combine(project.DirectoryPath, "App", "bin", "Debug", "net11.0"))
            .Select(Path.GetFileName).Should().Contain("DocumentAsData.dll")
            .And.NotContain(["DocumentAsData.CodeGeneration.dll", "DocumentAsData.Build.dll"]);
    }

    /// <summary>
    /// 統合パッケージだけを参照したプロジェクトで、生成型を使って文書を読み書きできることを確認します。
    /// </summary>
    [Fact]
    public void 統合パッケージだけの参照でコード生成と文書の読み書きができます()
    {
        var scriptFilePath = ArrangePackageReferenceWithDocument(run: true, useCombinedPackage: true, warningsAsErrors: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        tested.Output.Should().Contain("before:株式会社○○/東京都")
            .And.Contain("after:更新後/大阪府");
    }

    /// <summary>
    /// 配布する四つのパッケージを開き、識別情報、ライセンス、同梱の説明書を確認します。
    /// </summary>
    [Fact]
    public void 配布する四パッケージに識別情報とMITライセンスと説明書を含めます()
    {
        var scriptFilePath = project.ArrangePowerShellPackSample(includeProjectReferences: true, includeCombinedPackage: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        var packageIds = new List<string>();
        foreach (var packagePath in project.PackedFiles())
        {
            using var package = ZipFile.OpenRead(packagePath);
            var metadata = MSBuild連携テストプロジェクト.ReadPackageMetadata(package);
            var (id, version) = MSBuild連携テストプロジェクト.ReadPackageIdentity(metadata);
            packageIds.Add(id);
            Path.GetFileName(packagePath).Should().Be($"{id}.{version}.nupkg");
            metadata.Elements().Single(it => it.Name.LocalName == "license").Value.Should().Be("MIT");
            metadata.Elements().Single(it => it.Name.LocalName == "authors").Value.Should().Be("HrmsTrsmgs");
            metadata.Elements().Single(it => it.Name.LocalName == "description").Value.Should().NotBeNullOrWhiteSpace();
            (metadata.Elements().Single(it => it.Name.LocalName == "repository").Attribute("url")?.Value)
                .Should().Be("https://github.com/HrmsTrsmgs/document-as-data");
            metadata.Elements().Single(it => it.Name.LocalName == "readme").Value.Should().Be("README.md");
            package.GetEntry("README.md").Should().NotBeNull();
        }

        packageIds.Should().BeEquivalentTo([
            "Marimo.DocumentAsData.Core",
            "Marimo.DocumentAsData.CodeGeneration",
            "Marimo.DocumentAsData.Build",
            "Marimo.DocumentAsData"]);
    }

    /// <summary>統合パッケージに、配布元と同じ内容の利用者向けSkillが含まれることを確認します。</summary>
    [Fact]
    public void 統合NuGetパッケージに利用者向けSkillの原本を含めます()
    {
        const string skillPath = "skills/document-as-data/SKILL.md";
        ArrangePackedProjectReferences(useCombinedPackage: true);

        using var package = ZipFile.OpenRead(project.PackedFiles().Single(it =>
            MSBuild連携テストプロジェクト.ReadPackageIdentity(it).Id == "Marimo.DocumentAsData"));
        using var packedSkill = package.Entries.Should().ContainSingle(it => it.FullName == skillPath).Which.Open();
        using var sourceSkill = File.OpenRead(Path.Combine(MSBuild連携テストプロジェクト.RepositoryRoot, skillPath));

        SHA256.HashData(packedSkill).Should().Equal(SHA256.HashData(sourceSkill));
    }


    /// <summary>
    /// NuGet の警告をエラーにした状態で参照プロジェクトを含めた梱包が成功することを確認します。
    /// </summary>
    [Fact]
    public void NuGet警告をエラー扱いにしても三パッケージを作成できます()
    {
        var scriptFilePath = project.ArrangePowerShellPackSample(includeProjectReferences: true, warningsAsErrors: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        project.PackedFiles().Select(MSBuild連携テストプロジェクト.ReadPackageIdentity).Select(it => it.Id)
            .Should().BeEquivalentTo([
                "Marimo.DocumentAsData.Core",
                "Marimo.DocumentAsData.CodeGeneration",
                "Marimo.DocumentAsData.Build"]);
    }

    /// <summary>
    /// ビルド用パッケージに、利用者のビルドへ組み込む props と targets が同梱されることを確認します。
    /// </summary>
    [Fact]
    public void NuGetパッケージにMSBuild連携のpropsとtargetsを含めます()
    {
        var scriptFilePath = project.ArrangePowerShellPackSample();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        using var package =
            ZipFile.OpenRead(
                Directory.GetFiles(Path.Combine(project.DirectoryPath, "packages"), "*.nupkg").Single());
        package.Entries.Select(it => it.FullName).Should().Contain([
            "buildTransitive/Marimo.DocumentAsData.Build.props",
            "buildTransitive/Marimo.DocumentAsData.Build.targets"]);
    }

    /// <summary>
    /// パッケージの参照を追加すると、文書に選べるビルドアクションに DocumentAsData が現れることを確認します。
    /// </summary>
    [Fact]
    public void パッケージ参照でDocumentAsDataをビルドアクション候補に登録します()
    {
        var scriptFilePath = ArrangePackageReferenceWithoutDocument();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "AvailableItemNames.txt"))
            .Should().Contain("DocumentAsData");
    }

    /// <summary>
    /// パッケージ参照で通常ビルドすると、文書型が生成されて利用側のコードから参照できることを確認します。
    /// </summary>
    [Fact]
    public void パッケージ参照による通常ビルドでコードを自動生成してコンパイルできます()
    {
        var scriptFilePath = ArrangePackageReferenceWithDocument();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Contain("public partial class BasicStructureDocument : Document");
    }

    /// <summary>
    /// パッケージ利用時のデザイン時ビルドで、既存の生成物が書き換わらず、元文書との対応が評価されることを確認します。
    /// </summary>
    [Fact]
    public void パッケージ参照のデザイン時ビルドは再生成せず文書と生成コードを紐づけます()
    {
        var (documentFilePath, scriptFilePath) =
            ArrangeForパッケージ参照のデザイン時ビルドは再生成せず文書と生成コードを紐づけます("Not a Word document");

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        // props/targetsの直接Importではなく、NuGetの自動Importで親子の紐付けまで反映されることを確認します。
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().ContainSingle(it =>
                it == $"{project.GeneratedFilePathFor("BasicStructure.docx")}|BasicStructure.docx");
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "DocumentGeneratedOutput.txt"))
            .Should().Contain($"{documentFilePath}|BasicStructure.DocumentAsData.g.cs");
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "OtherItems.txt"))
            .Should().NotContain(it => it.EndsWith(".DocumentAsData.g.cs"));
    }

    /// <summary>正規ビルドの生成物を残したまま文書を置き換え、デザイン時コンパイルを準備します。</summary>
    /// <param name="replacementContents">通常の文書生成が起きると失敗する内容。</param>
    /// <returns>置き換えた文書のパスと、デザイン時コンパイルを行うスクリプト。</returns>
    (string DocumentPath, string Script) ArrangeForパッケージ参照のデザイン時ビルドは再生成せず文書と生成コードを紐づけます(string replacementContents)
    {
        var documentPath = ArrangeBuiltPackedConsumer();
        File.WriteAllText(documentPath, replacementContents);
        var script = project.ArrangePowerShellPackageReferenceSample(
            build: true, buildTarget: "Compile;WriteProjectItems", designTimeBuild: true);
        return (documentPath, script);
    }

    /// <summary>
    /// パッケージ利用時に文書を生成対象から外すと、生成済みファイルが残っていてもコンパイルされないことを確認します。
    /// </summary>
    [Fact]
    public void パッケージ参照で生成対象から外した文書の生成コードはCompileに含めません()
    {
        var (generatedFilePath, scriptFilePath) =
            ArrangeForパッケージ参照で生成対象から外した文書の生成コードはCompileに含めません(includeDocument: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.Exists(generatedFilePath).Should().BeTrue();
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().NotContain(it => it.StartsWith($"{generatedFilePath}|"));
    }

    /// <summary>生成ソースが残るプロジェクトで文書登録の変更を評価する準備をします。</summary>
    /// <param name="includeDocument">Word文書を生成対象に残すかどうか。</param>
    /// <returns>生成済みソースへのパスと、項目評価を行うスクリプト。</returns>
    (string GeneratedFilePath, string Script) ArrangeForパッケージ参照で生成対象から外した文書の生成コードはCompileに含めません(bool includeDocument)
    {
        ArrangeBuiltPackedConsumer();
        var generatedFilePath = project.GeneratedFilePathFor("BasicStructure.docx");
        File.Exists(generatedFilePath).Should().BeTrue();
        var script = project.ArrangePowerShellPackageReferenceSample(
            build: true, buildTarget: "WriteProjectItems", includeDocument: includeDocument);
        return (generatedFilePath, script);
    }

    /// <summary>
    /// 生成型で読み書きした値を保存後に開き直し、更新前後の値が期待どおりであることを確認します。
    /// </summary>
    [Fact]
    public void パッケージから生成した型で文書を読み書きして保存後に読み直せます()
    {
        var scriptFilePath = ArrangePackageReferenceWithDocument(run: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        tested.Output.Should().Contain("before:株式会社○○/東京都")
            .And.Contain("after:更新後/大阪府");
    }

    /// <summary>
    /// 利用側で Clean を実行すると生成ソースが削除され、元の文書は保存されることを確認します。
    /// </summary>
    [Fact]
    public void パッケージ利用プロジェクトのCleanは生成ソースだけを削除して元文書を残します()
    {
        var (documentPath, original) = ArrangeForパッケージ利用プロジェクトのCleanは生成ソースだけを削除して元文書を残します();
        var cleanScriptFilePath = project.ArrangePowerShellPackageReferenceSample(build: true, buildTarget: "Clean");

        var tested = PowerShell実行結果.Run(cleanScriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.Exists(project.GeneratedFilePathFor("BasicStructure.docx")).Should().BeFalse();
        File.ReadAllBytes(documentPath).Should().Equal(original);
        File.Exists(Path.Combine(project.DirectoryPath, "Consumer.cs")).Should().BeTrue();
    }

    /// <summary>ビルド前の元文書と、通常ビルド済みの生成物を用意します。</summary>
    /// <returns>文書パスと、通常ビルドを実行する前の文書内容。</returns>
    (string DocumentPath, byte[] Original) ArrangeForパッケージ利用プロジェクトのCleanは生成ソースだけを削除して元文書を残します()
    {
        var documentPath = project.ArrangeBasicStructureDocument("BasicStructure.docx");
        var original = File.ReadAllBytes(documentPath);
        BuildPackedConsumer();
        File.Exists(project.GeneratedFilePathFor("BasicStructure.docx")).Should().BeTrue();
        return (documentPath, original);
    }

    /// <summary>
    /// ビルド用タスク DLL が、利用アプリのアセンブリ参照や配布物に加わらないことを確認します。
    /// </summary>
    [Fact]
    public void パッケージのビルド用タスクDLLを利用アプリの参照に含めません()
    {
        var scriptFilePath = ArrangePackageReferenceWithDocument();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "References.txt"))
            .Should().NotContain("DocumentAsData.Build.dll")
            .And.Contain("DocumentAsData.dll");
    }

    /// <summary>
    /// SDK 形式プロジェクトのビルドアクションの候補に DocumentAsData が含まれることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのビルドアクション候補にDocumentAsDataを登録します()
    {
        var scriptFilePath = project.ArrangePowerShellSdkProjectSample();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "AvailableItemNames.txt"))
            .Should().Contain("DocumentAsData");
    }

    /// <summary>
    /// PowerShell 経由で dotnet msbuild を起動し、文書の隣に対応する型のソースが出力されることを確認します。
    /// </summary>
    [Fact]
    public void PowerShellからdotnet_msbuildでコード生成できます()
    {
        var scriptFilePath = ArrangeForPowerShellからdotnet_msbuildでコード生成できます();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Contain("public partial class BasicStructureDocument : Document");
    }

    /// <summary>生成元文書を置き、MSBuildで直接タスクを呼ぶプロジェクトを用意します。</summary>
    /// <returns>直接コード生成を行うスクリプト。</returns>
    string ArrangeForPowerShellからdotnet_msbuildでコード生成できます()
    {
        project.ArrangeBasicStructureDocument("BasicStructure.docx");
        return project.ArrangePowerShellGenerationSample();
    }

    /// <summary>
    /// SDK の通常ビルドだけで文書型を生成し、その型を参照するコードがコンパイルできることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトの通常ビルドでコードを自動生成してコンパイルできます()
    {
        var scriptFilePath = ArrangeSdkBuildWithDocument();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Contain("public partial class BasicStructureDocument : Document");
    }

    /// <summary>
    /// 継承元メンバーの不要な隠蔽に関する警告をエラーにしても、生成ソースをコンパイルできることを確認します。
    /// </summary>
    [Fact]
    public void 生成コードは不要なnewの警告をエラー扱いにしてもビルドできます()
    {
        var scriptFilePath = ArrangeSdkBuildWithDocument(warningsAsErrors: "CS0109");

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>
    /// RootNamespace を設定したプロジェクトで、指定した名前空間に生成型が含まれることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのRootNamespaceで生成型を利用できます()
    {
        var scriptFilePath = ArrangeSdkBuildWithDocument(rootNamespace: "Sample.Documents");

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Contain("namespace Sample.Documents;");
    }

    /// <summary>
    /// 生成対象を登録していない SDK プロジェクトの通常ビルドが成功することを確認します。
    /// </summary>
    [Fact]
    public void 対象Word文書がないSDK形式プロジェクトも通常ビルドできます()
    {
        var scriptFilePath = project.ArrangePowerShellSdkBuildSample(includeDocument: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>
    /// 生成対象が空ならタスク本体を読み込まなくてもビルドできることを確認します。
    /// </summary>
    [Fact]
    public void 対象Word文書がなければコード生成タスクを読み込みません()
    {
        var script = ArrangeFor対象Word文書がなければコード生成タスクを読み込みません("存在しないタスク.dll");

        var tested = PowerShell実行結果.Run(script, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>生成対象なしの SDK ビルドに、参照できないタスク DLL を設定します。</summary>
    /// <param name="taskAssemblyPath">タスクが読み込まれないことを検証するための DLL のパス。</param>
    /// <returns>SDK ビルドを実行するスクリプトのパス。</returns>
    string ArrangeFor対象Word文書がなければコード生成タスクを読み込みません(string taskAssemblyPath)
    {
        var script = project.ArrangePowerShellSdkBuildSample(includeDocument: false);
        var projectPath = Path.Combine(project.DirectoryPath, "DocumentAsData.BuildSample.csproj");
        var projectXml = XDocument.Load(projectPath);
        // タスクが起動されるとDLLの解決に失敗する設定で、生成対象なしの通常ビルドを確認します。
        projectXml.Descendants("DocumentAsDataTaskAssembly").Single().Value = taskAssemblyPath;
        projectXml.Save(projectPath);
        return script;
    }

    /// <summary>
    /// 通常生成後に辞書を変更してデザイン時コンパイルを実行しても、生成ソースが変わらないことを確認します。
    /// </summary>
    [Fact]
    public void デザイン時のコンパイルでは辞書が変更されてもコードを再生成しません()
    {
        var generatedSource = ArrangeForデザイン時のコンパイルでは辞書が変更されてもコードを再生成しません();
        project.WriteProjectNameMapping("BasicStructure.docx", "customerName", "ClientName");
        var scriptFilePath = project.ArrangePowerShellSdkBuildSample(designTimeBuild: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Be(generatedSource);
    }

    /// <summary>辞書がない状態で、比較対象となる生成ソースを用意します。</summary>
    /// <returns>辞書変更前の生成ソース。</returns>
    string ArrangeForデザイン時のコンパイルでは辞書が変更されてもコードを再生成しません()
    {
        var documentPath = project.ArrangeCustomerDataDocument("BasicStructure.docx");
        project.Generate(documentPath).Succeeded.Should().BeTrue();
        return File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"));
    }

    /// <summary>
    /// DesignTimeBuild で既存の生成ソースが Compile に登録されることを確認します。
    /// </summary>
    [Fact]
    public void PowerShellからdotnet_msbuildのDesignTimeBuildで生成コードを参照できます()
    {
        var scriptFilePath = ArrangeForPowerShellからdotnet_msbuildのDesignTimeBuildで生成コードを参照できます();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().Equal(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
    }

    /// <summary>SDK の既定項目に頼らず、生成済みソースを評価するプロジェクトを用意します。</summary>
    /// <returns>直接デザイン時ビルドを行うスクリプト。</returns>
    string ArrangeForPowerShellからdotnet_msbuildのDesignTimeBuildで生成コードを参照できます()
    {
        ArrangeSdkProjectWithGeneratedSource();
        return project.ArrangePowerShellDesignTimeBuildSample();
    }

    /// <summary>
    /// SDK の既定 Compile と生成ソースの登録が重なっても、評価結果には一件だけ現れることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは生成コードを既定Compileと重複させません()
    {
        var (_, scriptFilePath) = ArrangeGeneratedSdkProject();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().Equal(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
    }

    /// <summary>
    /// 文書の対象指定を取り消すと、ディスク上に残る生成ソースが Compile から外れることを確認します。
    /// </summary>
    [Fact]
    public void 生成対象から外した文書の生成コードはコンパイル対象に含めません()
    {
        var (_, scriptFilePath) = ArrangeGeneratedSdkProject(includeDocument: false);
        var generatedFilePath = project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx");

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().NotContain(generatedFilePath);
        File.Exists(generatedFilePath).Should().BeTrue();
    }

    /// <summary>
    /// デザイン時の生成ソースに、親となる文書を示すメタデータが設定されることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは生成コードを元Word文書へ紐づけます()
    {
        var (_, scriptFilePath) = ArrangeGeneratedSdkProject();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().Equal(
                $"{project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx")}|BasicStructure.docx");
    }

    /// <summary>
    /// デザイン時に元の文書から対応する生成ソースのファイル名を取得できることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは元Word文書に生成ファイル名を設定します()
    {
        var (documentFilePath, scriptFilePath) = ArrangeGeneratedSdkProject();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "DocumentGeneratedOutput.txt"))
            .Should().Equal($"{documentFilePath}|BasicStructure.DocumentAsData.g.cs");
    }

    /// <summary>
    /// 生成済みソースが None と Compile の両方に残らないことを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは生成コードをNone項目と重複させません()
    {
        var (documentFilePath, scriptFilePath) = ArrangeGeneratedSdkProject(includeGeneratedSourceAsNone: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().Equal(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "None.txt"))
            .Should().NotContain(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"))
            .And.Contain(documentFilePath);
    }

    /// <summary>
    /// デザイン時に生成ソースの Content 登録だけが外れ、元文書の登録は維持されることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは生成コードをContent項目と重複させません()
    {
        var (documentFilePath, scriptFilePath) = ArrangeGeneratedSdkProject(includeGeneratedSourceAsContent: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().Equal(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Content.txt"))
            .Should().Equal(documentFilePath);
    }

    /// <summary>
    /// 通常の項目評価でも生成ソースとその元文書の親子関係を確認できることを検証します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトの通常評価でも生成コードを元Word文書へ紐づけます()
    {
        var (_, scriptFilePath) = ArrangeGeneratedSdkProject(designTimeBuild: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().Equal(
                $"{project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx")}|BasicStructure.docx");
    }

    /// <summary>ケースに割り当てた一時プロジェクトを削除します。</summary>
    public void Dispose()
    {
        project.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 利用プロジェクトの復元に使う参照先も含めてパッケージを作り、梱包の成功を前提として確認します。
    /// </summary>
    /// <param name="useCombinedPackage">統合パッケージも準備するかどうか。</param>
    /// <param name="warningsAsErrors">梱包の警告をエラー扱いにするかどうか。</param>
    void ArrangePackedProjectReferences(bool useCombinedPackage = false, bool warningsAsErrors = false)
    {
        var script = project.ArrangePowerShellPackSample(
            includeProjectReferences: true,
            warningsAsErrors: warningsAsErrors,
            includeCombinedPackage: useCombinedPackage);
        var packed = PowerShell実行結果.Run(script, project.DirectoryPath);
        packed.ExitCode.Should().Be(0, packed.Output);
    }

    /// <summary>ローカルNuGetパッケージを準備し、文書を含む利用側プロジェクトの通常ビルドを済ませます。</summary>
    void BuildPackedConsumer()
    {
        ArrangePackedProjectReferences();
        var script = project.ArrangePowerShellPackageReferenceSample(build: true);
        var built = PowerShell実行結果.Run(script, project.DirectoryPath);
        built.ExitCode.Should().Be(0, built.Output);
    }

    /// <summary>SDK 形式のプロジェクトに、生成済みの文書とソースを用意します。</summary>
    /// <returns>一時プロジェクト内の生成元文書のパス。</returns>
    string ArrangeSdkProjectWithGeneratedSource()
    {
        var documentFilePath = project.ArrangeBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        return documentFilePath;
    }

    /// <summary>文書を登録したパッケージ利用側プロジェクトを作り、通常ビルドを済ませます。</summary>
    /// <returns>生成に使った文書のパス。</returns>
    string ArrangeBuiltPackedConsumer()
    {
        var documentPath = project.ArrangeBasicStructureDocument("BasicStructure.docx");
        BuildPackedConsumer();
        return documentPath;
    }

    /// <summary>梱包を済ませ、文書登録のない利用側プロジェクトの項目評価を用意します。</summary>
    /// <returns>パッケージ参照を評価するスクリプト。</returns>
    string ArrangePackageReferenceWithoutDocument()
    {
        ArrangePackedProjectReferences();
        return project.ArrangePowerShellPackageReferenceSample();
    }

    /// <summary>文書と必要なパッケージを配置し、利用側のビルドを用意します。</summary>
    /// <param name="run">ビルドしたアプリも実行するかどうか。</param>
    /// <param name="sharedLibrary">文書を共用ライブラリに登録するかどうか。</param>
    /// <param name="useCombinedPackage">統合パッケージを参照するかどうか。</param>
    /// <param name="warningsAsErrors">先に梱包するときの警告もエラー扱いにするかどうか。</param>
    /// <returns>パッケージを参照する利用側のビルドスクリプト。</returns>
    string ArrangePackageReferenceWithDocument(
        bool run = false, bool sharedLibrary = false, bool useCombinedPackage = false, bool warningsAsErrors = false)
    {
        if (run)
            project.ArrangeCustomerDataDocument("BasicStructure.docx");
        else
            project.ArrangeBasicStructureDocument("BasicStructure.docx");

        ArrangePackedProjectReferences(useCombinedPackage, warningsAsErrors);
        return project.ArrangePowerShellPackageReferenceSample(
            build: true,
            run: run,
            packageId: useCombinedPackage ? "Marimo.DocumentAsData" : "Marimo.DocumentAsData.Build",
            sharedLibrary: sharedLibrary);
    }

    /// <summary>基本文書を登録し、SDKの通常ビルドを用意します。</summary>
    /// <param name="rootNamespace">生成先の既定名前空間。</param>
    /// <param name="warningsAsErrors">エラー扱いするコンパイラ警告。</param>
    /// <returns>SDK形式プロジェクトのビルドスクリプト。</returns>
    string ArrangeSdkBuildWithDocument(string rootNamespace = "Generated", string warningsAsErrors = "")
    {
        project.ArrangeBasicStructureDocument("BasicStructure.docx");
        return project.ArrangePowerShellSdkBuildSample(rootNamespace: rootNamespace, warningsAsErrors: warningsAsErrors);
    }

    /// <summary>生成済みの文書を用意し、SDK形式プロジェクトの項目評価を準備します。</summary>
    /// <param name="includeGeneratedSourceAsNone">既存ソースをNoneにも登録するかどうか。</param>
    /// <param name="includeGeneratedSourceAsContent">既存ソースをContentにも登録するかどうか。</param>
    /// <param name="designTimeBuild">デザイン時と通常のどちらの評価を使うか。</param>
    /// <param name="includeDocument">生成対象の文書を登録するかどうか。</param>
    /// <returns>生成元文書のパスと、項目評価スクリプト。</returns>
    (string DocumentPath, string Script) ArrangeGeneratedSdkProject(
        bool includeGeneratedSourceAsNone = false,
        bool includeGeneratedSourceAsContent = false,
        bool designTimeBuild = true,
        bool includeDocument = true)
    {
        var documentPath = ArrangeSdkProjectWithGeneratedSource();
        var script = project.ArrangePowerShellSdkProjectSample(
            includeGeneratedSourceAsNone: includeGeneratedSourceAsNone,
            includeGeneratedSourceAsContent: includeGeneratedSourceAsContent,
            designTimeBuild: designTimeBuild,
            includeDocument: includeDocument);
        return (documentPath, script);
    }
}
