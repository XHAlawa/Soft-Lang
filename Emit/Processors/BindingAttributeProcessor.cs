using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Processors;

public class BindingAttributeProcessor : IAttributeProcessor
{
    public bool CanProcess(TemplateAttribute attribute) => 
        attribute.IsBinding && attribute.BindingKind == TemplateBindingKind.TwoWay;
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        var code = new StringBuilder();
        
        
        code.AppendLine($"    {elemVar}.setAttribute('data-focus-id', '{elemVar}');");
        
        
        
        var expression = attribute.BindingExpression ?? attribute.Value ?? "";
        var modifiers = new List<string>();
        
        
        if (expression.Contains("."))
        {
            var parts = expression.Split('.');
            expression = parts[0];
            modifiers.AddRange(parts.Skip(1));
        }
        
        
        var bindTarget = "value";
        var inputType = context.AllAttributes.FirstOrDefault(a => a.Name == "type")?.Value?.ToLower();
        if (inputType == "checkbox" || inputType == "radio")
        {
            bindTarget = "checked";
        }
        
        
        var prefixedExpr = ExpressionHelper.AddThisPrefix(expression, context.LoopVariables);
        
        
        var isLiteral = expression == "true" || expression == "false" || expression == "null" ||
                        expression == "undefined" || 
                        (expression.StartsWith("'") && expression.EndsWith("'")) ||
                        (expression.StartsWith("\"") && expression.EndsWith("\"")) ||
                        double.TryParse(expression, out _);
        
        
        if (bindTarget == "value")
        {
            code.AppendLine($"    {elemVar}.value = String({prefixedExpr} ?? '');");
        }
        else if (bindTarget == "checked")
        {
            code.AppendLine($"    {elemVar}.checked = Boolean({prefixedExpr});");
        }
        
        
        if (isLiteral)
        {
            return code.ToString();
        }
        
        
        var eventName = bindTarget == "checked" ? "change" : "input";
        if (context.ElementTag.ToLower() == "select")
        {
            eventName = "change";
        }
        else if (modifiers.Contains("lazy"))
        {
            eventName = "change";
        }
        
        
        var explicitEventAttr = context.AllAttributes.FirstOrDefault(a => 
            a.IsBinding && 
            a.BindingKind == TemplateBindingKind.Event &&
            (a.Name == eventName || a.Name.StartsWith($"{eventName}.")));
        
        
        var debounceMs = 0;
        foreach (var modifier in modifiers)
        {
            if (modifier.StartsWith("debounce:"))
            {
                int.TryParse(modifier.Substring(9), out debounceMs);
            }
            else if (modifier == "debounce")
            {
                debounceMs = 300; 
            }
        }
        
        if (debounceMs > 0)
        {
            
            code.AppendLine($"    let {elemVar}_debounceTimer: any;");
            code.AppendLine($"    {elemVar}.addEventListener('{eventName}', (e: Event) => {{");
            code.AppendLine($"        clearTimeout({elemVar}_debounceTimer);");
            code.AppendLine($"        {elemVar}_debounceTimer = setTimeout(() => {{");
        }
        else
        {
            code.AppendLine($"    {elemVar}.addEventListener('{eventName}', (e: Event) => {{");
        }
        
        var indent = debounceMs > 0 ? "            " : "        ";
        
        if (bindTarget == "value")
        {
            var value = "(e.target as HTMLInputElement).value";
            
            
            if (inputType == "number")
            {
                value = $"Number({value})";
            }
            
            foreach (var modifier in modifiers)
            {
                if (modifier == "trim")
                    value = $"{value}.trim()";
                else if (modifier == "number")
                    value = $"Number({value})";
            }
            
            code.AppendLine($"{indent}{prefixedExpr} = {value};");
        }
        else if (bindTarget == "checked")
        {
            code.AppendLine($"{indent}{prefixedExpr} = (e.target as HTMLInputElement).checked;");
        }
        
        
        if (explicitEventAttr != null)
        {
            var handler = explicitEventAttr.BindingExpression ?? explicitEventAttr.Value ?? "";
            if (!string.IsNullOrEmpty(handler))
            {
                
                if (!ExpressionHelper.IsValidEventHandler(handler))
                {
                    throw new InvalidOperationException(
                        $"Invalid event handler expression: '{handler}'. Event handlers must be valid method calls.");
                }
                code.AppendLine($"{indent}this.{handler};");
            }
        }
        
        code.AppendLine($"{indent}this.__scheduleRender();");
        
        if (debounceMs > 0)
        {
            code.AppendLine($"        }}, {debounceMs});");
        }
        
        code.AppendLine($"    }});");
        
        
        if (debounceMs > 0)
        {
            code.AppendLine($"    this.__cleanup.push(() => clearTimeout({elemVar}_debounceTimer));");
        }
        
        return code.ToString();
    }
    
}
