namespace Soft.Compiler.Parser;





public interface IParser
{
    SoftFileUnit Parse(string source, string filePath);
}
