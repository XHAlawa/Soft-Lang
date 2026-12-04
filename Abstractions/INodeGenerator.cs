using Soft.Compiler.Template;

namespace Soft.Compiler.Abstractions;


public interface INodeGenerator
{

    bool CanGenerate(TemplateNode node);
    

    string Generate(TemplateNode node, CodeGenerationContext context);
}

public class CodeGenerationContext
{
    public string ParentVar { get; set; } = "";
    public string ClassName { get; set; } = "";
    public int IndentLevel { get; set; } = 0;
    public HashSet<string> LoopVariables { get; set; } = new();
    public Semantics.PageSymbolTable? SymbolTable { get; set; }
    
    public List<ComponentInstanceMetadata> ComponentInstances { get; set; } = new();
    public string? ConditionalContext { get; set; }  
    public string? LoopContext { get; set; }  
    

    private sealed class VarCounter
    {
        public int Value;
    }

    private readonly VarCounter _vars;

    public CodeGenerationContext() : this(new VarCounter()) { }

    private CodeGenerationContext(VarCounter vars) => _vars = vars;

    public string NextVar() => $"el{_vars.Value++}";
    
    public string Indent() => new string(' ', IndentLevel * 4);
    
    public void ResetVarCounter() => _vars.Value = 0;

    public CodeGenerationContext Child(string? parentVar = null, int indentDelta = 0, HashSet<string>? loopVariables = null) => new(_vars)
    {
        ParentVar = parentVar ?? ParentVar,
        ClassName = ClassName,
        IndentLevel = IndentLevel + indentDelta,
        LoopVariables = loopVariables ?? LoopVariables,
        SymbolTable = SymbolTable,
        ConditionalContext = ConditionalContext,
        LoopContext = LoopContext,
        ComponentInstances = ComponentInstances
    };
}

public class ComponentInstanceMetadata
{
    public string InstanceVar { get; set; } = "";
    public string ComponentType { get; set; } = "";
    public string? ConditionalContext { get; set; }
    public string? LoopContext { get; set; }
}
