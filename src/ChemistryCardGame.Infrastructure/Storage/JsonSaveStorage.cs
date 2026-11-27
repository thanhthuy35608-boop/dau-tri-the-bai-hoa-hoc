using System.Text.Json;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.Infrastructure.Storage;

public sealed class JsonSaveStorage : ISaveStorage
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _directory;

    public JsonSaveStorage(string? directory = null)
    {
        _directory = string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(AppContext.BaseDirectory, "saves")
            : directory;
        Directory.CreateDirectory(_directory);
    }

    public async Task SaveAsync(string saveKey, GameStateSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        var path = ResolveSafePath(saveKey);
        var json = JsonSerializer.Serialize(snapshot, JsonOpts);
        await File.WriteAllTextAsync(path, json, cancellationToken);
    }

    public async Task<GameStateSnapshotDto> LoadAsync(string saveKey, CancellationToken cancellationToken = default)
    {
        var path = ResolveSafePath(saveKey);
        if (!File.Exists(path))
            throw new SaveCorruptedException($"Không tìm thấy tệp lưu '{saveKey}'.");

        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken);
            var dto = JsonSerializer.Deserialize<GameStateSnapshotDto>(json, JsonOpts);
            if (dto is null)
                throw new SaveCorruptedException("Tệp lưu trận bị rỗng hoặc sai cấu trúc.");
            return dto;
        }
        catch (JsonException ex)
        {
            throw new SaveCorruptedException("Tệp lưu JSON bị hỏng cú pháp.", ex);
        }
    }

    public Task<bool> ExistsAsync(string saveKey, CancellationToken cancellationToken = default)
    {
        var path = ResolveSafePath(saveKey);
        return Task.FromResult(File.Exists(path));
    }

    private string ResolveSafePath(string saveKey)
    {
        if (string.IsNullOrWhiteSpace(saveKey))
            throw new SaveCorruptedException("Tên tệp lưu không hợp lệ.");

        var cleanName = Path.GetFileNameWithoutExtension(saveKey.Trim());
        if (string.IsNullOrWhiteSpace(cleanName) || cleanName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new SaveCorruptedException("Tên khóa lưu chứa ký tự không hợp lệ.");

        return Path.Combine(_directory, $"{cleanName}.json");
    }
}
