using System.Text;
using System.Text.RegularExpressions;

namespace Soft.Compiler.Emit;





public class ScopedStyleGenerator
{
    public string GenerateScopedStyles(string styles, string componentName, bool scoped)
    {
        if (!scoped || string.IsNullOrWhiteSpace(styles))
        {
            return styles;
        }
        
        var scopeId = GenerateScopeId(componentName);
        return ScopeStyles(styles, scopeId);
    }
    
    private string GenerateScopeId(string componentName)
    {
        
        var hash = Math.Abs(componentName.GetHashCode());
        return $"data-s-{hash:x}";
    }
    
    private string ScopeStyles(string styles, string scopeId)
    {
        var result = new StringBuilder();
        var lines = styles.Split('\n');
        
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            
            
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("/*") || trimmed.StartsWith("//"))
            {
                result.AppendLine(line);
                continue;
            }
            
            
            if (trimmed.Contains("{") && !trimmed.StartsWith("@"))
            {
                var scopedLine = ScopeSelector(line, scopeId);
                result.AppendLine(scopedLine);
            }
            else
            {
                result.AppendLine(line);
            }
        }
        
        return result.ToString();
    }
    
    private string ScopeSelector(string line, string scopeId)
    {
        
        var parts = line.Split('{');
        if (parts.Length < 2) return line;
        
        var selector = parts[0].Trim();
        var rest = string.Join("{", parts.Skip(1));
        
        
        var selectors = selector.Split(',')
            .Select(s => s.Trim())
            .Select(s => ScopeSingleSelector(s, scopeId));
        
        var scopedSelector = string.Join(", ", selectors);
        return $"{scopedSelector} {{ {rest}";
    }
    
    private string ScopeSingleSelector(string selector, string scopeId)
    {
        
        if (selector.StartsWith(":root") || 
            selector.StartsWith(":host") || 
            selector.StartsWith(":global"))
        {
            return selector;
        }
        
        
        
        
        
        
        
        var parts = selector.Split(' ');
        var lastPart = parts[parts.Length - 1];
        
        
        var scopedLast = $"{lastPart}[{scopeId}]";
        parts[parts.Length - 1] = scopedLast;
        
        return string.Join(" ", parts);
    }
    
    public string GenerateScopeAttribute(string componentName, bool scoped)
    {
        if (!scoped) return "";
        
        var scopeId = GenerateScopeId(componentName);
        return scopeId;
    }
}
