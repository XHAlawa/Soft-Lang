namespace Soft.Compiler.Parser;





public sealed class SoftFileUnit
{
    public string FilePath { get; set; } = "";
    public string? PageRoute { get; set; }
    public PageMetadata? PageMetadata { get; set; }
    public string? ClassName { get; set; }
    public string? TemplateContent { get; set; }
    public string? StyleContent { get; set; }
    public string? CodeContent { get; set; }
    public int CodeStartLine { get; set; }
    public int TemplateStartLine { get; set; }
    public int StyleStartLine { get; set; }
    public bool ScopedStyles { get; set; } = false;
    public bool IsService { get; set; } = false;
    public List<SoftDecorator> Decorators { get; set; } = new();
    public List<ComponentImport> ComponentImports { get; set; } = new();
    public List<ServiceDependency> ServiceDependencies { get; set; } = new();
}




public sealed class SoftDecorator
{
    public string Name { get; set; } = "";
    public string? Argument { get; set; }
    public int Line { get; set; }
}




public sealed class ComponentImport
{
    public string Path { get; set; } = "";
    public string? Alias { get; set; }
    public int Line { get; set; }
}




public sealed class PageMetadata
{
    public List<string> Routes { get; set; } = new();
    public string? Cache { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}




public sealed class ServiceDependency
{
    public string ParameterName { get; set; } = "";
    public string ServiceType { get; set; } = "";
    public bool IsOptional { get; set; } = false;
}
