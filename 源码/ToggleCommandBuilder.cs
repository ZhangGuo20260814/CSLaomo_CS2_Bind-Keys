using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Cs2BindTool
{
    public sealed class ToggleCommandResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string OriginalCommand { get; set; }
        public string ToggleCommand { get; set; }
        public string BaseCommand { get; set; }
        public string ValuesDisplay { get; set; }
    }

    public static class ToggleCommandBuilder
    {
        private static readonly Regex NumericCommandPattern = new Regex(
            "^\\s*(?<base>[A-Za-z0-9_]+)\\s+(?<value>[+-]?(?:\\d+(?:\\.\\d+)?|\\.\\d+))\\s*$",
            RegexOptions.CultureInvariant);

        public static ToggleCommandResult TryBuild(string command,
            IEnumerable<InstructionChoice> choices)
        {
            ToggleCommandResult result = new ToggleCommandResult();
            string value = command == null ? "" : command.Trim();
            if (value.EndsWith(";", StringComparison.Ordinal))
            {
                value = value.Substring(0, value.Length - 1).TrimEnd();
            }

            if (value.Length == 0)
            {
                result.Message = "请先选择或输入指令。";
                return result;
            }
            if (value.IndexOf(';') >= 0 || value.IndexOf('"') >= 0)
            {
                result.Message = "组合指令和包含引号的指令不支持循环切换。";
                return result;
            }

            Match currentMatch = NumericCommandPattern.Match(value);
            if (!currentMatch.Success)
            {
                result.Message = "当前指令不是“指令名 + 单个数值”的格式。";
                return result;
            }

            string commandName = currentMatch.Groups["base"].Value;
            decimal currentValue;
            if (!TryParseNumber(currentMatch.Groups["value"].Value,
                out currentValue))
            {
                result.Message = "当前指令末尾不是有效数字。";
                return result;
            }

            SortedDictionary<decimal, string> values =
                new SortedDictionary<decimal, string>();
            values[currentValue] = currentMatch.Groups["value"].Value;

            if (choices != null)
            {
                foreach (InstructionChoice choice in choices)
                {
                    if (choice == null || choice.Command == null)
                    {
                        continue;
                    }
                    string candidate = choice.Command.Trim();
                    if (candidate.EndsWith(";", StringComparison.Ordinal))
                    {
                        candidate = candidate.Substring(0,
                            candidate.Length - 1).TrimEnd();
                    }
                    Match match = NumericCommandPattern.Match(candidate);
                    if (!match.Success ||
                        !string.Equals(match.Groups["base"].Value,
                            commandName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    decimal number;
                    if (TryParseNumber(match.Groups["value"].Value, out number) &&
                        !values.ContainsKey(number))
                    {
                        values[number] = match.Groups["value"].Value;
                    }
                }
            }

            if (values.Count < 2)
            {
                decimal alternateValue = currentValue == 0M ? 1M : 0M;
                values[alternateValue] =
                    alternateValue.ToString(CultureInfo.InvariantCulture);
            }

            List<string> valueTexts = new List<string>();
            foreach (KeyValuePair<decimal, string> pair in values)
            {
                valueTexts.Add(pair.Value);
            }

            result.Success = true;
            result.OriginalCommand = value;
            result.BaseCommand = commandName;
            result.ValuesDisplay = string.Join(" / ", valueTexts.ToArray());
            result.ToggleCommand = "toggle " + commandName + " " +
                string.Join(" ", valueTexts.ToArray());
            result.Message = "将循环切换 " + result.ValuesDisplay;
            return result;
        }

        private static bool TryParseNumber(string text, out decimal value)
        {
            return decimal.TryParse(text, NumberStyles.Float,
                CultureInfo.InvariantCulture, out value);
        }
    }
}
