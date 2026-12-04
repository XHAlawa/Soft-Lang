using System.Text;
using System.Text.RegularExpressions;

namespace Soft.Compiler.Emit;





public class WatchCodeGenerator
{
    public string ProcessWatchDecorators(string code)
    {
        
        if (!code.Contains("@Watch"))
            return code;
        
        var result = new StringBuilder();
        var lines = code.Split('\n');
        var watchers = new List<WatcherInfo>();
        
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            
            
            if (line.Trim().StartsWith("@Watch"))
            {
                var watchInfo = ParseWatchDecorator(line);
                
                
                if (i + 1 < lines.Length)
                {
                    var methodLine = lines[i + 1];
                    var match = Regex.Match(methodLine, @"(\w+)\s*\(");
                    
                    if (match.Success)
                    {
                        watchInfo.MethodName = match.Groups[1].Value;
                        watchers.Add(watchInfo);
                        
                        
                        i++; 
                        result.AppendLine(lines[i]);
                        continue;
                    }
                }
            }
            
            result.AppendLine(line);
        }
        
        
        if (watchers.Any())
        {
            result = AddWatcherRegistration(result.ToString(), watchers);
        }
        
        return result.ToString();
    }
    
    private WatcherInfo ParseWatchDecorator(string line)
    {
        var info = new WatcherInfo();
        
        
        var singleMatch = Regex.Match(line, @"@Watch\s*\(\s*['""]([^'""]+)['""]");
        if (singleMatch.Success)
        {
            info.Properties.Add(singleMatch.Groups[1].Value);
        }
        else
        {
            
            var arrayMatch = Regex.Match(line, @"@Watch\s*\(\s*\[([^\]]+)\]");
            if (arrayMatch.Success)
            {
                var propsStr = arrayMatch.Groups[1].Value;
                var props = propsStr.Split(',')
                    .Select(p => p.Trim().Trim('\'', '"'))
                    .Where(p => !string.IsNullOrEmpty(p));
                info.Properties.AddRange(props);
            }
        }
        
        
        
        if (line.Contains("deep"))
        {
            info.Deep = true;
        }
        if (line.Contains("immediate"))
        {
            info.Immediate = true;
        }
        
        return info;
    }
    
    private StringBuilder AddWatcherRegistration(string code, List<WatcherInfo> watchers)
    {
        var result = new StringBuilder();
        var lines = code.Split('\n');
        var constructorFound = false;
        
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            result.AppendLine(line);
            
            
            if (!constructorFound && line.Trim().StartsWith("constructor("))
            {
                constructorFound = true;
                
                
                while (i < lines.Length && !lines[i].Contains("{"))
                {
                    i++;
                    result.AppendLine(lines[i]);
                }
                
                
                result.AppendLine("        // Register property watchers");
                foreach (var watcher in watchers)
                {
                    var propsArray = string.Join(", ", watcher.Properties.Select(p => $"'{p}'"));
                    var options = new List<string>();
                    
                    if (watcher.Deep) options.Add("deep: true");
                    if (watcher.Immediate) options.Add("immediate: true");
                    
                    
                    var optionsStr = options.Any() ? $", {{ {string.Join(", ", options)} }}" : "";
                    
                    if (watcher.Properties.Count == 1)
                    {
                        result.AppendLine($"        // Watch '{watcher.Properties[0]}' - Use Core Proxy for automatic notifications");
                        result.AppendLine($"        // TODO: Implement watch using Core Proxy dependency tracking");
                    }
                    else
                    {
                        result.AppendLine($"        // Watch [{propsArray}] - Use Core Proxy for automatic notifications");
                        result.AppendLine($"        // TODO: Implement watch using Core Proxy dependency tracking");
                    }
                }
                result.AppendLine();
            }
        }
        
        return result;
    }
    
    private class WatcherInfo
    {
        public List<string> Properties { get; set; } = new();
        public string MethodName { get; set; } = "";
        public bool Deep { get; set; }
        public bool Immediate { get; set; }
    }
}
