using StreamLog.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace StreamLog.Core.Services;

public class JsonUserSettingsService : IUserSettings
{
    private readonly string _filePath;

    public JsonUserSettingsService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "StreamLog");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "settings.json");
    }

    public async Task<UserSettings> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(_filePath))
            return new UserSettings();

        await using var stream = File.OpenRead(_filePath);
        var settings = await JsonSerializer.DeserializeAsync<UserSettings>(stream, cancellationToken: ct);

        return settings ?? new UserSettings();
    }

    public async Task SaveAsync(UserSettings settings, CancellationToken ct)
    {
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, settings, cancellationToken: ct);
    }
}