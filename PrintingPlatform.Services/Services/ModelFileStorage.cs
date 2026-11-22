using System.Globalization;
using System.Text;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Services;

public sealed class ModelFileStorage(string root)
{
    public const int MaxFileBytes = 20 * 1024 * 1024;
    public const int MaxRequestBytes = MaxFileBytes + 512 * 1024;

    public async Task<ModelFile?> SaveStlAsync(string fileName, Stream source, CancellationToken cancellationToken)
    {
        var originalName = Path.GetFileName(fileName.Replace('\\', '/'));
        if (originalName.Length is 0 or > 200 || originalName.Any(char.IsControl) ||
            !string.Equals(Path.GetExtension(originalName), ".stl", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var storageKey = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(root);
        string path = GetPath(storageKey);
        bool created = false;
        bool saved = false;
        try
        {
            int size = 0;
            await using (var destination = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                created = true;
                var buffer = new byte[65536];
                int bytesRead;
                while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    size += bytesRead;
                    if (size > MaxFileBytes)
                    {
                        return null;
                    }

                    await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                }

                destination.Position = 0;
                if (!IsBinaryStl(destination))
                {
                    destination.Position = 0;
                    if (!IsAsciiStl(destination))
                    {
                        return null;
                    }
                }
            }

            saved = true;
            return new ModelFile { OriginalName = originalName, StorageKey = storageKey, SizeBytes = size };
        }
        finally
        {
            if (created && !saved)
            {
                File.Delete(path);
            }
        }
    }

    public Stream? OpenRead(string storageKey)
    {
        if (!Guid.TryParseExact(storageKey, "N", out _))
        {
            return null;
        }

        try
        {
            return File.OpenRead(GetPath(storageKey));
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void RemoveNewFile(string storageKey) => File.Delete(GetPath(storageKey));

    private string GetPath(string storageKey) => Path.Combine(root, storageKey + ".stl");

    private static bool IsBinaryStl(Stream stream)
    {
        const int headerLength = 84;
        const int triangleLength = 50;
        if (stream.Length < headerLength + triangleLength)
        {
            return false;
        }

        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        stream.Position = 80;
        uint triangleCount = reader.ReadUInt32();
        if (triangleCount == 0 || headerLength + triangleLength * (long)triangleCount != stream.Length)
        {
            return false;
        }

        for (uint triangle = 0; triangle < triangleCount; triangle++)
        {
            for (int component = 0; component < 12; component++)
            {
                if (!float.IsFinite(reader.ReadSingle()))
                {
                    return false;
                }
            }

            reader.ReadUInt16();
        }

        return true;
    }

    private static bool IsAsciiStl(Stream stream)
    {
        try
        {
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), leaveOpen: true);
            if (!IsSolidLine(reader.ReadLine(), "solid"))
            {
                return false;
            }

            bool hasFacet = false;
            string? line;
            while ((line = NextLine(reader)) is not null && !IsSolidLine(line, "endsolid"))
            {
                if (!IsVector(line, "facet", "normal") || !IsLine(NextLine(reader), "outer loop") ||
                    !IsVector(NextLine(reader), "vertex") || !IsVector(NextLine(reader), "vertex") ||
                    !IsVector(NextLine(reader), "vertex") || !IsLine(NextLine(reader), "endloop") ||
                    !IsLine(NextLine(reader), "endfacet"))
                {
                    return false;
                }

                hasFacet = true;
            }

            return hasFacet && line is not null && NextLine(reader) is null;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static string? NextLine(StreamReader reader)
    {
        string? line;
        do
        {
            line = reader.ReadLine()?.Trim();
        } while (line == string.Empty);

        return line;
    }

    private static bool IsSolidLine(string? line, string keyword)
    {
        string? trimmed = line?.Trim();
        return trimmed is { Length: <= 1024 } && (trimmed == keyword || trimmed.StartsWith(keyword + " ", StringComparison.Ordinal) ||
            trimmed.StartsWith(keyword + "\t", StringComparison.Ordinal));
    }

    private static bool IsLine(string? line, string expected) =>
        line is { Length: <= 1024 } && string.Join(' ', SplitWords(line)) == expected;

    private static bool IsVector(string? line, params string[] prefix)
    {
        if (line is null || line.Length > 1024)
        {
            return false;
        }

        var parts = SplitWords(line);
        return parts.Length == prefix.Length + 3 && parts.Take(prefix.Length).SequenceEqual(prefix) &&
            parts.Skip(prefix.Length).All(part =>
                float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                float.IsFinite(value));
    }

    private static string[] SplitWords(string line) =>
        line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
}
