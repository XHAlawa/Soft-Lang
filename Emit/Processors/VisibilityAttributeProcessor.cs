using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;
using Soft.Compiler.Language;

namespace Soft.Compiler.Emit.Processors;

public class VisibilityAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        attribute.Name == SoftKeywords.Show || 
        attribute.Name == "show" ||
        attribute.Name == SoftKeywords.Disabled || 
        attribute.Name == "disabled" ||
        attribute.Name == SoftKeywords.Visible ||
        attribute.Name == "visible" ||
        (attribute.IsBinding && (attribute.BindingKind == TemplateBindingKind.Visible || 
                                  attribute.Name == "disabled" || 
                                  attribute.Name == "enabled"));
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        var expression = attribute.Value ?? "";
        var name = attribute.Name.TrimStart('@');
        
        
        expression = ExpressionHelper.AddThisPrefix(expression, context.LoopVariables);
        
        if (name == "show" || name == "visible" || name == "if")
        {
            return $"    {elemVar}.style.display = ({expression}) ? '' : 'none';\n";
        }
        else if (name == "disabled")
        {
            return $"    {elemVar}.disabled = {expression};\n";
        }
        else if (name == "enabled")
        {
            return $"    {elemVar}.disabled = !({expression});\n";
        }
        
        return "";
    }
    
}
