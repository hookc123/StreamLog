using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public class Credits
{
    public IReadOnlyList<CastMember> Cast { get; set; } = new List<CastMember>();
}