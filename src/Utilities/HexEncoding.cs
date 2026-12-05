namespace ISpy.Utilities;

internal static class HexEncoding {
    public static string Encode(ReadOnlySpan<byte> bytes) {
#if NETSTANDARD2_0
        const string digits = "0123456789abcdef";
        Span<char> characters = bytes.Length <= 128 ? stackalloc char[bytes.Length * 2] : new char[bytes.Length * 2];
        for (int index = 0; index < bytes.Length; index++) {
            characters[index * 2] = digits[bytes[index] >> 4];
            characters[index * 2 + 1] = digits[bytes[index] & 15];
        }
        return characters.ToString();
#else
        return Convert.ToHexStringLower(bytes);
#endif
    }
}
