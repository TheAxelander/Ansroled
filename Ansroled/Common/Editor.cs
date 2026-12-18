using System;
using System.Collections.Generic;
using System.Linq;
using Ansroled.Common.Extensions;

namespace Ansroled.Common;

public enum Editor
{
    [StringValue("all")]
    All,
    
    [StringValue("tasks")]
    Tasks,
    
    [StringValue("files")]
    Files,
    
    [StringValue("handlers")]
    Handlers,
    
    [StringValue("defaults")]
    Defaults,
    
    [StringValue("meta")]
    Meta,
    
    [StringValue("vars")]
    Vars,
    
    [StringValue("templates")]
    Templates
}

public static class RoleEditors
{
    /// <summary>
    /// All editors which represent a role sub-folder, so everything except <see cref="Editor.All"/>
    /// </summary>
    public static IReadOnlyList<Editor> Folders { get; } =
        Enum.GetValues<Editor>().Where(i => i != Editor.All).ToArray();
}
