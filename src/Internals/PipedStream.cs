namespace CmlLib.Core.Internals;

internal class PipedStream : Stream, IDisposable
{
    private readonly Stream _source;
    private readonly Stream _writer;
    private bool _reachedEnd;

    public PipedStream(Stream source, Stream writer)
    {
        _source = source;
        _writer = writer;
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
            await _writer.WriteAsync(buffer, offset, read, cancellationToken);
        else if (count > 0)
            _reachedEnd = true;
        return read;
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        if (_reachedEnd)
            return;

        await _source.CopyToAsync(_writer, StreamHelper.GetCopyBufferSize(_source), cancellationToken);
        _reachedEnd = true;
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
        if (disposing)
        {
            try
            {
                _source.Dispose();
            }
            finally
            {
                _writer.Dispose();
            }
        }
        base.Dispose(disposing);
    }
}
