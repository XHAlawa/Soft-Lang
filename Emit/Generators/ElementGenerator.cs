using System.Text;
using Soft.Compiler.Template;
using Soft.Compiler.Abstractions;

namespace Soft.Compiler.Emit.Generators;

public class ElementGenerator : INodeGenerator
{
    private readonly List<IAttributeProcessor> _processors;
    
    public ElementGenerator(List<IAttributeProcessor> processors)
    {
        _processors = processors;
    }
    
    public bool CanGenerate(TemplateNode node) => node is TemplateElement;
    
    public string Generate(TemplateNode node, CodeGenerationContext context)
    {
        var element = (TemplateElement)node;
        var code = new StringBuilder();
        var elemVar = context.NextVar();
        var elemIndex = int.Parse(elemVar.Replace("el", "")) - 1; 
        
        
        var elementType = GetHtmlElementType(element.TagName);
        code.AppendLine($"{context.Indent()}const {elemVar} = document.createElement('{element.TagName}') as {elementType};");
        
        
        foreach (var attr in element.Attributes)
        {
            var processed = false;
            foreach (var processor in _processors)
            {
                if (processor.CanProcess(attr))
                {
                    var attrContext = new AttributeProcessingContext
                    {
                        ElementTag = element.TagName,
                        ContainerVar = context.ParentVar,
                        SymbolTable = context.SymbolTable,
                        LoopVariables = context.LoopVariables,
                        AllAttributes = element.Attributes.ToList()
                    };
                    var attrCode = processor.Process(attr, elemVar, attrContext);
                    if (!string.IsNullOrEmpty(attrCode))
                    {
                        code.Append(attrCode);
                    }
                    processed = true;
                    break;
                }
            }
            
            
            if (!processed && !string.IsNullOrEmpty(attr.Value))
            {
                
                
                if (attr.Name.StartsWith("@") && attr.Value.StartsWith("@"))
                {
                    var expression = attr.Value.Substring(1);
                    
                    if (!expression.Contains("."))
                    {
                        var firstPart = expression.Split('(', ' ', '?', '!', '[')[0];
                        if (!context.LoopVariables.Contains(firstPart))
                        {
                            expression = "this." + expression;
                        }
                    }
                    else if (!expression.StartsWith("this."))
                    {
                        var firstPart = expression.Split('.')[0];
                        if (!context.LoopVariables.Contains(firstPart))
                        {
                            expression = "this." + expression;
                        }
                    }
                    code.AppendLine($"{context.Indent()}{elemVar}.setAttribute('{attr.Name}', String({expression}));");
                }
                else
                {
                    code.AppendLine($"{context.Indent()}{elemVar}.setAttribute('{attr.Name}', '{ExpressionHelper.EscapeString(attr.Value)}');");
                }
            }
        }
        
        
        code.AppendLine($"{context.Indent()}{context.ParentVar}.appendChild({elemVar});");
        
        return code.ToString();
    }
    
    private string GetHtmlElementType(string tagName)
    {
        return tagName.ToLower() switch
        {
            "input" => "HTMLInputElement",
            "textarea" => "HTMLTextAreaElement",
            "select" => "HTMLSelectElement",
            "button" => "HTMLButtonElement",
            "form" => "HTMLFormElement",
            "a" => "HTMLAnchorElement",
            "img" => "HTMLImageElement",
            "div" => "HTMLDivElement",
            "span" => "HTMLSpanElement",
            "p" => "HTMLParagraphElement",
            "h1" or "h2" or "h3" or "h4" or "h5" or "h6" => "HTMLHeadingElement",
            "ul" or "ol" => "HTMLUListElement",
            "li" => "HTMLLIElement",
            "table" => "HTMLTableElement",
            "tr" => "HTMLTableRowElement",
            "td" or "th" => "HTMLTableCellElement",
            "canvas" => "HTMLCanvasElement",
            "video" => "HTMLVideoElement",
            "audio" => "HTMLAudioElement",
            _ => "HTMLElement"
        };
    }
}
