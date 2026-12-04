using Soft.Compiler.Diagnostics;
using Soft.Compiler.Template;
using Xunit;

namespace Soft.Compiler.Tests;

public class TemplateParserTests
{
    private static TemplateRoot Parse(string source) =>
        new TemplateParser(new DiagnosticReporter()).Parse(source, "test.soft");

    [Fact]
    public void Parse_static_markup_builds_element_tree()
    {
        var root = Parse("<div class=\"hero\"><p>Hello</p></div>");

        var div = Assert.IsType<TemplateElement>(Assert.Single(root.Nodes));
        Assert.Equal(TemplateNodeKind.Element, div.Kind);
        Assert.Equal("div", div.TagName);
        Assert.False(div.IsSelfClosing);
        Assert.Equal("p", Assert.IsType<TemplateElement>(Assert.Single(div.ChildNodes)).TagName);

        var classAttribute = Assert.Single(div.Attributes);
        Assert.Equal("class", classAttribute.Name);
        Assert.Equal("hero", classAttribute.Value);
    }

    [Fact]
    public void Parse_text_and_interpolation_are_kept_inside_elements()
    {
        var root = Parse("<p>{this.name}</p>");

        var paragraph = Assert.IsType<TemplateElement>(Assert.Single(root.Nodes));
        var interpolation = Assert.IsType<TemplateInterpolation>(Assert.Single(paragraph.ChildNodes));
        Assert.Equal(TemplateNodeKind.Interpolation, interpolation.Kind);
        Assert.Equal("this.name", interpolation.Expression);
    }

    [Fact]
    public void Parse_if_directive_with_else_branch()
    {
        var root = Parse("@if (this.show) {<p>Yes</p>}@else {<p>No</p>}");

        var ifNode = Assert.IsType<TemplateIfDirective>(Assert.Single(root.Nodes));
        Assert.Equal(TemplateNodeKind.IfDirective, ifNode.Kind);
        Assert.Equal("this.show", ifNode.Condition);
        Assert.Equal("p", Assert.IsType<TemplateElement>(Assert.Single(ifNode.ThenNodes)).TagName);

        var elseBranch = Assert.IsType<TemplateElseDirective>(ifNode.ElseBranch);
        Assert.Equal(TemplateNodeKind.ElseDirective, elseBranch.Kind);
        Assert.Equal("p", Assert.IsType<TemplateElement>(Assert.Single(elseBranch.Nodes)).TagName);
    }

    [Fact]
    public void Parse_foreach_directive_records_loop_metadata()
    {
        var root = Parse("@foreach (item of this.items) {<span>{item}</span>}");

        var loop = Assert.IsType<TemplateForEachDirective>(Assert.Single(root.Nodes));
        Assert.Equal(TemplateNodeKind.ForEachDirective, loop.Kind);
        Assert.Equal("item", loop.ItemVariable);
        Assert.Equal("this.items", loop.CollectionExpression);

        var span = Assert.IsType<TemplateElement>(Assert.Single(loop.BodyNodes));
        var interpolation = Assert.IsType<TemplateInterpolation>(Assert.Single(span.ChildNodes));
        Assert.Equal("item", interpolation.Expression);
    }

    [Fact]
    public void Parse_switch_directive_with_cases_and_default()
    {
        var root = Parse("@switch (this.kind) {@case ('a') {<p>A</p>}@default {<p>D</p>}}");

        var switchNode = Assert.IsType<TemplateSwitchDirective>(Assert.Single(root.Nodes));
        Assert.Equal(TemplateNodeKind.SwitchDirective, switchNode.Kind);
        Assert.Equal("this.kind", switchNode.Expression);

        var caseNode = Assert.Single(switchNode.Cases);
        Assert.Equal("'a'", caseNode.Value);
        Assert.Equal(TemplateNodeKind.CaseDirective, caseNode.Kind);
        Assert.Equal("p", Assert.IsType<TemplateElement>(Assert.Single(caseNode.Nodes)).TagName);

        var defaultNode = Assert.IsType<TemplateDefaultDirective>(switchNode.DefaultCase);
        Assert.Equal(TemplateNodeKind.DefaultDirective, defaultNode.Kind);
        Assert.Equal("p", Assert.IsType<TemplateElement>(Assert.Single(defaultNode.Nodes)).TagName);
    }

    [Fact]
    public void Parse_form_directive_builds_form_element_with_submit_binding()
    {
        var root = Parse("@form (this.onSubmit) {<input name=\"email\" />}@endform");

        var form = Assert.IsType<TemplateElement>(Assert.Single(root.Nodes));
        Assert.Equal("form", form.TagName);
        Assert.Equal(TemplateNodeKind.Element, form.Kind);
        Assert.False(form.IsSelfClosing);
        Assert.Equal(2, form.Attributes.Count);

        Assert.Equal("id", form.Attributes[0].Name);
        Assert.Equal("test-form", form.Attributes[0].Value);

        var submit = form.Attributes[1];
        Assert.True(submit.IsBinding);
        Assert.Equal(TemplateBindingKind.Event, submit.BindingKind);
        Assert.Equal("@submit.prevent", submit.Name);
        Assert.Equal("this.onSubmit", submit.BindingExpression);

        var input = Assert.IsType<TemplateElement>(Assert.Single(form.ChildNodes));
        Assert.Equal("input", input.TagName);
        Assert.True(input.IsSelfClosing);
    }
}
