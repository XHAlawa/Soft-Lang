using Soft.Compiler.Template;
using Soft.Compiler.Template.Generators;
using Xunit;

namespace Soft.Compiler.Tests;

public class HtmlStringGeneratorTests
{
    private static TemplateElement Element(string tagName, params TemplateAttribute[] attributes)
    {
        var element = new TemplateElement { TagName = tagName };
        element.Attributes.AddRange(attributes);
        return element;
    }

    [Fact]
    public void GenerateHtml_renders_nested_static_elements()
    {
        var div = Element("div", new TemplateAttribute { Name = "class", Value = "hero" });
        var paragraph = Element("p");
        paragraph.ChildNodes.Add(new TemplateText { Content = "Hello" });
        div.ChildNodes.Add(paragraph);

        var html = new HtmlStringGenerator().GenerateHtml(new List<TemplateNode> { div });

        Assert.Equal("<div class=\"hero\"><p>Hello</p></div>", html);
    }

    [Fact]
    public void GenerateHtml_renders_self_closing_void_elements()
    {
        var input = Element("input", new TemplateAttribute { Name = "type", Value = "text" });
        var lineBreak = Element("br");

        var html = new HtmlStringGenerator().GenerateHtml(new List<TemplateNode> { input, lineBreak });

        Assert.Equal("<input type=\"text\" /><br />", html);
    }

    [Fact]
    public void GenerateHtml_renders_valueless_attributes()
    {
        var button = Element("button", new TemplateAttribute { Name = "disabled" });

        var html = new HtmlStringGenerator().GenerateHtml(new List<TemplateNode> { button });

        Assert.Equal("<button disabled></button>", html);
    }

    [Fact]
    public void GenerateHtml_escapes_text_content()
    {
        var paragraph = Element("p");
        paragraph.ChildNodes.Add(new TemplateText { Content = "a < b & c > d" });

        var html = new HtmlStringGenerator().GenerateHtml(new List<TemplateNode> { paragraph });

        Assert.Equal("<p>a &lt; b &amp; c &gt; d</p>", html);
    }

    [Fact]
    public void GenerateHtml_escapes_attribute_values()
    {
        var div = Element("div", new TemplateAttribute { Name = "title", Value = "a \"b\" & 'c'" });

        var html = new HtmlStringGenerator().GenerateHtml(new List<TemplateNode> { div });

        Assert.Equal("<div title=\"a &quot;b&quot; &amp; &#39;c&#39;\"></div>", html);
    }
}
