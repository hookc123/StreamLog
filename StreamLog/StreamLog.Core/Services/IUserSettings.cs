using StreamLog.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Services;

public interface IUserSettings
{
    Task<UserSettings> LoadAsync(CancellationToken ct);
    Task SaveAsync(UserSettings settings, CancellationToken ct);
}