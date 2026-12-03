using System.Buffers.Binary;

using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
using Marimo.DocumentAsData.Test.テスト補助;
using Wordprocessing = DocumentFormat.OpenXml.Wordprocessing;

namespace Marimo.DocumentAsData.Test.TestDocuments;

/// <summary>固定文書をテストごとに独立して開くためのコピー、ストリーム、保存先を用意します。</summary>
static class TestDocument
{
    /// <summary>保存後のWord文書に、検査対象の本文があることを確かめる操作を提供します。</summary>
    /// <param name="self">本文の構造を検査するために開いた文書です。</param>
    extension(WordprocessingDocument self)
    {
        /// <summary>
        /// テストで本文の要素を調べる前に、メインパートの文書ルートが存在することを確認します。
        /// </summary>
        internal Wordprocessing.Document RequiredDocument
        {
            get
            {
                var document = self.MainDocumentPart?.Document;
                document.Should().NotBeNull();
                return document;
            }
        }
    }

    /// <summary>条件に対応する固定文書をテストごとに開きます。</summary>
    /// <param name="fileName">TestData内の固定文書名。</param>
    /// <param name="validate">開くときにOOXMLも検証するかどうか。</param>
    /// <returns>呼び出し側が使用後に閉じる文書。</returns>
    internal static Document ArrangeDocument(string fileName, bool validate = false) =>
        Document.Open(Path.Combine("TestData", fileName), validate);

    /// <summary>固定文書のコピーを用意し、使用後に削除できるようにします。</summary>
    /// <param name="sourcePath">元の状態を保持する固定文書のパス。</param>
    /// <param name="filePath">コピーした文書のパス。</param>
    /// <returns>コピーを削除するための所有者。</returns>
    internal static TemporaryFile ArrangeTemporaryCopy(string sourcePath, out string filePath)
    {
        filePath = CreateTemporaryCopy(sourcePath);
        return new(filePath);
    }

    /// <summary>保存先のパスを割り当て、使用後に削除できるようにします。</summary>
    /// <param name="filePath">まだファイルが存在しない保存先のパス。</param>
    /// <returns>保存先を削除するための所有者。</returns>
    internal static TemporaryFile ArrangeOutputFile(out string filePath)
    {
        filePath = CreateOutputPath();
        return new(filePath);
    }

    /// <summary>開いた文書とテスト専用のコピーを一緒に所有します。</summary>
    /// <param name="sourcePath">コピー元の固定文書のパス。</param>
    /// <param name="document">コピーを開いた文書。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <returns>文書を閉じてからコピーを削除するための所有者。</returns>
    internal static IDisposable ArrangeOpenedCopy(string sourcePath, out Document document, bool validate = false) =>
        ArrangeOpenedCopy(sourcePath, out document, out _, validate);

    /// <summary>開いた文書とテスト専用のコピーを用意し、コピーのパスも返します。</summary>
    /// <param name="sourcePath">コピー元の固定文書のパス。</param>
    /// <param name="document">コピーを開いた文書。</param>
    /// <param name="filePath">コピーを開き直すなど、テストで確認するためのパス。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <returns>文書を閉じてからコピーを削除するための所有者。</returns>
    internal static IDisposable ArrangeOpenedCopy(
        string sourcePath,
        out Document document,
        out string filePath,
        bool validate = false)
    {
        var copy = ArrangeTemporaryCopy(sourcePath, out filePath);
        try
        {
            document = Document.Open(filePath, validate);
            return new OrderedDisposal(document, copy);
        }
        catch
        {
            copy.Dispose();
            throw;
        }
    }

    /// <summary>一時コピーを開き、別ファイルへ保存するためのパスを割り当てます。</summary>
    /// <param name="sourcePath">コピー元の固定文書のパス。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <param name="verifyInput">必要に応じて開く前にコピーを検査する処理。</param>
    /// <returns>入力文書と入出力のファイルを所有する準備結果。</returns>
    internal static FileSave ArrangeFileSave(
        string sourcePath,
        bool validate = false,
        Action<string>? verifyInput = null)
    {
        var copiedPath = CreateTemporaryCopy(sourcePath);
        var outputPath = CreateOutputPath();
        try
        {
            verifyInput?.Invoke(copiedPath);
            return new(
                Document.Open(copiedPath, validate),
                outputPath,
                new OrderedDisposal(new TemporaryFile(outputPath), new TemporaryFile(copiedPath)));
        }
        catch
        {
            File.Delete(copiedPath);
            throw;
        }
    }

    /// <summary>固定文書と別ファイルへの保存先を用意します。</summary>
    /// <param name="fileName">TestData内の固定文書名。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <returns>固定文書と保存先を所有する準備結果。</returns>
    internal static FileSave ArrangeFixtureFileSave(string fileName, bool validate = false)
    {
        var output = ArrangeOutputFile(out var outputPath);
        return new(ArrangeDocument(fileName, validate), outputPath, output);
    }

    /// <summary>入力文書と、その編集内容を保存する一時ファイルを所有します。</summary>
    /// <param name="document">開いている入力文書。</param>
    /// <param name="outputPath">編集内容の保存先。</param>
    /// <param name="files">保存先や入力のコピーを削除するための所有者。</param>
    internal sealed class FileSave(Document document, string outputPath, IDisposable files) : IDisposable
    {
        /// <summary>保存または破棄によって入力文書を閉じたかどうか。</summary>
        bool inputClosed;

        /// <summary>編集対象の入力文書。</summary>
        internal Document Input => document;

        /// <summary>保存後に開き直すファイルのパス。</summary>
        internal string OutputPath => outputPath;

        /// <summary>編集内容を保存し、結果を開き直す前に入力文書を閉じます。</summary>
        internal void SaveAndCloseInput()
        {
            try
            {
                document.SaveAs(outputPath);
            }
            finally
            {
                CloseInput();
            }
        }

        /// <summary>入力文書を一度だけ閉じます。</summary>
        void CloseInput()
        {
            if (!inputClosed)
            {
                inputClosed = true;
                document.Dispose();
            }
        }

        /// <summary>入力文書を閉じ、保存した一時ファイルを削除します。</summary>
        public void Dispose()
        {
            try
            {
                CloseInput();
            }
            finally
            {
                files.Dispose();
            }
        }
    }

    /// <summary>入力ストリームと、それを開いた文書をまとめて所有します。</summary>
    /// <param name="source">入力ストリーム。この準備処理へ所有権を渡します。</param>
    /// <param name="document">入力ストリームを開いた文書。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <returns>文書を閉じてから入力を破棄するための所有者。</returns>
    internal static IDisposable ArrangeOpenedStream(Stream source, out Document document, bool validate = false)
    {
        try
        {
            document = Document.Open(source, validate);
            return new OrderedDisposal(document, source);
        }
        catch
        {
            source.Dispose();
            throw;
        }
    }

    /// <summary>固定文書をストリームから開き、空の保存先を用意します。</summary>
    /// <param name="sourcePath">固定文書のパス。</param>
    /// <returns>入力文書、保存先、入力ストリームを所有する準備結果。</returns>
    internal static StreamSave ArrangeStreamSave(string sourcePath) =>
        ArrangeStreamSave(ArrangeInputStream(sourcePath));

    /// <summary>入力ストリームを文書として開き、空の保存先を用意します。</summary>
    /// <param name="source">文書として開くストリーム。この準備処理へ所有権を渡します。</param>
    /// <param name="validate">開くときにOOXMLを検証する場合はtrue。</param>
    /// <returns>入力文書、保存先、入力ストリームを所有する準備結果。</returns>
    internal static StreamSave ArrangeStreamSave(Stream source, bool validate = false)
    {
        var input = ArrangeOpenedStream(source, out var document, validate);
        return new(document, ArrangeOutputStream(), input);
    }

    /// <summary>ストリームから開いた文書と入出力のストリームを所有します。</summary>
    /// <param name="document">入力ストリームから開いた文書。</param>
    /// <param name="output">編集内容の保存先。</param>
    /// <param name="inputLifetime">文書と入力ストリームを閉じるための所有者。</param>
    internal sealed class StreamSave(Document document, MemoryStream output, IDisposable inputLifetime) : IDisposable
    {
        /// <summary>編集対象の文書。</summary>
        internal Document Input => document;

        /// <summary>編集内容を保存するストリーム。</summary>
        internal MemoryStream Output => output;

        /// <summary>保存先を閉じてから、文書と入力ストリームを閉じます。</summary>
        public void Dispose()
        {
            using (inputLifetime)
                output.Dispose();
        }
    }

    /// <summary>元の内容と比較できるよう、別のバッファーを使う固定容量の入力を用意します。</summary>
    /// <param name="sourcePath">固定文書のパス。</param>
    /// <param name="original">元の内容と比較するためのバイト列。</param>
    /// <param name="writable">入力を引き続き書き込める場合はtrue。</param>
    /// <returns>呼び出し側が使用後に閉じるストリーム。</returns>
    internal static MemoryStream ArrangeFixedInput(string sourcePath, out byte[] original, bool writable = true)
    {
        original = File.ReadAllBytes(sourcePath);
        return new([.. original], writable);
    }

    /// <summary>二回分の保存先を確保し、保存したファイルの後片付けをまとめます。</summary>
    /// <param name="firstPath">一つ目に使用する保存先。</param>
    /// <param name="secondPath">二つ目に使用する保存先。</param>
    /// <returns>保存先を使用後に削除するための所有者。</returns>
    internal static IDisposable ArrangeTwoOutputFiles(out string firstPath, out string secondPath)
    {
        firstPath = CreateOutputPath();
        secondPath = CreateOutputPath();
        return new OrderedDisposal(new TemporaryFile(secondPath), new TemporaryFile(firstPath));
    }

    /// <summary>他のテストと保存先が重ならないよう、一時ディレクトリ内のDOCXパスを割り当てます。</summary>
    /// <returns>まだファイルを作成していない出力先のパスです。</returns>
    public static string CreateOutputPath() =>
        Path.Combine(
            Path.GetTempPath(),
            $"DocumentAsData-Output-{Guid.NewGuid():N}.docx");

    /// <summary>入力文書をテスト専用の一時ファイルに複製し、コピーを編集できるようにします。</summary>
    /// <param name="sourcePath">元の状態を保持したい固定文書のパスです。</param>
    /// <returns>呼び出し側が使用後に削除するコピーのパスです。</returns>
    public static string CreateTemporaryCopy(string sourcePath)
    {
        var filePath = CreateOutputPath();
        File.Copy(sourcePath, filePath);
        return filePath;
    }

    /// <summary>固定文書の全バイトを書き込み可能なストリームにコピーし、先頭から読み取れる状態にします。</summary>
    /// <param name="sourcePath">ストリーム入力として使う文書のパスです。</param>
    /// <returns>呼び出し側が破棄する、拡張可能なメモリストリームです。</returns>
    public static MemoryStream ArrangeInputStream(string sourcePath)
    {
        var stream = new MemoryStream();
        stream.Write(File.ReadAllBytes(sourcePath));
        stream.Position = 0;
        return stream;
    }

    /// <summary>ストリームへ保存するテストで、空の書き込み可能な保存先を用意します。</summary>
    /// <returns>呼び出し側が使用後に破棄する、空のメモリストリーム。</returns>
    internal static MemoryStream ArrangeOutputStream() => new();

    /// <summary>保存直後のストリームを先頭へ戻し、DOCXとして検証付きで開きます。</summary>
    /// <param name="stream">保存済みDOCXを持つ呼び出し側の出力ストリーム。</param>
    /// <returns>呼び出し側が破棄する再読込後の文書。</returns>
    internal static Document OpenSavedDocument(Stream stream)
    {
        stream.Position = 0;
        return Document.Open(stream, validate: true);
    }

    /// <summary>ZIPの終端レコードから、余分な末尾データを含まないパッケージの長さを求めます。</summary>
    /// <param name="package">ZIPの先頭から末尾までのバイト列。</param>
    /// <returns>終端レコードに宣言されたコメントを含む長さ。</returns>
    internal static int PackageEnd(ReadOnlySpan<byte> package)
    {
        const int endRecordLength = 22;
        const uint endSignature = 0x06054b50;

        for (var offset = package.Length - endRecordLength; offset >= 0; offset--)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(package[offset..]) != endSignature)
            {
                continue;
            }

            var commentLength = BinaryPrimitives.ReadUInt16LittleEndian(package[(offset + 20)..]);
            return offset + endRecordLength + commentLength;
        }

        throw new InvalidDataException("保存結果にZIPの終端レコードがありません。");
    }

    /// <summary>二つのリソースを指定の順に破棄します。</summary>
    /// <param name="first">先に破棄するリソース。</param>
    /// <param name="second">後に破棄するリソース。</param>
    sealed class OrderedDisposal(IDisposable first, IDisposable second) : IDisposable
    {
        /// <summary>最初のリソースの破棄に失敗した場合も、次のリソースを破棄します。</summary>
        public void Dispose()
        {
            try
            {
                first.Dispose();
            }
            finally
            {
                second.Dispose();
            }
        }
    }
}
