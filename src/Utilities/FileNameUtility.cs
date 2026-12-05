namespace ISpy.Utilities;

/// <summary>Writes sanitized filename segments and an extension directly to the final output.</summary>
internal static class FileNameUtility {
    private static readonly char[] InvalidCharacters = Path.GetInvalidFileNameChars();

    public static string Create(ReadOnlySpan<char> name, ReadOnlySpan<char> extension) {
        int length = extension.Length;
        bool haveSegment = false, inSegment = false;
        foreach (char character in name) {
            if (InvalidCharacters.AsSpan().IndexOf(character) >= 0) {
                inSegment = false;
                continue;
            }
            if (!inSegment && haveSegment) length = checked(length + 1);
            length = checked(length + 1);
            haveSegment = inSegment = true;
        }
        if (length == 0) return string.Empty;
        var state = new FileName(name, extension);
#if NETSTANDARD2_0
        char[]? rented = null;
        Span<char> buffer = length <= 256 ? stackalloc char[length]
            : (rented = System.Buffers.ArrayPool<char>.Shared.Rent(length)).AsSpan(0, length);
        try {
            state.WriteTo(buffer);
            return buffer.ToString();
        }
        finally {
            if (rented is not null) System.Buffers.ArrayPool<char>.Shared.Return(rented);
        }
#else
        return string.Create(length, state, static (destination, value) => value.WriteTo(destination));
#endif
    }

    private readonly ref struct FileName(ReadOnlySpan<char> name, ReadOnlySpan<char> extension) {
        private readonly ReadOnlySpan<char> _name = name;
        private readonly ReadOnlySpan<char> _extension = extension;
        public void WriteTo(Span<char> destination) {
            int position = 0;
            bool haveSegment = false, inSegment = false;
            foreach (char character in _name) {
                if (InvalidCharacters.AsSpan().IndexOf(character) >= 0) {
                    inSegment = false;
                    continue;
                }
                if (!inSegment && haveSegment) destination[position++] = '_';
                destination[position++] = character;
                haveSegment = inSegment = true;
            }
            _extension.CopyTo(destination[position..]);
        }
    }
}
