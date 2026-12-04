using Soft.Compiler.Emit;
using Xunit;

namespace Soft.Compiler.Tests;

public class ExpressionHelperTests
{
    [Theory]
    [InlineData("count", "this.count")]
    [InlineData("this.count", "this.count")]
    [InlineData("!visible", "!this.visible")]
    [InlineData("!this.visible", "!this.visible")]
    [InlineData("true", "true")]
    [InlineData("null", "null")]
    [InlineData("user.name", "this.user.name")]
    [InlineData("count + 1", "this.count + 1")]
    [InlineData("'hello world'", "'hello world'")]
    [InlineData("\"hello world\"", "\"hello world\"")]
    public void AddThisPrefix_resolves_identifiers(string expression, string expected)
    {
        Assert.Equal(expected, ExpressionHelper.AddThisPrefix(expression));
    }

    [Fact]
    public void AddThisPrefix_respects_loop_variables()
    {
        var loopVariables = new HashSet<string> { "item", "index" };

        Assert.Equal("item", ExpressionHelper.AddThisPrefix("item", loopVariables));
        Assert.Equal("item.price", ExpressionHelper.AddThisPrefix("item.price", loopVariables));
        Assert.Equal("index + this.offset", ExpressionHelper.AddThisPrefix("index + offset", loopVariables));
    }

    [Fact]
    public void AddThisPrefix_respects_arrow_function_parameters()
    {
        Assert.Equal("(x) => x + this.total", ExpressionHelper.AddThisPrefix("(x) => x + total"));
    }

    [Theory]
    [InlineData("handleClick", true)]
    [InlineData("this.handleClick()", true)]
    [InlineData("save(item.id)", true)]
    [InlineData("count = count + 1", true)]
    [InlineData("this.visible = false", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("alert('x');", false)]
    [InlineData("';", false)]
    [InlineData("\";", false)]
    [InlineData("eval(code)", false)]
    [InlineData("javascript:void(0)", false)]
    [InlineData("<script>alert(1)</script>", false)]
    [InlineData("setTimeout(fn, 1)", false)]
    public void IsValidEventHandler_accepts_only_safe_expressions(string handler, bool expected)
    {
        Assert.Equal(expected, ExpressionHelper.IsValidEventHandler(handler));
    }

    [Fact]
    public void SplitArguments_respects_nesting_and_preserves_content()
    {
        Assert.Equal(new[] { "a", " b", " c" }, ExpressionHelper.SplitArguments("a, b, c"));
        Assert.Equal(new[] { "fn(a, b)", " c" }, ExpressionHelper.SplitArguments("fn(a, b), c"));
        Assert.Equal(
            new[] { "obj.method({ a: 1, b: 2 })", " [1, 2]" },
            ExpressionHelper.SplitArguments("obj.method({ a: 1, b: 2 }), [1, 2]"));
        Assert.Equal(new[] { "a" }, ExpressionHelper.SplitArguments("a,"));
        Assert.Empty(ExpressionHelper.SplitArguments(""));
    }

    [Fact]
    public void EscapeString_escapes_backslashes_quotes_and_control_characters()
    {
        Assert.Equal("a\\'b\\\\c\\nd\\re\\tf", ExpressionHelper.EscapeString("a'b\\c\nd\re\tf"));
        Assert.Equal("plain text", ExpressionHelper.EscapeString("plain text"));
    }
}
