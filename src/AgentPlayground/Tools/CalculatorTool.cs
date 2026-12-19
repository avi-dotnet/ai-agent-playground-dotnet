using AgentPlayground.Agent;

namespace AgentPlayground.Tools;

/// <summary>
/// Evaluates simple arithmetic expressions (+, -, *, /, parentheses).
/// Uses a small recursive-descent parser — no eval, no code execution.
/// </summary>
public class CalculatorTool : IAgentTool
{
    public string Name => "calculator";
    public string Description => "Evaluate an arithmetic expression, e.g. calculator(\"128 * 46 + 7\")";

    public Task<string> ExecuteAsync(string argument, CancellationToken ct = default)
    {
        var parser = new Parser(argument);
        var result = parser.ParseExpression();
        parser.ExpectEnd();
        return Task.FromResult(result.ToString("0.####"));
    }

    private sealed class Parser
    {
        private readonly string _input;
        private int _pos;

        public Parser(string input) => _input = input.Replace(" ", string.Empty);

        public double ParseExpression()
        {
            var value = ParseTerm();
            while (Peek() is '+' or '-')
            {
                var op = _input[_pos++];
                var rhs = ParseTerm();
                value = op == '+' ? value + rhs : value - rhs;
            }
            return value;
        }

        private double ParseTerm()
        {
            var value = ParseFactor();
            while (Peek() is '*' or '/')
            {
                var op = _input[_pos++];
                var rhs = ParseFactor();
                if (op == '/' && rhs == 0)
                    throw new InvalidOperationException("Division by zero.");
                value = op == '*' ? value * rhs : value / rhs;
            }
            return value;
        }

        private double ParseFactor()
        {
            if (Peek() == '(')
            {
                _pos++;
                var value = ParseExpression();
                if (Peek() != ')')
                    throw new FormatException("Missing closing parenthesis.");
                _pos++;
                return value;
            }

            if (Peek() == '-')
            {
                _pos++;
                return -ParseFactor();
            }

            var start = _pos;
            while (_pos < _input.Length && (char.IsDigit(_input[_pos]) || _input[_pos] == '.'))
                _pos++;

            if (start == _pos)
                throw new FormatException($"Expected a number at position {_pos}.");

            return double.Parse(_input[start.._pos]);
        }

        public void ExpectEnd()
        {
            if (_pos != _input.Length)
                throw new FormatException($"Unexpected character '{_input[_pos]}' at position {_pos}.");
        }

        private char Peek() => _pos < _input.Length ? _input[_pos] : '\0';
    }
}
