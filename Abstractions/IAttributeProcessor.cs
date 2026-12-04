using Soft.Compiler.Template;

namespace Soft.Compiler.Abstractions;




public interface IAttributeProcessor
{
    
    
    
    bool CanProcess(TemplateAttribute attribute);
    
    
    
    
    
    
    
    
    string Process(TemplateAttribute attribute, string elementVar, AttributeProcessingContext context);
}




public class AttributeProcessingContext
{
    public string ElementTag { get; set; } = "";
    public string ContainerVar { get; set; } = "";
    public List<string> GeneratedCode { get; set; } = new();
    public HashSet<string> LoopVariables { get; set; } = new();
    public List<TemplateAttribute> AllAttributes { get; set; } = new();
    public Semantics.PageSymbolTable? SymbolTable { get; set; }
}
