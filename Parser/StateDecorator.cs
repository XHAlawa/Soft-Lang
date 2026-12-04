namespace Soft.Compiler.Parser;




public class StateDecorator
{
    public string PropertyName { get; set; } = "";
    public bool Persist { get; set; } = false;
    public string? InitialValue { get; set; }
    public int Line { get; set; }
}
