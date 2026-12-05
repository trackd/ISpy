namespace ISpy.Utilities;

/// <summary>Immutable identity captured when metadata is opened, not when it is later reused.</summary>
internal readonly record struct MetadataFileStamp(string Path, long Length, DateTime WriteTime, long MvidOffset, Guid Mvid) {
    public static MetadataFileStamp Capture(MetadataFile metadata) {
        GuidHandle handle = metadata.Metadata.GetModuleDefinition().Mvid;
        if (handle.IsNil) throw new InvalidOperationException("Metadata has no module identity.");
        var file = new FileInfo(metadata.FileName);
        long offset = metadata.MetadataOffset + MetadataReaderExtensions.GetHeapMetadataOffset(metadata.Metadata, HeapIndex.Guid)
            + (MetadataTokens.GetHeapOffset(handle) - 1L) * 16;
        return new MetadataFileStamp(metadata.FileName, file.Length, file.LastWriteTimeUtc, offset, metadata.Metadata.GetGuid(handle));
    }

    public bool IsCurrent() {
        var file = new FileInfo(Path);
        if (!file.Exists || file.Length != Length || file.LastWriteTimeUtc != WriteTime || Mvid == Guid.Empty) return false;
        using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        stream.Position = MvidOffset;
#if NETSTANDARD2_0
        var bytes = new byte[16];
        int position = 0;
        while (position < bytes.Length) {
            int read = stream.Read(bytes, position, bytes.Length - position);
            if (read == 0) return false;
            position += read;
        }
        return new Guid(bytes) == Mvid;
#else
        Span<byte> bytes = stackalloc byte[16];
        stream.ReadExactly(bytes);
        return new Guid(bytes) == Mvid;
#endif
    }
}
