namespace Marimo.DocumentAsData.Test.TestDocuments;

/// <summary>
/// ネットワーク入力などを模して、順方向の読み取りだけを公開します。
/// Length・Positionへの参照やシーク、書き込みは失敗させ、入力能力への依存を検出します。
/// </summary>
/// <param name="source">このラッパーと共に閉じる読み取り元。</param>
sealed class NonSeekableReadStream(Stream source) : Stream
{
    /// <summary>読み取り元が現在読み取れるかどうかを返します。</summary>
    public override bool CanRead => source.CanRead;

    /// <summary>テスト入力がシークできないことを示すため、常にfalseを返します。</summary>
    public override bool CanSeek => false;

    /// <summary>読み取り専用の入力であるため、常にfalseを返します。</summary>
    public override bool CanWrite => false;

    /// <summary>全長が事前に分からない入力を再現します。</summary>
    /// <exception cref="NotSupportedException">長さを取得した場合。</exception>
    public override long Length => throw new NotSupportedException();

    /// <summary>位置の取得・設定ができない入力を再現します。</summary>
    /// <exception cref="NotSupportedException">位置を取得または設定した場合。</exception>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>読み取り元の現在位置から、指定したバッファーの範囲に読み込みます。</summary>
    /// <param name="buffer">読み取ったバイトの格納先。</param>
    /// <param name="offset">格納を始める添字。</param>
    /// <param name="count">読み取る最大バイト数。</param>
    /// <returns>実際に読み取ったバイト数。末尾では0。</returns>
    public override int Read(byte[] buffer, int offset, int count) =>
        source.Read(buffer, offset, count);

    /// <summary>シークを試みたテスト対象に、順方向入力の制約を通知します。</summary>
    /// <param name="offset">基準位置からの移動量（バイト）。</param>
    /// <param name="origin">移動量の基準位置。</param>
    /// <exception cref="NotSupportedException">シークした場合。</exception>
    public override long Seek(long offset, SeekOrigin origin) =>
        throw new NotSupportedException();

    /// <summary>読み取り用のテスト入力に対する書き込みを拒否します。</summary>
    /// <param name="buffer">書き込み元として渡されたバッファー。</param>
    /// <param name="offset">書き込み元の先頭の添字。</param>
    /// <param name="count">書き込みを要求したバイト数。</param>
    /// <exception cref="NotSupportedException">書き込んだ場合。</exception>
    public override void Write(byte[] buffer, int offset, int count) =>
        throw new NotSupportedException();

    /// <summary>読み取り用のテスト入力に対する長さの変更を拒否します。</summary>
    /// <param name="value">設定を要求した長さ（バイト）。</param>
    /// <exception cref="NotSupportedException">長さを変更した場合。</exception>
    public override void SetLength(long value) =>
        throw new NotSupportedException();

    /// <summary>読み取り用のテスト入力に対するフラッシュを拒否します。</summary>
    /// <exception cref="NotSupportedException">フラッシュした場合。</exception>
    public override void Flush() => throw new NotSupportedException();

    /// <summary>明示的に破棄するときは、所有している読み取り元も閉じます。</summary>
    /// <param name="disposing">マネージドリソースを解放する場合はtrue。</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            source.Dispose();
        }
        base.Dispose(disposing);
    }
}
