using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using AwesomeAssertions;
using Marimo.DocumentAsData.CodeGeneration.Test.テスト補助;

namespace Marimo.DocumentAsData.CodeGeneration.Test;

/// <summary>
/// 文書を含む一時プロジェクトで、MSBuild の項目評価、生成ソースのコンパイル、NuGet 配布時の依存関係を検証します。
/// </summary>
public sealed class MSBuild連携タスクのテスト
{
    /// <summary>
    /// 利用プロジェクトの復元に使う参照先も含めてパッケージを作り、梱包の成功を前提として確認します。
    /// </summary>
    /// <param name="project">ローカルの配布元と梱包用スクリプトを準備する一時プロジェクト。</param>
    static void PackProjectReferences(MSBuild連携テストプロジェクト project)
    {
        var script = project.AddPowerShellPackSample(includeProjectReferences: true);
        var packed = PowerShell実行結果.Run(script, project.DirectoryPath);
        packed.ExitCode.Should().Be(0, packed.Output);
    }

    /// <summary>ローカルNuGetパッケージを準備し、文書を含む利用側プロジェクトの通常ビルドを済ませます。</summary>
    /// <param name="project">検証用の文書を登録した利用側プロジェクト。</param>
    static void BuildPackedConsumer(MSBuild連携テストプロジェクト project)
    {
        PackProjectReferences(project);
        var script = project.AddPowerShellPackageReferenceSample(build: true);
        var built = PowerShell実行結果.Run(script, project.DirectoryPath);
        built.ExitCode.Should().Be(0, built.Output);
    }

    /// <summary>
    /// 応答しないスクリプトを期限内に打ち切り、終了前の標準出力と標準エラーの両方が診断に残ることを確認します。
    /// </summary>
    [Fact]
    public void PowerShellの実行期限を過ぎると待機を打ち切りそれまでの診断を返します()
    {
        var directory = Directory.CreateTempSubdirectory("DocumentAsData-PowerShell-");
        var script = Path.Combine(directory.FullName, "wait.ps1");
        try
        {
            WriteWaitingScript(script);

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

    /// <summary>期限まで待機する前に、標準出力と標準エラーを1行ずつ書くスクリプトを作成します。</summary>
    /// <param name="script">スクリプトの出力先。</param>
    static void WriteWaitingScript(string script) =>
        File.WriteAllText(script, """
            [Console]::Out.WriteLine('stdout-before-wait')
            [Console]::Error.WriteLine('stderr-before-wait')
            Start-Sleep -Seconds 15
            exit 0
            """);

    /// <summary>
    /// 一時プロジェクトの global.json にリポジトリと同じ SDK 選択設定が渡ることを確認します。
    /// </summary>
    [Fact]
    public void 一時プロジェクトはリポジトリのSDK選択設定を引き継ぎます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var repositorySettings = Path.Combine(MSBuild連携テストプロジェクト.RepositoryRoot, "global.json");
        var projectSettings = Path.Combine(project.DirectoryPath, "global.json");

        File.Exists(projectSettings).Should().BeTrue();
        var expectedSdk = JsonNode.Parse(File.ReadAllText(repositorySettings))?["sdk"];
        var projectSdk = JsonNode.Parse(File.ReadAllText(projectSettings))?["sdk"];
        JsonNode.DeepEquals(projectSdk, expectedSdk).Should().BeTrue();
    }

    /// <summary>
    /// 共用ライブラリでビルド用の参照を非公開にした構成でも、利用アプリが生成型を使って文書を更新できることを確認します。
    /// </summary>
    [Fact]
    public void 共用ライブラリのBuild参照を非公開にしてもCoreは利用アプリへ渡ります()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddCustomerDataDocument("BasicStructure.docx");
        PackProjectReferences(project);
        var script = project.AddPowerShellPackageReferenceSample(build: true, run: true, sharedLibrary: true);
        var projectPath = Path.Combine(project.DirectoryPath, "PackageReference.csproj");
        var projectXml = XDocument.Load(projectPath);
        var buildReference = projectXml.Descendants("PackageReference").Single();
        buildReference.SetAttributeValue("PrivateAssets", "all");
        var corePackage = project.FindPackedPackage("Marimo.DocumentAsData.Core");
        buildReference.AddAfterSelf(new XElement("PackageReference",
            new XAttribute("Include", corePackage.Id),
            new XAttribute("Version", corePackage.Version)));
        projectXml.Save(projectPath);

        var tested = PowerShell実行結果.Run(script, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        tested.Output.Should().Contain("after:更新後/大阪府");
        File.ReadAllText(Path.Combine(project.DirectoryPath, "App", "obj", "App.csproj.nuget.g.targets"))
            .Should().NotContain("Marimo.DocumentAsData.Build");
        Directory.GetFiles(Path.Combine(project.DirectoryPath, "App", "bin", "Debug", "net11.0"))
            .Select(Path.GetFileName).Should().Contain("DocumentAsData.dll")
            .And.NotContain(["DocumentAsData.CodeGeneration.dll", "DocumentAsData.Build.dll"]);
    }

    /// <summary>
    /// 共用ライブラリ経由で生成型を使う場合、実行に必要な Core は届き、生成用アセンブリは配布先に含まれないことを確認します。
    /// </summary>
    [Fact]
    public void 共用ライブラリの利用アプリにはCoreだけが渡り生成用DLLは配布されません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddCustomerDataDocument("BasicStructure.docx");
        var packScript =
            project.AddPowerShellPackSample(
                includeProjectReferences: true, includeCombinedPackage: true);
        var packed = PowerShell実行結果.Run(packScript, project.DirectoryPath);
        packed.ExitCode.Should().Be(0, packed.Output);
        var script =
            project.AddPowerShellPackageReferenceSample(
                build: true,
                run: true,
                packageId: "Marimo.DocumentAsData",
                sharedLibrary: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddCustomerDataDocument("BasicStructure.docx");
        var packScriptFilePath =
            project.AddPowerShellPackSample(
                includeProjectReferences: true, warningsAsErrors: true, includeCombinedPackage: true);
        var packed = PowerShell実行結果.Run(packScriptFilePath, project.DirectoryPath);
        packed.ExitCode.Should().Be(0, packed.Output);
        var scriptFilePath =
            project.AddPowerShellPackageReferenceSample(
                build: true,
                run: true,
                packageId: "Marimo.DocumentAsData");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var scriptFilePath = project.AddPowerShellPackSample(includeProjectReferences: true, includeCombinedPackage: true);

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

    /// <summary>
    /// NuGet の警告をエラーにした状態で参照プロジェクトを含めた梱包が成功することを確認します。
    /// </summary>
    [Fact]
    public void NuGet警告をエラー扱いにしても三パッケージを作成できます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var scriptFilePath = project.AddPowerShellPackSample(includeProjectReferences: true, warningsAsErrors: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var scriptFilePath = project.AddPowerShellPackSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        PackProjectReferences(project);
        var scriptFilePath = project.AddPowerShellPackageReferenceSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        PackProjectReferences(project);
        var scriptFilePath = project.AddPowerShellPackageReferenceSample(build: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument("BasicStructure.docx");
        BuildPackedConsumer(project);

        // 通常ビルド後の一時コピーを非DOCXへ置き換えます。
        // デザイン時に文書を開き直すと失敗するため、既存生成物だけを参照する経路を区別できます。
        File.WriteAllText(documentFilePath, "Not a Word document");
        var scriptFilePath =
            project.AddPowerShellPackageReferenceSample(
                build: true,
                buildTarget: "Compile;WriteProjectItems",
                designTimeBuild: true);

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

    /// <summary>
    /// パッケージ利用時に文書を生成対象から外すと、生成済みファイルが残っていてもコンパイルされないことを確認します。
    /// </summary>
    [Fact]
    public void パッケージ参照で生成対象から外した文書の生成コードはCompileに含めません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        BuildPackedConsumer(project);
        var generatedFilePath = project.GeneratedFilePathFor("BasicStructure.docx");
        File.Exists(generatedFilePath).Should().BeTrue();

        // 生成ファイルは残したままDocumentAsData項目だけを外し、SDKの既定Compile収集へ戻らないことを確認します。
        // Consumer.csは生成型を参照したままなので、再コンパイルではなくプロジェクトの項目評価を観測します。
        var scriptFilePath =
            project.AddPowerShellPackageReferenceSample(
                build: true,
                buildTarget: "WriteProjectItems",
                includeDocument: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.Exists(generatedFilePath).Should().BeTrue();
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().NotContain(it => it.StartsWith($"{generatedFilePath}|"));
    }

    /// <summary>
    /// 生成型で読み書きした値を保存後に開き直し、更新前後の値が期待どおりであることを確認します。
    /// </summary>
    [Fact]
    public void パッケージから生成した型で文書を読み書きして保存後に読み直せます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddCustomerDataDocument("BasicStructure.docx");
        PackProjectReferences(project);
        var scriptFilePath = project.AddPowerShellPackageReferenceSample(build: true, run: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentPath = project.AddBasicStructureDocument("BasicStructure.docx");
        var original = File.ReadAllBytes(documentPath);
        BuildPackedConsumer(project);
        File.Exists(project.GeneratedFilePathFor("BasicStructure.docx")).Should().BeTrue();
        var cleanScriptFilePath = project.AddPowerShellPackageReferenceSample(build: true, buildTarget: "Clean");

        var tested = PowerShell実行結果.Run(cleanScriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.Exists(project.GeneratedFilePathFor("BasicStructure.docx")).Should().BeFalse();
        File.ReadAllBytes(documentPath).Should().Equal(original);
        File.Exists(Path.Combine(project.DirectoryPath, "Consumer.cs")).Should().BeTrue();
    }

    /// <summary>
    /// ビルド用タスク DLL が、利用アプリのアセンブリ参照や配布物に加わらないことを確認します。
    /// </summary>
    [Fact]
    public void パッケージのビルド用タスクDLLを利用アプリの参照に含めません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        PackProjectReferences(project);
        var scriptFilePath = project.AddPowerShellPackageReferenceSample(build: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        Directory.CreateDirectory(project.DirectoryPath);
        var scriptFilePath = project.AddPowerShellSdkProjectSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        var scriptFilePath = project.AddPowerShellGenerationSample();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Contain("public partial class BasicStructureDocument : Document");
    }

    /// <summary>
    /// SDK の通常ビルドだけで文書型を生成し、その型を参照するコードがコンパイルできることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトの通常ビルドでコードを自動生成してコンパイルできます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        var scriptFilePath = project.AddPowerShellSdkBuildSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        var scriptFilePath = project.AddPowerShellSdkBuildSample(warningsAsErrors: "CS0109");

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>
    /// RootNamespace を設定したプロジェクトで、指定した名前空間に生成型が含まれることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのRootNamespaceで生成型を利用できます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        project.AddBasicStructureDocument("BasicStructure.docx");
        var scriptFilePath = project.AddPowerShellSdkBuildSample(rootNamespace: "Sample.Documents");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var scriptFilePath = project.AddPowerShellSdkBuildSample(includeDocument: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>
    /// 生成対象が空ならタスク本体を読み込まなくてもビルドできることを確認します。
    /// </summary>
    [Fact]
    public void 対象Word文書がなければコード生成タスクを読み込みません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var script = project.AddPowerShellSdkBuildSample(includeDocument: false);
        var projectPath = Path.Combine(project.DirectoryPath, "DocumentAsData.BuildSample.csproj");
        var projectXml = XDocument.Load(projectPath);
        // タスクが起動されるとDLLの解決に失敗する設定で、生成対象なしの通常ビルドを確認します。
        projectXml.Descendants("DocumentAsDataTaskAssembly").Single().Value = "存在しないタスク.dll";
        projectXml.Save(projectPath);

        var tested = PowerShell実行結果.Run(script, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
    }

    /// <summary>
    /// 通常生成後に辞書を変更してデザイン時コンパイルを実行しても、生成ソースが変わらないことを確認します。
    /// </summary>
    [Fact]
    public void デザイン時のコンパイルでは辞書が変更されてもコードを再生成しません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddCustomerDataDocument("BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var generatedSource = File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"));
        project.AddProjectDictionaryFor(
            "BasicStructure.docx",
            """
            {
              "customerName": "ClientName"
            }
            """);
        var scriptFilePath = project.AddPowerShellSdkBuildSample(designTimeBuild: true);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllText(project.GeneratedFilePathFor("BasicStructure.docx"))
            .Should().Be(generatedSource);
    }

    /// <summary>
    /// DesignTimeBuild で既存の生成ソースが Compile に登録されることを確認します。
    /// </summary>
    [Fact]
    public void PowerShellからdotnet_msbuildのDesignTimeBuildで生成コードを参照できます()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellDesignTimeBuildSample();

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "Compile.txt"))
            .Should().Equal(project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx"));
    }

    /// <summary>
    /// SDK の既定 Compile と生成ソースの登録が重なっても、評価結果には一件だけ現れることを確認します。
    /// </summary>
    [Fact]
    public void SDK形式プロジェクトのDesignTimeBuildでは生成コードを既定Compileと重複させません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var generatedFilePath = project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx");
        var scriptFilePath = project.AddPowerShellSdkProjectSample(includeDocument: false);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample();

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample(includeGeneratedSourceAsNone: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample(includeGeneratedSourceAsContent: true);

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var scriptFilePath = project.AddPowerShellSdkProjectSample(designTimeBuild: false);

        var tested = PowerShell実行結果.Run(scriptFilePath, project.DirectoryPath);

        tested.ExitCode.Should().Be(0, tested.Output);
        File.ReadAllLines(Path.Combine(project.DirectoryPath, "CompileNesting.txt"))
            .Should().Equal(
                $"{project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx")}|BasicStructure.docx");
    }

    /// <summary>
    /// タスクに渡した文書と同じディレクトリに C# ソースが出力され、結果からそのファイルを取得できることを確認します。
    /// </summary>
    [Fact]
    public void DocumentAsData項目からWord文書の隣へ生成コードを出力します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath =
            project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var generatedFilePath = project.GeneratedFilePathFor(@"Schemas\BasicStructure.docx");
        var lastWriteTime = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        // 現在時刻との差を確実に作り、ファイルシステムの時刻精度を待機で補わないようにします。
        File.SetLastWriteTimeUtc(generatedFilePath, lastWriteTime);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        File.GetLastWriteTimeUtc(generatedFilePath).Should().Be(lastWriteTime);
    }

    /// <summary>
    /// 生成ファイルの MSBuild 項目から、生成元文書への対応と自動生成フラグを取得できることを確認します。
    /// </summary>
    [Fact]
    public void 生成コードは元Word文書へ紐づくメタデータを返します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath =
            project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath =
            project.AddCustomerDataDocument(@"Schemas\customerData.docx");
        project.AddProjectDictionaryFor(
            "customerData.docx",
            """
            {
              "customerName": "ClientName"
            }
            """);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource
            .Should().Contain("public string ClientName");
    }

    /// <summary>
    /// 元文書の隣とプロジェクト直下の辞書に異なる名前がある場合、文書の隣の指定が採用されることを確認します。
    /// </summary>
    [Fact]
    public void Word文書と同じディレクトリの辞書をプロジェクト直下の辞書より優先します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath =
            project.AddCustomerDataDocument(@"Schemas\customerData.docx");
        project.AddProjectDictionaryFor(
            "customerData.docx",
            """
            {
              "customerName": "ProjectRootClientName"
            }
            """);
        project.AddDocumentDictionaryFor(
            @"Schemas\customerData.docx",
            """
            {
              "customerName": "SameDirectoryClientName"
            }
            """);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource
            .Should().Contain("public string SameDirectoryClientName");
    }

    /// <summary>
    /// 辞書だけを書き換えて再生成した場合に、新しいプロパティ名がソースへ反映されることを確認します。
    /// </summary>
    [Fact]
    public void 辞書を変更して再生成すると生成プロパティ名を更新します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddCustomerDataDocument(@"Schemas\customerData.docx");
        project.AddProjectDictionaryFor(
            "customerData.docx",
            """
            {
              "customerName": "ClientName"
            }
            """);
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        File.ReadAllText(project.GeneratedFilePathFor(@"Schemas\customerData.docx"))
            .Should().Contain("public string ClientName");

        project.AddProjectDictionaryFor(
            "customerData.docx",
            """
            {
              "customerName": "RecipientName"
            }
            """);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource.Should().Contain("public string RecipientName")
            .And.NotContain("public string ClientName");
    }

    /// <summary>
    /// 辞書を削除した後に再生成すると、元名の規定の変換結果に戻ることを確認します。
    /// </summary>
    [Fact]
    public void 辞書を削除して再生成すると辞書なしのプロパティ名へ戻ります()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddCustomerDataDocument(@"Schemas\customerData.docx");
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        var sourceWithoutDictionary =
            File.ReadAllText(
                project.GeneratedFilePathFor(@"Schemas\customerData.docx"));
        var dictionaryFilePath =
            project.AddProjectDictionaryFor(
                "customerData.docx",
                """
                {
                  "customerName": "ClientName"
                }
                """);
        project.Generate(documentFilePath).Succeeded.Should().BeTrue();
        File.ReadAllText(project.GeneratedFilePathFor(@"Schemas\customerData.docx"))
            .Should().Contain("public string ClientName");

        File.Delete(dictionaryFilePath);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.SingleGeneratedSource.Should().Be(sourceWithoutDictionary);
    }

    /// <summary>
    /// 生成名が衝突するとタスクが失敗し、診断に元文書のパスと衝突情報が含まれることを確認します。
    /// </summary>
    [Fact]
    public void 生成プロパティ名が衝突した場合は対象文書を示して失敗します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddMergeFieldNameCollisionDocument(@"Schemas\NameCollision.docx");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddMergeFieldNameCollisionDocument(@"Schemas\NameCollision.docx");
        project.AddDocumentDictionaryFor(
            @"Schemas\NameCollision.docx",
            """
            {
              "customer-id": "CustomerIdDash"
            }
            """);

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeTrue();
        tested.Errors.Should().BeEmpty();
        tested.SingleGeneratedSource.Should().Contain("public string CustomerIdDash");
    }

    /// <summary>
    /// 指定した文書が存在しない場合、タスクが失敗して対象パスをエラーとして報告することを確認します。
    /// </summary>
    [Fact]
    public void 存在しないWord文書を指定すると対象文書を示して失敗します()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        Directory.CreateDirectory(project.DirectoryPath);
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
        using var project = MSBuild連携テストプロジェクト.Create();
        var documentFilePath = project.AddBasicStructureDocument(@"Schemas\BasicStructure.docx");
        var dictionaryFilePath =
            project.AddDocumentDictionaryFor(
                @"Schemas\BasicStructure.docx",
                "{");

        var tested = project.Generate(documentFilePath);

        tested.Succeeded.Should().BeFalse();
        tested.Errors.Should().ContainSingle();
        tested.Errors.Single().File.Should().Be(dictionaryFilePath);
    }

    /// <summary>
    /// 異なるフォルダーに同名の文書があっても、それぞれの文書の隣に独立した生成ソースが得られることを確認します。
    /// </summary>
    [Fact]
    public void 異なるディレクトリにある同名Word文書の生成ファイルは衝突しません()
    {
        using var project = MSBuild連携テストプロジェクト.Create();
        var orderFilePath =
            project.AddBasicStructureDocument(@"Orders\Master.docx");
        var archiveFilePath =
            project.AddBasicStructureDocument(@"Archive\Master.docx");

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
        using var project = MSBuild連携テストプロジェクト.Create();
        var valid = project.AddBasicStructureDocument("Valid.docx");
        var conflicting = project.AddMergeFieldNameCollisionDocument("Conflicting.docx");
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
}
