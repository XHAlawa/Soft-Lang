using System.Text;

namespace Soft.Compiler.Emit;





public class PropertyCodeGenerator
{
    public string ProcessPropertyDecorators(string code)
    {
        
        if (!code.Contains("@property"))
            return code;
        
        var result = new StringBuilder();
        var lines = code.Split('\n');
        
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            
            
            if (line.Trim().StartsWith("@property"))
            {
                
                
                continue;
            }
            
            result.AppendLine(line);
        }
        
        return result.ToString();
    }
}
