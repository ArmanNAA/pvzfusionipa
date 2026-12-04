using System;

/// <summary>Validates the entire UTF-8-decoded JSON object before Unity maps it to a DTO.</summary>
internal struct JsonObjectSyntax
{
    private const int MaximumDepth = 64;
    private readonly string text;
    private int position;

    private JsonObjectSyntax(string text)
    {
        this.text = text ?? string.Empty;
        position = 0;
    }

    internal static bool IsValid(string json)
    {
        var reader = new JsonObjectSyntax(json);
        if (!reader.Take('{') || !reader.ReadContainer(true, 1)) return false;
        reader.SkipWhitespace();
        return reader.position == reader.text.Length;
    }

    private bool ReadContainer(bool isObject, int depth)
    {
        if (depth > MaximumDepth) return false;
        char close = isObject ? '}' : ']';
        if (Take(close)) return true;
        do
        {
            if (isObject && (!ReadString() || !Take(':'))) return false;
            if (!ReadValue(depth)) return false;
        } while (Take(','));
        return Take(close);
    }

    private bool ReadValue(int depth)
    {
        SkipWhitespace();
        if (position == text.Length) return false;
        switch (text[position])
        {
            case '{': position++; return ReadContainer(true, depth + 1);
            case '[': position++; return ReadContainer(false, depth + 1);
            case '"': return ReadString();
            case 't': return ReadLiteral("true");
            case 'f': return ReadLiteral("false");
            case 'n': return ReadLiteral("null");
            default: return ReadNumber();
        }
    }

    private bool ReadString()
    {
        if (!Take('"')) return false;
        while (position < text.Length)
        {
            char next = text[position++];
            if (next == '"') return true;
            if (next < ' ') return false;
            if (next != '\\') continue;
            if (position == text.Length) return false;
            char escape = text[position++];
            if (escape == 'u')
            {
                if (position + 4 > text.Length) return false;
                for (int index = 0; index < 4; index++)
                    if (!Uri.IsHexDigit(text[position++])) return false;
            }
            else if ("\"\\/bfnrt".IndexOf(escape) < 0) return false;
        }
        return false;
    }

    private bool ReadNumber()
    {
        if (Current('-')) position++;
        if (Current('0')) position++;
        else if (!ReadDigits()) return false;

        if (Current('.'))
        {
            position++;
            if (!ReadDigits()) return false;
        }
        if (Current('e') || Current('E'))
        {
            position++;
            if (Current('+') || Current('-')) position++;
            if (!ReadDigits()) return false;
        }
        return true;
    }

    private bool ReadDigits()
    {
        int start = position;
        while (position < text.Length && text[position] >= '0' && text[position] <= '9') position++;
        return position > start;
    }

    private bool ReadLiteral(string literal)
    {
        if (position + literal.Length > text.Length ||
            string.CompareOrdinal(text, position, literal, 0, literal.Length) != 0) return false;
        position += literal.Length;
        return true;
    }

    private bool Take(char expected)
    {
        SkipWhitespace();
        if (!Current(expected)) return false;
        position++;
        return true;
    }

    private bool Current(char expected) => position < text.Length && text[position] == expected;

    private void SkipWhitespace()
    {
        while (position < text.Length && " \t\n\r".IndexOf(text[position]) >= 0) position++;
    }
}
