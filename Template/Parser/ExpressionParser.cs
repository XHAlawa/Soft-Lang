using System.Text;
using Soft.Compiler.Diagnostics;
using Soft.Compiler.Models;

namespace Soft.Compiler.Template.Parser;





public class ExpressionParser : BaseParser
{
    public ExpressionParser(IDiagnosticReporter diagnosticReporter) : base(diagnosticReporter)
    {
    }
    
    public string ParseBalancedExpression(char endChar)
    {
        var sb = new StringBuilder();
        var parenDepth = 0;
        var bracketDepth = 0;
        var braceDepth = 0;
        bool inString = false;
        char stringChar = '\0';
        bool escaped = false;
        
        while (!IsAtEnd())
        {
            var c = Peek();
            
            
            if (escaped)
            {
                escaped = false;
                sb.Append(Advance());
                continue;
            }
            
            if (c == '\\' && inString)
            {
                escaped = true;
                sb.Append(Advance());
                continue;
            }
            
            
            if ((c == '"' || c == '\'' || c == '`') && !inString)
            {
                inString = true;
                stringChar = c;
                sb.Append(Advance());
                continue;
            }
            else if (c == stringChar && inString)
            {
                inString = false;
                sb.Append(Advance());
                continue;
            }
            
            
            if (!inString)
            {
                
                if (c == '<')
                {
                    
                    var next = LookAhead(1);
                    if (next != '=' && next != '<' && !char.IsWhiteSpace(next) && !char.IsLetterOrDigit(next))
                        break; 
                }
                else if (c == '>')
                {
                    
                    var prev = sb.Length > 0 ? sb[sb.Length - 1] : '\0';
                    var next = LookAhead(1);
                    if (prev != '=' && prev != '>' && prev != '<' && next != '=' && next != '>')
                    {
                        
                        
                        if (parenDepth == 0 && bracketDepth == 0 && braceDepth == 0 && !char.IsWhiteSpace(next) && next != '=' && next != '>')
                            break;
                    }
                }
                
                
                if (c == '(' && endChar == ')') parenDepth++;
                else if (c == ')' && endChar == ')')
                {
                    if (parenDepth == 0) break;
                    parenDepth--;
                }
                
                
                if (c == '[' && endChar == ']') bracketDepth++;
                else if (c == ']' && endChar == ']')
                {
                    if (bracketDepth == 0) break;
                    bracketDepth--;
                }
                
                
                if (c == '{' && endChar == '}') braceDepth++;
                else if (c == '}' && endChar == '}')
                {
                    if (braceDepth == 0) break;
                    braceDepth--;
                }
            }
            
            sb.Append(Advance());
        }
        
        return sb.ToString().Trim();
    }
    
    public string ParseInlineExpression()
    {
        var sb = new StringBuilder();
        while (!IsAtEnd() && !char.IsWhiteSpace(Peek()) && Peek() != '<' && Peek() != '>' && Peek() != '{' && Peek() != '}')
        {
            sb.Append(Advance());
        }
        return sb.ToString().Trim();
    }
    
    public string ParseIdentifier()
    {
        var sb = new StringBuilder();
        while (!IsAtEnd() && (char.IsLetterOrDigit(Peek()) || Peek() == '_'))
        {
            sb.Append(Advance());
        }
        return sb.ToString();
    }
    
    public TemplateInterpolation ParseParenthesizedExpression(SourceLocation location, int nodeId)
    {
        Expect('(');
        var expression = ParseBalancedExpression(')');
        Expect(')');
        
        return new TemplateInterpolation
        {
            NodeId = nodeId,
            Location = location,
            Expression = expression.Trim()
        };
    }
    
    public TemplateInterpolation ParseExpressionBinding(string identifier, SourceLocation location, int nodeId)
    {
        var sb = new StringBuilder();
        sb.Append(identifier);
        
        while (Peek() == '.' || Peek() == '(' || Peek() == '[')
        {
            if (Peek() == '.')
            {
                sb.Append(Advance());
                var member = ParseIdentifier();
                sb.Append(member);
            }
            else if (Peek() == '(')
            {
                
                sb.Append('(');
                Advance(); 
                var args = ParseBalancedExpression(')');
                sb.Append(args);
                sb.Append(')');
                Expect(')');
            }
            else if (Peek() == '[')
            {
                
                sb.Append('[');
                Advance(); 
                var index = ParseBalancedExpression(']');
                sb.Append(index);
                sb.Append(']');
                Expect(']');
            }
        }
        
        return new TemplateInterpolation
        {
            NodeId = nodeId,
            Location = location,
            Expression = sb.ToString()
        };
    }
}
