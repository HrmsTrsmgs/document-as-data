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

    /// <summary>相対パスで開いた後に作業ディレクトリを変更しても、元のパスだけを更新することを確認します。</summary>
    [Fact]
    public void Saveは作業ディレクトリが変わっても相対パスで開いた元ファイルへ保存します()
    {
        var originalDirectory = Environment.CurrentDirectory;
        var sourceDirectory = Directory.CreateTempSubdirectory("DocumentAsData-Source-");
        var otherDirectory = Directory.CreateTempSubdirectory("DocumentAsData-Other-");
        var sourcePath = Path.Combine(sourceDirectory.FullName, "文書.docx");
        var otherPath = Path.Combine(otherDirectory.FullName, "文書.docx");

        try
        {
            File.Copy(SimpleMergeFieldsPath, sourcePath);
            File.Copy(EmptyDocumentPath, otherPath);
            Environment.CurrentDirectory = sourceDirectory.FullName;

            using (var document = Document.Open("文書.docx"))
            {
                document.MergeFields["CustomerName"].Text = "変更後";
                Environment.CurrentDirectory = otherDirectory.FullName;

                document.Save();
            }

            Environment.CurrentDirectory = originalDirectory;
            using var saved = Document.Open(sourcePath);
            saved.MergeFields["CustomerName"].Text.Should().Be("変更後");
            // 新しい作業ディレクトリにある同名ファイルへ上書きしてはいけません。
            File.ReadAllBytes(otherPath).Should().Equal(File.ReadAllBytes(EmptyDocumentPath));
        }
        finally
        {
            Environment.CurrentDirectory = originalDirectory;
            File.Delete(sourcePath);
            File.Delete(otherPath);
            sourceDirectory.Delete();
            otherDirectory.Delete();
        }
    }
}
