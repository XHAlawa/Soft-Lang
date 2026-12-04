using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Generators;

public class InterpolationGenerator : INodeGenerator
{
    public bool CanGenerate(TemplateNode node) => node is TemplateInterpolation || node is TemplateText;
    
    public string Generate(TemplateNode node, CodeGenerationContext context)
    {
        return node switch
        {
            TemplateInterpolation interp => GenerateInterpolation(interp, context),
            TemplateText text => GenerateText(text, context),
            _ => ""
        };
    }
    
    private string GenerateInterpolation(TemplateInterpolation interp, CodeGenerationContext context)
    {
        var code = new StringBuilder();
        
        
        if (interp.Expression.Trim().StartsWith("@Navigate"))
        {
            
            
            var navCode = TransformNavigateCommand(interp.Expression.Trim(), context);
            code.Append(navCode);
            return code.ToString();
        }
        
        var textVar = context.NextVar();
        var textIndex = int.Parse(textVar.Replace("el", "")) - 1;
        var expr = ExpressionHelper.AddThisPrefix(interp.Expression, context.LoopVariables);
        
        
        code.AppendLine($"{context.Indent()}let {textVar}: Text;");
        code.AppendLine($"{context.Indent()}if (isFirstRender) {{");
        code.AppendLine($"{context.Indent()}    {textVar} = document.createTextNode(String({expr}));");
        code.AppendLine($"{context.Indent()}    {context.ParentVar}.appendChild({textVar});");
        code.AppendLine($"{context.Indent()}}} else {{");
        code.AppendLine($"{context.Indent()}    {textVar} = {context.ParentVar}.childNodes[{textIndex}] as Text;");
        code.AppendLine($"{context.Indent()}    if ({textVar} && {textVar}.nodeType === 3) {{");
        code.AppendLine($"{context.Indent()}        {textVar}.textContent = String({expr});");
        code.AppendLine($"{context.Indent()}    }}");
        code.AppendLine($"{context.Indent()}}}");
        
        return code.ToString();
    }
    
    private string GenerateText(TemplateText text, CodeGenerationContext context)
    {
        if (string.IsNullOrWhiteSpace(text.Content)) return "";
        
        var code = new StringBuilder();
        var textVar = context.NextVar();
        var escaped = ExpressionHelper.EscapeString(text.Content);
        
        
        code.AppendLine($"{context.Indent()}const {textVar} = document.createTextNode('{escaped}');");
        code.AppendLine($"{context.Indent()}if (isFirstRender) {{");
        code.AppendLine($"{context.Indent()}    {context.ParentVar}.appendChild({textVar});");
        code.AppendLine($"{context.Indent()}}}");
        
        return code.ToString();
    }
    
    private string TransformNavigateCommand(string expression, CodeGenerationContext context)
    {
        
        var match = System.Text.RegularExpressions.Regex.Match(expression, @"@Navigate\s*\(([^)]+)\)");
        if (!match.Success)
            return "";
        
        var args = match.Groups[1].Value;
        var parts = ExpressionHelper.SplitArguments(args);
        
        if (parts.Count == 0)
            return "";
        
        var componentName = parts[0].Trim();
        var routeParams = parts.Count > 1 ? parts[1].Trim() : "{}";
        var queryParams = parts.Count > 2 ? parts[2].Trim() : "{}";
        var stateParams = parts.Count > 3 ? parts[3].Trim() : "{}";
        
        
        string canonicalRoute = componentName;
        if (context.SymbolTable != null)
        {
            var symbol = context.SymbolTable.Resolve(componentName);
            if (symbol != null)
            {
                canonicalRoute = symbol.CanonicalRoute;
            }
        }
        
        
        routeParams = ExpressionHelper.AddThisPrefix(routeParams, context.LoopVariables);
        queryParams = ExpressionHelper.AddThisPrefix(queryParams, context.LoopVariables);
        stateParams = ExpressionHelper.AddThisPrefix(stateParams, context.LoopVariables);
        
        
        var code = new StringBuilder();
        code.AppendLine($"{context.Indent()}__router.navigate('{canonicalRoute}', {routeParams}, {queryParams}, {stateParams});");
        
        return code.ToString();
    }
    
}
