using Soft.Compiler.Template;
using Soft.Compiler.Diagnostics;

namespace Soft.Compiler.Abstractions;




public interface ITemplateParser
{
    
    
    
    
    
    
    TemplateRoot Parse(string source, string filePath);
}
