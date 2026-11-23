using System.Linq;
using System.Globalization;

namespace GestionKPIs.Web.Services;

public static class KpiResultadoCalculator
{
    public static decimal CalcularCumplimiento(
        string tipoComparacion,
        decimal resultado,
        decimal? valorObjetivo,
        decimal? valorMinimo,
        decimal? valorMaximo)
    {
        if (string.Equals(tipoComparacion, "MayorIgual", StringComparison.OrdinalIgnoreCase))
        {
            if (!valorObjetivo.HasValue)
                throw new InvalidOperationException("La meta no tiene valor objetivo.");

            var meta = valorObjetivo.Value;
            if (meta == 0m)
                return resultado >= 0m ? 100m : 0m;

            return (resultado / meta) * 100m;
        }

        if (string.Equals(tipoComparacion, "MenorIgual", StringComparison.OrdinalIgnoreCase))
        {
            if (!valorObjetivo.HasValue)
                throw new InvalidOperationException("La meta no tiene valor objetivo.");

            var meta = valorObjetivo.Value;
            if (resultado == 0m)
                return resultado <= meta ? 100m : 0m;

            return (meta / resultado) * 100m;
        }

        if (string.Equals(tipoComparacion, "Igual", StringComparison.OrdinalIgnoreCase))
        {
            if (!valorObjetivo.HasValue)
                throw new InvalidOperationException("La meta no tiene valor objetivo.");

            return resultado == valorObjetivo.Value ? 100m : 0m;
        }

        if (string.Equals(tipoComparacion, "Entre", StringComparison.OrdinalIgnoreCase))
        {
            if (!valorMinimo.HasValue || !valorMaximo.HasValue)
                throw new InvalidOperationException("La meta no tiene rango completo.");

            var min = valorMinimo.Value;
            var max = valorMaximo.Value;

            if (resultado >= min && resultado <= max)
                return 100m;

            if (resultado < min)
            {
                if (min == 0m)
                    return 0m;

                return (resultado / min) * 100m;
            }

            if (resultado == 0m)
                return 0m;

            return (max / resultado) * 100m;
        }

        throw new InvalidOperationException(
            $"Tipo de comparación no soportado: {tipoComparacion}.");
    }

    public static decimal EvaluarFormula(
        string expresion,
        IReadOnlyDictionary<string, decimal> variables)
    {
        if (string.IsNullOrWhiteSpace(expresion))
            throw new InvalidOperationException("El método no tiene una fórmula configurada.");

        var normalizada = expresion.Trim();
        var igual = normalizada.IndexOf('=');
        if (igual >= 0 && igual < normalizada.Length - 1)
            normalizada = normalizada[(igual + 1)..].Trim();

        var parser = new FormulaParser(normalizada, variables);
        var value = parser.Parse();

        return value;
    }

    private sealed class FormulaParser
    {
        private readonly string _text;
        private readonly IReadOnlyDictionary<string, decimal> _variables;
        private int _pos;

        public FormulaParser(
            string text,
            IReadOnlyDictionary<string, decimal> variables)
        {
            _text = text;
            _variables = variables;
        }

        public decimal Parse()
        {
            var value = ParseExpression();
            SkipSpaces();

            if (_pos != _text.Length)
                throw new InvalidOperationException(
                    $"Expresión inválida cerca de '{_text[_pos..]}'.");

            return value;
        }

        private decimal ParseExpression()
        {
            var value = ParseTerm();

            while (true)
            {
                SkipSpaces();

                if (Match('+'))
                    value += ParseTerm();
                else if (Match('-'))
                    value -= ParseTerm();
                else
                    return value;
            }
        }

        private decimal ParseTerm()
        {
            var value = ParseFactor();

            while (true)
            {
                SkipSpaces();

                if (Match('*'))
                {
                    value *= ParseFactor();
                }
                else if (Match('/'))
                {
                    var divisor = ParseFactor();
                    if (divisor == 0m)
                        throw new InvalidOperationException("La fórmula intenta dividir entre cero.");

                    value /= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        private decimal ParseFactor()
        {
            SkipSpaces();

            if (Match('+'))
                return ParseFactor();

            if (Match('-'))
                return -ParseFactor();

            if (Match('('))
            {
                var value = ParseExpression();
                SkipSpaces();

                if (!Match(')'))
                    throw new InvalidOperationException("Falta cerrar un paréntesis en la fórmula.");

                return value;
            }

            if (_pos >= _text.Length)
                throw new InvalidOperationException("La fórmula terminó de forma inesperada.");

            if (_text[_pos] == '[' || _text[_pos] == '{')
            {
                var open = _text[_pos++];
                var close = open == '[' ? ']' : '}';
                var start = _pos;

                while (_pos < _text.Length && _text[_pos] != close)
                    _pos++;

                if (_pos >= _text.Length)
                    throw new InvalidOperationException("Falta cerrar el identificador de una variable.");

                var name = _text[start.._pos].Trim();
                _pos++;
                return VariableValue(name);
            }

            if (char.IsLetter(_text[_pos]) || _text[_pos] == '_')
            {
                var start = _pos++;
                while (_pos < _text.Length &&
                       (char.IsLetterOrDigit(_text[_pos]) || _text[_pos] == '_'))
                {
                    _pos++;
                }

                var name = _text[start.._pos];
                return VariableValue(name);
            }

            return ParseNumber();
        }


        private decimal VariableValue(string name)
        {
            var match = _variables.FirstOrDefault(x =>
                string.Equals(x.Key, name, StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(match.Key))
                throw new InvalidOperationException(
                    $"No se proporcionó valor para la variable '{name}'.");

            return match.Value;
        }

        private decimal ParseNumber()
        {
            var start = _pos;
            var hasSeparator = false;

            while (_pos < _text.Length)
            {
                var ch = _text[_pos];

                if (char.IsDigit(ch))
                {
                    _pos++;
                    continue;
                }

                if ((ch == '.' || ch == ',') && !hasSeparator)
                {
                    hasSeparator = true;
                    _pos++;
                    continue;
                }

                break;
            }

            if (start == _pos)
                throw new InvalidOperationException(
                    $"Se esperaba un número en la posición {_pos + 1}.");

            var raw = _text[start.._pos].Replace(',', '.');

            if (!decimal.TryParse(
                    raw,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var value))
            {
                throw new InvalidOperationException($"Número inválido: '{raw}'.");
            }

            SkipSpaces();
            if (Match('%'))
                value /= 100m;

            return value;
        }

        private void SkipSpaces()
        {
            while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                _pos++;
        }

        private bool Match(char ch)
        {
            if (_pos < _text.Length && _text[_pos] == ch)
            {
                _pos++;
                return true;
            }

            return false;
        }
    }
}
