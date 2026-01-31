using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public class CastMember
{
    public int PersonId { get; set; }
    public string Name { get; set; } = "";
    public string? Character { get; set; }
    public string? ProfileUrl { get; set; }
    public int Order { get; set; }
}