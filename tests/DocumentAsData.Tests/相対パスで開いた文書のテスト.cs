using AwesomeAssertions;
using Marimo.DocumentAsData.Test.TestDocuments;

namespace Marimo.DocumentAsData.Test;

/// <summary>プロセスの作業ディレクトリを変更する、相対パスの保存テストです。</summary>
[Collection<CurrentDirectoryCollection>]
public class 相対パスで開いた文書のテスト
{
    /// <summary>保存する値を持つ単純MERGEFIELDの固定文書。</summary>
    static readonly string SimpleMergeFieldsPath = Path.Combine("TestData", "単純形式のMERGEFIELD.docx");

    /// <summary>変更されないことを確認する比較用の固定文書。</summary>
    static readonly string EmptyDocumentPath = Path.Combine("TestData", "空の文書.docx");

    /// <summary>二つの作業ディレクトリで共通する相対パス。</summary>
    const string RelativePath = "文書.docx";

    /// <summary>相対パスで開いた後に作業ディレクトリを変更しても、元のパスだけを更新することを確認します。</summary>
    [Fact]
    public void Saveは作業ディレクトリが変わっても相対パスで開いた元ファイルへ保存します()
    {
        using var directories =
            ArrangeForSaveは作業ディレクトリが変わっても相対パスで開いた元ファイルへ保存します();

        Environment.CurrentDirectory = directories.SourceDirectory;
        using (var document = Document.Open(RelativePath))
        {
            document.MergeFields["CustomerName"].Text = "変更後";
            Environment.CurrentDirectory = directories.OtherDirectory;

            document.Save();
        }

        Environment.CurrentDirectory = directories.OriginalDirectory;
        using var saved = Document.Open(directories.SourcePath);
        saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
        File.ReadAllBytes(directories.OtherPath).Should().Equal(File.ReadAllBytes(EmptyDocumentPath));
    }

    /// <summary>内容が異なる同名の文書を、二つの独立したディレクトリに用意します。</summary>
    /// <returns>元の作業ディレクトリと一時文書の場所を保持する準備結果。</returns>
    static TestDirectories ArrangeForSaveは作業ディレクトリが変わっても相対パスで開いた元ファイルへ保存します()
    {
        var directories =
            new TestDirectories(
                Environment.CurrentDirectory,
                Directory.CreateTempSubdirectory("DocumentAsData-Source-"),
                Directory.CreateTempSubdirectory("DocumentAsData-Other-"));
        try
        {
            File.Copy(SimpleMergeFieldsPath, directories.SourcePath);
            File.Copy(EmptyDocumentPath, directories.OtherPath);
            return directories;
        }
        catch
        {
            directories.Dispose();
            throw;
        }
    }

    /// <summary>作業ディレクトリを復元し、二つの一時ディレクトリを片付けます。</summary>
    /// <param name="originalDirectory">テスト開始時の作業ディレクトリ。</param>
    /// <param name="sourceDirectory">相対パスで開く文書を置いた一時ディレクトリ。</param>
    /// <param name="otherDirectory">同名の比較用文書を置いた一時ディレクトリ。</param>
    sealed class TestDirectories(
        string originalDirectory,
        DirectoryInfo sourceDirectory,
        DirectoryInfo otherDirectory) : IDisposable
    {
        /// <summary>復元する元の作業ディレクトリ。</summary>
        public string OriginalDirectory => originalDirectory;

        /// <summary>最初に作業ディレクトリにする場所。</summary>
        public string SourceDirectory => sourceDirectory.FullName;

        /// <summary>保存時に作業ディレクトリにする場所。</summary>
        public string OtherDirectory => otherDirectory.FullName;

        /// <summary>編集して保存する文書の絶対パス。</summary>
        public string SourcePath => Path.Combine(SourceDirectory, RelativePath);

        /// <summary>変更されないことを検証する同名文書の絶対パス。</summary>
        public string OtherPath => Path.Combine(OtherDirectory, RelativePath);

        /// <summary>作業ディレクトリを戻してから、一時文書とその親ディレクトリを片付けます。</summary>
        public void Dispose()
        {
            Environment.CurrentDirectory = OriginalDirectory;
            File.Delete(SourcePath);
            File.Delete(OtherPath);
            sourceDirectory.Delete();
            otherDirectory.Delete();
        }
    }
}
