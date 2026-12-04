using Soft.Compiler.Template;

namespace Soft.Compiler.Template.Analysis;





public class StaticContentAnalyzer
{
    public bool IsStatic(TemplateNode node)
    {
        return node switch
        {
            TemplateElement element => IsStaticElement(element),
            TemplateText text => !text.Content.Contains("{") && !text.Content.Contains("@"),
            TemplateInterpolation => false,
            TemplateIfDirective => false,
            TemplateForEachDirective => false,
            TemplateSwitchDirective => false,
            _ => true
        };
    }
    
    private bool IsStaticElement(TemplateElement element)
    {
        
        if (element.Attributes.Any(a => a.Name.StartsWith("@")))
        {
            return false;
        }
        
        
        if (element.Attributes.Any(a => a.Value?.Contains("{") == true))
        {
            return false;
        }
        
        
        return element.ChildNodes.All(IsStatic);
    }
    
    public List<TemplateNode> GetStaticSubtree(TemplateElement element)
    {
        var result = new List<TemplateNode>();
        
        foreach (var child in element.ChildNodes)
        {
            if (IsStatic(child))
            {
                result.Add(child);
            }
            else
            {
                break; 
            }
        }
        
        return result;
    }
}
