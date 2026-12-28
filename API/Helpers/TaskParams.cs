using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace API.Helpers;

public class TaskParams : ElementParams
{
    public Status TaskStatus { get; set; }
    /// <summary>Part of the name or of the name tag.</summary>
    public string? Search { get; set; }
    public string? Tag { get; set; }

    public enum Status
    {
        Default = 0,
        NotAttempted = 1,
        Attempted = 2,
        Solved = 3
    }
}