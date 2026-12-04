using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Processors;





public class FormsAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        attribute.Name.StartsWith("@") && 
        attribute.Name.Contains(".") &&
        !attribute.IsBinding &&
        !IsEventAttribute(attribute);

    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        var code = new StringBuilder();
        
        
        var formField = attribute.Name.Substring(1); 
        var parts = formField.Split('.');
        
        if (parts.Length != 2)
        {
            
            return "";
        }
        
        var formName = parts[0];
        var fieldName = parts[1];
        
        
        var prefixedForm = ExpressionHelper.AddThisPrefix(formName, context.LoopVariables);
        
        
        code.AppendLine($"    import {{ bind }} from './Runtime/forms';");
        code.AppendLine($"    bind({elemVar}, {prefixedForm}, '{fieldName}');");
        
        return code.ToString();
    }
    
    private bool IsEventAttribute(TemplateAttribute attribute)
    {
        
        return attribute.IsBinding && attribute.BindingKind == TemplateBindingKind.Event;
    }
    
}
