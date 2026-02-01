using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Data.Db;

public static class StreamLogDbPaths
{
    public static string GetDefaultDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "StreamLog");
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static string GetDefaultDbPath()
    {
        return Path.Combine(GetDefaultDirectory(), "streamlog.db");
    }
}