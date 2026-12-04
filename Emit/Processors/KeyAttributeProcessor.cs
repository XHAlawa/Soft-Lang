using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;
using Soft.Compiler.Language;

namespace Soft.Compiler.Emit.Processors;





public class KeyAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        attribute.Name == SoftKeywords.Key;
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        var code = new StringBuilder();
        var keyValue = attribute.Value ?? "";
        
        
        code.AppendLine($"    {elemVar}.setAttribute('data-key', String({keyValue}));");
        code.AppendLine($"    {elemVar}.__key = {keyValue};");
        
        return code.ToString();
    }
}
