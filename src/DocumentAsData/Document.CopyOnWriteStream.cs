namespace Marimo.DocumentAsData;

public partial class Document
{
    sealed partial class DocumentSession
    {
        /// <summary>
        /// SDKの書き込みを拡張可能なコピーへ隔離し、元Streamの内容を保護します。
        /// シーク可能な入力は最初の書き込み時、非シーク入力は読み取り前にコピーします。
        /// 元Streamは借りるだけで、このラッパーは閉じません。文書の保存やファイルの束縛は扱いません。
        /// </summary>
        sealed class CopyOnWriteStream : Stream
        {
            /// <summary>
            /// コピーへの切り替え前の読み取り元です。所有権は呼び出し側に残します。
            /// </summary>
            readonly Stream source;

            /// <summary>
            /// Open時の位置を文書の先頭とし、前置データを読み書き対象から除きます。
            /// </summary>
            readonly long sourceOffset;

            /// <summary>
            /// SDKによる変更を保持する作業領域です。非シーク入力では読み取り前に作成します。
            /// </summary>
            MemoryStream? workingCopy;

            /// <summary>
            /// 入力の現在位置を記録します。シーク不可の入力は、SDKがランダムアクセスできるよう先にコピーします。
            /// </summary>
            /// <param name="source">呼び出し側が所有する、現在位置から文書を読み取れるStream。</param>
            internal CopyOnWriteStream(Stream source)
            {
                this.source = source;
                if (source.CanSeek)
                {
                    sourceOffset = source.Position;
                }
                else
                {
                    GetOrCreateWorkingCopy();
                }
            }

            /// <summary>
            /// コピーへの切り替え前は元Stream、切り替え後は作業領域を読みます。
            /// </summary>
            Stream Current => workingCopy ?? source;

            /// <inheritdoc />
            public override bool CanRead => Current.CanRead;

            /// <inheritdoc />
            public override bool CanSeek => Current.CanSeek;

            /// <summary>
            /// 書き込み先には拡張可能なコピーを使います。
            /// </summary>
            public override bool CanWrite => true;

            /// <inheritdoc />
            public override long Length => workingCopy?.Length ?? source.Length - sourceOffset;

            /// <inheritdoc />
            public override long Position
            {
                get => workingCopy?.Position ?? source.Position - sourceOffset;
                set => Current.Position = workingCopy is null ? sourceOffset + value : value;
            }

            /// <inheritdoc />
            public override int Read(byte[] buffer, int offset, int count) =>
                Current.Read(buffer, offset, count);

            /// <inheritdoc />
            public override long Seek(long offset, SeekOrigin origin) =>
                workingCopy is not null
                    ? workingCopy.Seek(offset, origin)
                    : source.Seek(origin == SeekOrigin.Begin ? sourceOffset + offset : offset, origin) - sourceOffset;

            /// <inheritdoc />
            public override void Write(byte[] buffer, int offset, int count) =>
                GetOrCreateWorkingCopy().Write(buffer, offset, count);

            /// <inheritdoc />
            public override void SetLength(long value) =>
                GetOrCreateWorkingCopy().SetLength(value);

            /// <inheritdoc />
            public override void Flush() => workingCopy?.Flush();

            /// <summary>
            /// 文書先頭からの読み書き位置を保ってコピーします。非シーク入力の位置は参照しません。
            /// 以後は同じ作業領域を使い、元Streamへ書き戻しません。
            /// </summary>
            /// <returns>このラッパーが所有する拡張可能な作業領域。</returns>
            MemoryStream GetOrCreateWorkingCopy()
            {
                if (workingCopy is null)
                {
                    var position = source.CanSeek ? Position : 0;
                    if (source.CanSeek)
                    {
                        source.Position = sourceOffset;
                    }
                    workingCopy = DocumentSession.CreateWorkingCopy(source, position);
                }

                return workingCopy;
            }

            /// <summary>
            /// 所有する作業コピーだけを解放し、呼び出し側のStreamは残します。
            /// </summary>
            /// <param name="disposing">マネージドリソースも解放する場合はtrue。</param>
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    workingCopy?.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
