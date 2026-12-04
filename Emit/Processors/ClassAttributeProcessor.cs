using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Processors;

public class ClassAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        (attribute.IsBinding && attribute.BindingKind == TemplateBindingKind.Class) ||
        (attribute.IsBinding && attribute.Name == "class");
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        
        if (attribute.BindingKind == TemplateBindingKind.Class)
        {
            
            var className = attribute.BindingExpression; 
            var condition = attribute.Value ?? "true";
            
            
            condition = ExpressionHelper.AddThisPrefix(condition, context.LoopVariables);
            
            return $"    if ({condition}) {elemVar}.classList.add('{className}');\n";
        }
        else
        {
            
            var expression = attribute.BindingExpression ?? attribute.Value ?? "";
            expression = ExpressionHelper.AddThisPrefix(expression, context.LoopVariables);
            
            return $"    {elemVar}.className = String({expression});\n";
        }
    }
    
}
