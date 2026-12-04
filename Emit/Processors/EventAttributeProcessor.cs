using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;
using Soft.Compiler.Language;

namespace Soft.Compiler.Emit.Processors;

public class EventAttributeProcessor : IAttributeProcessor
{
    
    private static readonly Dictionary<string, string> KeyGuards = new(StringComparer.Ordinal)
    {
        ["enter"] = "if (e.key !== 'Enter') return;",
        ["tab"] = "if (e.key !== 'Tab') return;",
        ["esc"] = "if (e.key !== 'Escape') return;",
        ["escape"] = "if (e.key !== 'Escape') return;",
        ["space"] = "if (e.key !== ' ') return;",
        ["up"] = "if (e.key !== 'ArrowUp') return;",
        ["down"] = "if (e.key !== 'ArrowDown') return;",
        ["left"] = "if (e.key !== 'ArrowLeft') return;",
        ["right"] = "if (e.key !== 'ArrowRight') return;",
        ["delete"] = "if (e.key !== 'Delete') return;",
        ["backspace"] = "if (e.key !== 'Backspace') return;",
        ["insert"] = "if (e.key !== 'Insert') return;",
        ["home"] = "if (e.key !== 'Home') return;",
        ["end"] = "if (e.key !== 'End') return;",
        ["pageup"] = "if (e.key !== 'PageUp') return;",
        ["pagedown"] = "if (e.key !== 'PageDown') return;",
        ["ctrl"] = "if (!e.ctrlKey) return;",
        ["shift"] = "if (!e.shiftKey) return;",
        ["alt"] = "if (!e.altKey) return;",
        ["meta"] = "if (!e.metaKey) return;"
    };

    
    private static readonly HashSet<string> KnownGlobals = new(StringComparer.Ordinal)
    {
        "console", "Math", "Date", "Number", "String", "Boolean", "Array", "Object",
        "JSON", "parseInt", "parseFloat", "isNaN", "setTimeout", "setInterval",
        "fetch", "alert", "confirm", "prompt"
    };

    
    private static readonly HashSet<string> NavigateLocals = new(StringComparer.Ordinal)
    {
        "__router", "navigate", "this", "e", "window", "document",
        "undefined", "null", "true", "false"
    };

    
    
    public bool CanProcess(TemplateAttribute attribute)
    {
        
        return attribute.IsBinding && attribute.BindingKind == TemplateBindingKind.Event;
    }
    
    public string Process(TemplateAttribute attribute, string elemVar, AttributeProcessingContext context)
    {
        var code = new StringBuilder();
        var name = attribute.Name; 
        var modifiers = new List<string>();
        
        
        if (name.Contains("."))
        {
            var parts = name.Split('.');
            name = parts[0];
            modifiers.AddRange(parts.Skip(1));
        }
        
        
        var eventName = SoftEventRegistry.NormalizeEventName(name);
        var handler = attribute.BindingExpression ?? attribute.Value ?? "";
        
        
        if (!SoftEventRegistry.IsValidEvent(eventName))
        {
            
            return "";
        }
        
        
        if (!SoftEventRegistry.IsValidModifierCombination(modifiers))
        {
            
            return "";
        }
        
        
        var hasBindForSameEvent = context.AllAttributes.Any(a => 
            a.IsBinding && 
            a.BindingKind == TemplateBindingKind.TwoWay &&
            ((context.ElementTag.ToLower() == "select" && eventName == "change") ||
             (eventName == "input" && a.BindingExpression == "value") ||
             (eventName == "change" && a.BindingExpression == "checked")));
        
        if (hasBindForSameEvent)
        {
            
            return "";
        }
        
        
        code.AppendLine($"    const handler_{elemVar}_{eventName} = (e: Event) => {{");
        
        
        foreach (var modifier in modifiers)
        {
            var normalizedModifier = modifier.ToLowerInvariant();

            if (KeyGuards.TryGetValue(normalizedModifier, out var guard))
            {
                code.AppendLine($"        {guard}");
            }
            else if (normalizedModifier == SoftEventRegistry.ModifierPrevent)
                code.AppendLine("        e.preventDefault();");
            else if (normalizedModifier == SoftEventRegistry.ModifierStop)
                code.AppendLine("        e.stopPropagation();");
            else if (normalizedModifier == SoftEventRegistry.ModifierSelf)
                code.AppendLine("        if (e.target !== e.currentTarget) return;");
            else if (normalizedModifier == "exact")
                code.AppendLine("        if (e.ctrlKey || e.shiftKey || e.altKey || e.metaKey) return;");
            
        }
        
        
        var transformedHandler = handler;
        var isNavigateCommand = handler.Contains("@Navigate");
        
        
        
        var isNavigationCall = handler.Contains("$navigate") || 
                                handler.Contains("navigate(") || 
                                handler.Contains("replace(");
        
        var isNavigationMethod = handler.Contains("goTo") || 
                                 handler.Contains("navigateTo") ||
                                 handler.Contains("redirectTo") ||
                                 handler.Contains("pushState") ||
                                 handler.Contains("replaceState");
        
        
        if (!ExpressionHelper.IsValidEventHandler(handler))
        {
            throw new InvalidOperationException(
                $"Security: Invalid event handler expression '{handler}'. Event handlers must be valid method calls or property assignments. " +
                $"Dangerous patterns like '; or eval() are not allowed.");
        }
        
        if (isNavigateCommand)
        {
            
            var navigateCode = TransformNavigateCommand(handler, context);
            transformedHandler = AddThisPrefixToNavigate(navigateCode);
        }
        else
        {
            
            transformedHandler = PrefixMethodCalls(transformedHandler);
            
            
            if (System.Text.RegularExpressions.Regex.IsMatch(transformedHandler.Trim(), @"^this\.[a-zA-Z_$][a-zA-Z0-9_$]*$"))
            {
                transformedHandler += "()";
            }
        }
        
        code.AppendLine($"        {transformedHandler};");
        
        
        
        
        if (!isNavigateCommand && !isNavigationCall && !isNavigationMethod)
        {
            code.AppendLine($"        this.__scheduleRender();");
        }
        
        code.AppendLine($"    }};");
        code.AppendLine();
        
        
        var options = new List<string>();
        if (modifiers.Any(m => m.ToLowerInvariant() == SoftEventRegistry.ModifierCapture)) 
            options.Add("capture: true");
        if (modifiers.Any(m => m.ToLowerInvariant() == SoftEventRegistry.ModifierPassive)) 
            options.Add("passive: true");
        if (modifiers.Any(m => m.ToLowerInvariant() == SoftEventRegistry.ModifierOnce)) 
            options.Add("once: true");
        
        if (options.Any())
        {
            code.AppendLine($"    {elemVar}.addEventListener('{eventName}', handler_{elemVar}_{eventName}, {{ {string.Join(", ", options)} }});");
        }
        else
        {
            code.AppendLine($"    {elemVar}.addEventListener('{eventName}', handler_{elemVar}_{eventName});");
        }
        
        
        code.AppendLine($"    this.__cleanup.push(() => {elemVar}.removeEventListener('{eventName}', handler_{elemVar}_{eventName}));");
        
        return code.ToString();
    }
    
    
    
    
    
    private static string PrefixMethodCalls(string expression)
    {
        
        if (expression.Contains("this.") || (expression.Contains("=") && !expression.Contains("==")))
            return expression;

        const string identifierPattern = @"\b([a-zA-Z_$][a-zA-Z0-9_$]*)\s*\(";
        var matches = System.Text.RegularExpressions.Regex.Matches(expression, identifierPattern);

        if (matches.Count == 0)
        {
            
            return System.Text.RegularExpressions.Regex.IsMatch(expression.Trim(), @"^[a-zA-Z_$][a-zA-Z0-9_$]*$")
                ? "this." + expression.Trim()
                : expression;
        }

        var sb = new StringBuilder(expression);
        var offset = 0;

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            var identifier = match.Groups[1].Value;
            if (KnownGlobals.Contains(identifier))
                continue;

            sb.Insert(match.Index + offset, "this.");
            offset += 5; 
        }

        return sb.ToString();
    }
    
    private string AddThisPrefixToNavigate(string navigateCode)
    {
        
        
        
        var result = new System.Text.StringBuilder();
        var inSingleQuote = false;
        var inDoubleQuote = false;
        var i = 0;
        
        while (i < navigateCode.Length)
        {
            var c = navigateCode[i];
            
            
            if (c == '\'' && (i == 0 || navigateCode[i - 1] != '\\'))
            {
                inSingleQuote = !inSingleQuote;
                result.Append(c);
                i++;
                continue;
            }
            if (c == '"' && (i == 0 || navigateCode[i - 1] != '\\'))
            {
                inDoubleQuote = !inDoubleQuote;
                result.Append(c);
                i++;
                continue;
            }
            
            
            if (inSingleQuote || inDoubleQuote)
            {
                result.Append(c);
                i++;
                continue;
            }
            
            
            if (char.IsLetter(c) || c == '_')
            {
                var identifierStart = i;
                var identifier = new System.Text.StringBuilder();
                identifier.Append(c);
                i++;
                
                while (i < navigateCode.Length && (char.IsLetterOrDigit(navigateCode[i]) || navigateCode[i] == '_'))
                {
                    identifier.Append(navigateCode[i]);
                    i++;
                }
                
                var identifierStr = identifier.ToString();
                
                
                var shouldPrefix = !KnownGlobals.Contains(identifierStr) && !NavigateLocals.Contains(identifierStr);
                
                
                if (i < navigateCode.Length && navigateCode[i] == '(')
                {
                    shouldPrefix = false;
                }
                
                
                var nextNonSpace = i;
                while (nextNonSpace < navigateCode.Length && char.IsWhiteSpace(navigateCode[nextNonSpace]))
                {
                    nextNonSpace++;
                }
                if (nextNonSpace < navigateCode.Length && navigateCode[nextNonSpace] == ':')
                {
                    shouldPrefix = false;
                }
                
                
                if (identifierStart >= 5 && navigateCode.Substring(identifierStart - 5, 5) == "this.")
                {
                    shouldPrefix = false;
                }
                
                if (shouldPrefix)
                {
                    result.Append("this.");
                }
                result.Append(identifierStr);
            }
            else
            {
                result.Append(c);
                i++;
            }
        }
        
        return result.ToString();
    }
    
    private string TransformNavigateCommand(string expression, AttributeProcessingContext context)
    {
        var match = System.Text.RegularExpressions.Regex.Match(expression, @"@Navigate\s*\(([^)]+)\)");
        if (!match.Success) return expression;
        
        var args = match.Groups[1].Value;
        var parts = ExpressionHelper.SplitArguments(args);
        
        if (parts.Count == 0) return expression;
        
        var firstArg = parts[0].Trim();
        var routeParams = parts.Count > 1 ? parts[1].Trim() : "{}";
        var queryParams = parts.Count > 2 ? parts[2].Trim() : "{}";
        var stateParams = parts.Count > 3 ? parts[3].Trim() : "{}";
        
        
        string routeExpression;
        var isStringLiteral = (firstArg.StartsWith("'") && firstArg.EndsWith("'") && !firstArg.Contains(" + ")) ||
                              (firstArg.StartsWith("\"") && firstArg.EndsWith("\"") && !firstArg.Contains(" + "));
        
        if (isStringLiteral)
        {
            
            var componentName = firstArg.Trim('\'', '"');
            string canonicalRoute = componentName;
            if (context.SymbolTable != null)
            {
                var symbol = context.SymbolTable.Resolve(componentName);
                if (symbol != null)
                {
                    canonicalRoute = symbol.CanonicalRoute;
                }
            }
            routeExpression = $"'{canonicalRoute}'";
        }
        else
        {
            
            routeExpression = firstArg;
        }
        
        return $"__router.navigate({routeExpression}, {routeParams}, {queryParams}, {stateParams})";
    }
    
}
