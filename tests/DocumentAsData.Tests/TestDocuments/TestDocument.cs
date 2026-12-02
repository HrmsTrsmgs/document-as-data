using System.Buffers.Binary;

using AwesomeAssertions;
using DocumentFormat.OpenXml.Packaging;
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
    public static MemoryStream CreateMemoryStream(string sourcePath)
    {
        var stream = new MemoryStream();
        stream.Write(File.ReadAllBytes(sourcePath));
        stream.Position = 0;
        return stream;
    }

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
}
