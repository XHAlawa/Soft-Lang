using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Processors;

public class StyleAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        (attribute.IsBinding && attribute.BindingKind == TemplateBindingKind.Style) ||
        (attribute.IsBinding && attribute.Name == "style");
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        
        if (attribute.BindingKind == TemplateBindingKind.Style)
        {
            
            var styleProp = attribute.BindingExpression; 
            var expression = attribute.Value ?? "";
            
            
            styleProp = ConvertToCamelCase(styleProp);
            
            
            expression = ExpressionHelper.AddThisPrefix(expression, context.LoopVariables);
            
            return $"    {elemVar}.style.{styleProp} = String({expression});\n";
        }
        else
        {
            
            var expression = attribute.BindingExpression ?? attribute.Value ?? "";
            expression = ExpressionHelper.AddThisPrefix(expression, context.LoopVariables);
            
            return $"    {elemVar}.setAttribute('style', String({expression}));\n";
        }
    }
    
    private string ConvertToCamelCase(string kebabCase)
    {
        var parts = kebabCase.Split('-');
        if (parts.Length == 1) return kebabCase;
        
        var result = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            if (parts[i].Length > 0)
            {
                result += char.ToUpper(parts[i][0]) + parts[i].Substring(1);
            }
        }
        return result;
    }
}
