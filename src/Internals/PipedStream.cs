namespace CmlLib.Core.Internals;

internal class PipedStream : Stream, IDisposable
{
    private readonly Stream _source;
    private readonly Stream _writer;
    private readonly bool _writeToEndOnClose;
    private bool _reachedEnd;
    private bool _disposed;

    public PipedStream(Stream source, Stream writer, bool writeToEndOnClose)
    {
        _source = source;
        _writer = writer;
        _writeToEndOnClose = writeToEndOnClose;
    }

    public override bool CanRead => _source.CanRead;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _source.Length;

    public override long Position 
    {
        get => _source.Position;
        set => throw new InvalidOperationException(); 
    }

    public override void Flush()
    {
        _writer.Flush();   
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        var read = _source.Read(buffer, offset, count);
        if (read > 0)
            _writer.Write(buffer, offset, read);
        else if (count > 0)
            _reachedEnd = true;
        return read;
    }

    public override async Task<int> ReadAsync(
        byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        var read = await _source.ReadAsync(buffer, offset, count, cancellationToken);
        if (read > 0)
        {
            // Once read, these bytes cannot be recovered by the final copy.
            var writeToken = cancellationToken;
            if (_writeToEndOnClose)
                writeToken = CancellationToken.None;
            await _writer.WriteAsync(buffer, offset, read, writeToken);
        }
        else if (count > 0)
            _reachedEnd = true;
        return read;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new InvalidOperationException();
    }

    public override void SetLength(long value)
    {
        throw new InvalidOperationException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new InvalidOperationException();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            using var writer = _writer;
            using var source = _source;
            if (_writeToEndOnClose && !_reachedEnd)
                source.CopyTo(writer);
        }
        base.Dispose(disposing);
    }
}
