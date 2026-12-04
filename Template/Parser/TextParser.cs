using System.Text;
using Soft.Compiler.Diagnostics;
using Soft.Compiler.Models;

namespace Soft.Compiler.Template.Parser;





public class TextParser : BaseParser
{
    public TextParser(IDiagnosticReporter diagnosticReporter) : base(diagnosticReporter)
    {
    }
    
    public TemplateText ParseText()
    {
        var location = CreateLocation();
        var sb = new StringBuilder();
        
        while (!IsAtEnd())
        {
            if (Peek() == '<') break;
            if (Peek() == '{') break;  
            if (Peek() == '}') break;
            
            
            
            
            if (Peek() == '@')
            {
                var pos = _context.Position + 1;
                
                while (pos < _context.Source.Length && (char.IsLetterOrDigit(_context.Source[pos]) || _context.Source[pos] == '_'))
                    pos++;
                
                while (pos < _context.Source.Length && char.IsWhiteSpace(_context.Source[pos]))
                    pos++;
                
                if (pos < _context.Source.Length && _context.Source[pos] == '(')
                    break;
            }
            
            sb.Append(Advance());
        }
        
        return new TemplateText
        {
            NodeId = NextNodeId(),
            Location = location,
            Content = sb.ToString()
        };
    }
    
    private bool IsLikelyDirectiveOrInterpolation()
    {
        
        if (_context.Position > 0)
        {
            var prevChar = _context.Source[_context.Position - 1];
            
            if (char.IsLetterOrDigit(prevChar) || prevChar == '.' || prevChar == '_' || prevChar == '-' || prevChar == '+')
            {
                
                return false;
            }
        }
        
        
        var pos = _context.Position + 1;
        if (pos >= _context.Source.Length) return false;
        
        var nextChar = _context.Source[pos];
        
        
        if (!char.IsLetter(nextChar) && nextChar != '_')
            return false;
        
        
        var identifierEnd = pos;
        while (identifierEnd < _context.Source.Length)
        {
            var c = _context.Source[identifierEnd];
            if (!char.IsLetterOrDigit(c) && c != '_')
                break;
            identifierEnd++;
        }
        
        var identifier = _context.Source.Substring(pos, identifierEnd - pos);
        
        
        if (identifierEnd >= _context.Source.Length)
            return true; 
        
        var charAfter = _context.Source[identifierEnd];
        
        
        if (charAfter == '(' || charAfter == '.' || charAfter == '[')
            return true;
        
        
        if (charAfter == ',' || charAfter == '.')
            return false;
        
        
        if (char.IsWhiteSpace(charAfter))
        {
            var nextNonSpace = identifierEnd + 1;
            while (nextNonSpace < _context.Source.Length && char.IsWhiteSpace(_context.Source[nextNonSpace]))
                nextNonSpace++;
            
            if (nextNonSpace < _context.Source.Length)
            {
                var afterSpace = _context.Source[nextNonSpace];
                
                
                if (afterSpace == ',' || afterSpace == '.' || afterSpace == ';' || afterSpace == ':')
                    return false;
                
                
                var remainingText = _context.Source.Substring(nextNonSpace);
                if (remainingText.StartsWith("and ") || remainingText.StartsWith("or ") || 
                    remainingText.StartsWith("directive") || remainingText.StartsWith("in ") ||
                    remainingText.StartsWith("at ") || remainingText.StartsWith("is "))
                    return false;
            }
            
            
            
            var textBefore = _context.Source.Substring(0, _context.Position).TrimEnd();
            if (textBefore.Length > 0 && !textBefore.EndsWith(">") && !textBefore.EndsWith("{"))
            {
                
                return false;
            }
        }
        
        
        return true;
    }
    
    public void SkipComment()
    {
        
        while (!IsAtEnd())
        {
            if (Match("-->"))
            {
                break;
            }
            Advance();
        }
    }
    
    public void ParseBlockContent(List<TemplateNode> nodes, char endChar, Func<TemplateNode?> parseNodeFunc)
    {
        var lastPosition = -1;
        var stuckCount = 0;
        
        while (!IsAtEnd() && Peek() != endChar)
        {
            var currentPosition = _context.Position;
            
            
            if (currentPosition == lastPosition)
            {
                stuckCount++;
                if (stuckCount > 3)
                {
                    ReportError("TMPL003", $"Parser stuck at position {currentPosition}, char '{Peek()}'");
                    Advance(); 
                    stuckCount = 0;
                }
            }
            else
            {
                stuckCount = 0;
            }
            lastPosition = currentPosition;
            
            var node = parseNodeFunc();
            if (node != null)
            {
                nodes.Add(node);
            }
            else if (!IsAtEnd() && Peek() != endChar)
            {
                Advance();
            }
        }
    }
}
