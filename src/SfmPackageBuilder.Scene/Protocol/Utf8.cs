namespace SfmPackageBuilder.Scene.Protocol;

internal static class Utf8
{
    /// <summary>Removes a character cut in half by a length limit. Other bytes are left as they are.</summary>
    public static ReadOnlySpan<byte> WithoutPartialEnd(ReadOnlySpan<byte> text)
    {
        for (var back = 1; back <= Math.Min(3, text.Length); back++)
        {
            var value = text[^back];
            if (value is >= 0x80 and < 0xC0)
            {
                continue; // continuation byte: look for its lead
            }

            var needed = value switch { >= 0xF0 and < 0xF8 => 4, >= 0xE0 and < 0xF0 => 3, >= 0xC0 and < 0xE0 => 2, _ => 1 };
            return needed > back ? text[..^back] : text;
        }

        return text;
    }
}
