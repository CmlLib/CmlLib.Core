# Downloading files with an unknown length

A library entry can omit its size, which the version parser represents as zero. Responses can also omit their length, including after HTTP gzip decompression. With byte progress enabled, this combination selected a zero-length read buffer and the installer completed with an empty file.

The downloader now uses its default positive buffer size for nonpositive lengths. The installer regression test exercises a nonempty decompressed stream without a length header and checks both the installed bytes and the reported bytes copied.
