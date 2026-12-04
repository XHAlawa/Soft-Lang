using System.Text;
using System.Text.RegularExpressions;

namespace Soft.Compiler.Emit;






public static class ExpressionHelper
{
    private static readonly Regex SimpleIdentifierPattern =
        new(@"^[a-zA-Z_][a-zA-Z0-9_]*$", RegexOptions.Compiled);

    private static readonly Regex IdentifierPattern =
        new(@"\b([a-zA-Z_][a-zA-Z0-9_]*)\b", RegexOptions.Compiled);

    private static readonly Regex ArrowParameterListPattern =
        new(@"\(([^)]+?)\)\s*=>", RegexOptions.Compiled);

    private static readonly Regex SingleArrowParameterPattern =
        new(@"(?<![)\w])\b([a-zA-Z_][a-zA-Z0-9_]*)\s*=>", RegexOptions.Compiled);

    private static readonly Regex HandlerExpressionPattern =
        new(@"^[@a-zA-Z0-9_$.\(\)\[\]\{\}+\-*/%=<>!&|?:,\s'""]+$", RegexOptions.Compiled);

    private static readonly HashSet<string> ReservedIdentifiers = new(StringComparer.Ordinal)
    {
        "true", "false", "null", "undefined", "this", "new",
        "typeof", "void", "delete", "in", "of", "return"
    };

    private static readonly string[] DangerousHandlerPatterns =
    {
        "';",           
        "\";",          
        "//",           
        "/*",           
        "*/",           
        "<script",      
        "javascript:",  
        "eval(",        
        "Function(",    
        "setTimeout(",  
        "setInterval(", 
    };

    
    
    
    
    
    public static string AddThisPrefix(string expression, ISet<string>? loopVariables = null)
    {
        expression = expression.Trim();
        loopVariables ??= new HashSet<string>();

        if (expression.StartsWith("this.") || expression.StartsWith("!this."))
            return expression;

        if (expression.StartsWith("!"))
        {
            var rest = expression.Substring(1).Trim();
            return rest.StartsWith("this.") ? expression : "!this." + rest;
        }

        
        if (SimpleIdentifierPattern.IsMatch(expression))
        {
            return loopVariables.Contains(expression) || ReservedIdentifiers.Contains(expression)
                ? expression
                : "this." + expression;
        }

        var arrowFunctionParams = CollectArrowParameters(expression);

        return IdentifierPattern.Replace(expression, match =>
        {
            var identifier = match.Value;
            var startIndex = match.Index;

            if (loopVariables.Contains(identifier) ||
                arrowFunctionParams.Contains(identifier) ||
                ReservedIdentifiers.Contains(identifier))
            {
                return identifier;
            }

            if (startIndex > 0 && expression[startIndex - 1] == '.')
                return identifier;

            if (startIndex >= 5 && expression.Substring(startIndex - 5, 5) == "this.")
                return identifier;

            if (IsInsideStringLiteral(expression, startIndex))
                return identifier;

            return "this." + identifier;
        });
    }

    private static HashSet<string> CollectArrowParameters(string expression)
    {
        var parameters = new HashSet<string>();

        foreach (Match arrowMatch in ArrowParameterListPattern.Matches(expression))
        {
            foreach (var part in arrowMatch.Groups[1].Value.Split(','))
            {
                var trimmed = part.Trim();
                var colonIndex = trimmed.IndexOf(':');
                if (colonIndex > 0)
                    trimmed = trimmed.Substring(0, colonIndex).Trim();

                if (!string.IsNullOrEmpty(trimmed) && char.IsLetter(trimmed[0]))
                    parameters.Add(trimmed);
            }
        }

        foreach (Match singleMatch in SingleArrowParameterPattern.Matches(expression))
        {
            parameters.Add(singleMatch.Groups[1].Value);
        }

        return parameters;
    }

    private static bool IsInsideStringLiteral(string expression, int position)
    {
        int singleQuotes = 0, doubleQuotes = 0;
        bool escaped = false;

        for (int i = 0; i < position; i++)
        {
            char c = expression[i];
            if (c == '\\' && !escaped)
            {
                escaped = true;
                continue;
            }

            if (!escaped)
            {
                if (c == '\'') singleQuotes++;
                if (c == '"') doubleQuotes++;
            }

            escaped = false;
        }

        return singleQuotes % 2 == 1 || doubleQuotes % 2 == 1;
    }

    
    
    
    
    public static bool IsValidEventHandler(string handler)
    {
        if (string.IsNullOrWhiteSpace(handler))
            return false;

        foreach (var pattern in DangerousHandlerPatterns)
        {
            if (handler.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return HandlerExpressionPattern.IsMatch(handler);
    }

    
    public static List<string> SplitArguments(string args)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var depth = 0;

        foreach (var c in args)
        {
            if (c == ',' && depth == 0)
            {
                result.Add(current.ToString());
                current.Clear();
                continue;
            }

            if (c == '(' || c == '{' || c == '[') depth++;
            if (c == ')' || c == '}' || c == ']') depth--;
            current.Append(c);
        }

        if (current.Length > 0)
            result.Add(current.ToString());

        return result;
    }

    
    public static string EscapeString(string value)
    {
        return value.Replace("\\", "\\\\")
                    .Replace("'", "\\'")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");
    }
}
