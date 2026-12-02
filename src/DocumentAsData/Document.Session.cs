using DocumentFormat.OpenXml.Packaging;
using Packaging = DocumentFormat.OpenXml.Packaging;

namespace Marimo.DocumentAsData;

public partial class Document
{
    /// <summary>
    /// SDK文書の保存と生存期間を管理します。Streamの入出力契約とは別に、
    /// 保存元ファイルの束縛と作業領域の所有権を引き受けます。
    /// </summary>
    sealed partial class DocumentSession : IDisposable
    {
        /// <summary>
        /// 保存元を変更せずにSDKが読み書きする作業領域です。
        /// </summary>
        readonly Stream workingStream;

        /// <summary>
        /// このセッションが所有する保存元のStreamです。作業領域とは別の実体です。
        /// パス版では元ファイルの束縛を維持し、Save時だけ開き直します。
        /// Stream版では保存元を所有しないためnullです。
        /// </summary>
        Stream? sourceStream;

        /// <summary>
        /// Saveで上書きする元ファイルの絶対パスです。Stream版はnullで、上書き保存を提供しません。
        /// </summary>
        readonly string? filePath;

        /// <summary>
        /// 二重解放と、解放後の保存によるファイルの再束縛を防ぎます。
        /// </summary>
        bool closed;

        /// <summary>
        /// 作業領域上でSDK文書を開き、領域の所有権を引き受けます。
        /// 開けなかった場合も作業領域を解放します。
        /// </summary>
        /// <param name="workingStream">SDKが読み書きする、このセッション所有のStream。</param>
        /// <param name="sourceStream">このセッションが所有する保存元のStream。借用Stream版ではnull。</param>
        /// <param name="filePath">保存元の絶対パス。借用Stream版ではnull。</param>
        DocumentSession(Stream workingStream, Stream? sourceStream, string? filePath)
        {
            this.workingStream = workingStream;
            this.sourceStream = sourceStream;
            this.filePath = filePath;
            try
            {
                // SDKは空Streamも開けるため、パス指定・Stream指定とも文書がない入力を拒否します。
                if (workingStream.Length == 0)
                {
                    throw new InvalidDataException();
                }
                Document = Packaging.WordprocessingDocument.Open(workingStream, true, new OpenSettings { AutoSave = false });
            }
            catch
            {
                workingStream.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 項目の読み書きとOOXML検証に使うSDK文書です。解放と保存はセッションが管理します。
        /// </summary>
        internal Packaging.WordprocessingDocument Document { get; }

        /// <summary>
        /// 保存元ファイルを束縛し、先に作業コピーを作って開きます。
        /// Saveで元ファイルを閉じても、SDKの読み取り先が失われないようにします。
        /// </summary>
        /// <param name="filePath">開くDOCXファイルのパス。</param>
        /// <returns>元ファイルと作業領域を所有するセッション。</returns>
        internal static DocumentSession Open(string filePath)
        {
            filePath = Path.GetFullPath(filePath);
            var sourceStream = File.OpenRead(filePath);
            try
            {
                return new(CreateWorkingCopy(sourceStream, 0), sourceStream, filePath);
            }
            catch
            {
                sourceStream.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 借りたStreamへの書き込みをコピーへ隔離して開きます。元Streamは所有しません。
        /// </summary>
        /// <param name="source">呼び出し側が所有する、現在位置からDOCXを読み取れるStream。</param>
        /// <returns>SDK文書とコピー切り替え用のラッパーを所有するセッション。</returns>
        /// <exception cref="InvalidDataException">入力の現在位置以降に文書データがない場合。</exception>
        internal static DocumentSession Open(Stream source) =>
            new(new CopyOnWriteStream(source), null, null);

        /// <summary>
        /// 入力の現在位置以降を独立した編集領域へコピーし、指定位置から読み書きできる状態にします。
        /// コピーや位置設定に失敗した場合は、新しく作った領域を解放します。
        /// </summary>
        /// <param name="source">コピー対象の先頭に位置する入力Stream。所有権は引き受けません。</param>
        /// <param name="position">コピー後の編集領域の読み書き位置。</param>
        /// <returns>入力の内容を複製した、拡張可能な編集領域。</returns>
        static MemoryStream CreateWorkingCopy(Stream source, long position)
        {
            var copy = new MemoryStream();
            try
            {
                source.CopyTo(copy);
                copy.Position = position;
                return copy;
            }
            catch
            {
                copy.Dispose();
                throw;
            }
        }

        /// <summary>
        /// 元ファイルの束縛を保存中だけ解除し、保存処理が終わったら再び束縛します。
        /// </summary>
        /// <param name="documentType">解放済み例外で報告する、公開文書オブジェクトの実行時型。</param>
        /// <exception cref="NotSupportedException">呼び出し側から借りたStreamの場合。</exception>
        /// <exception cref="ObjectDisposedException">所有するファイルが既に閉じられている場合。</exception>
        internal void Save(Type documentType)
        {
            if (filePath is null)
            {
                throw new NotSupportedException();
            }

            ObjectDisposedException.ThrowIf(closed, documentType);
            sourceStream?.Dispose();
            try
            {
                SaveAs(filePath);
            }
            finally
            {
                sourceStream = File.OpenRead(filePath);
            }
        }

        /// <summary>
        /// SDKの複製を閉じることで、戻る時点で保存先のDOCXを完成させ、束縛を残しません。
        /// </summary>
        /// <param name="filePath">保存先ファイルのパス。</param>
        internal void SaveAs(string filePath)
        {
            using var savedDocument = Document.Clone(filePath);
        }

        /// <summary>
        /// SDKが要求する読み書き可能なメモリ上でDOCXを完成させてから、出力先全体を置き換えます。
        /// </summary>
        /// <param name="destination">DOCXの出力先。</param>
        internal void SaveAs(Stream destination)
        {
            using var output = new MemoryStream();
            // ZIPの終端を含めて確定してからコピーするため、複製した文書をここで閉じます。
            Document.Clone(output).Dispose();
            output.Position = 0;
            destination.Position = 0;
            destination.SetLength(0);
            output.CopyTo(destination);
        }

        /// <summary>
        /// SDK文書、作業領域、元ファイルの順で解放します。未保存の変更は書き戻しません。
        /// </summary>
        public void Dispose()
        {
            if (closed)
            {
                return;
            }

            try
            {
                Document.Dispose();
            }
            finally
            {
                workingStream.Dispose();
                sourceStream?.Dispose();
                closed = true;
            }
        }
    }
}
