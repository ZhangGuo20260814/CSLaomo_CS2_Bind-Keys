using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cs2BindTool
{
    public sealed class KeyChoice
    {
        public string Key { get; set; }
        public string Description { get; set; }
        public string Display { get; set; }
    }

    public sealed class InstructionChoice
    {
        public string Command { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string SubCategory { get; set; }
        public string Condition { get; set; }
        public string Risk { get; set; }
        public string Source { get; set; }
        public bool Enabled { get; set; }
        public string SearchText { get; set; }
        public string Display { get; set; }
    }

    public static class Catalog
    {
        private const string Separator = "  ·  ";

        public static List<KeyChoice> CreateKeys()
        {
            List<KeyChoice> choices = new List<KeyChoice>();

            AddKey(choices, "MOUSE1", "鼠标左键");
            AddKey(choices, "MOUSE2", "鼠标右键");
            AddKey(choices, "MOUSE3", "滚轮按下");
            AddKey(choices, "MOUSE4", "鼠标侧键 1");
            AddKey(choices, "MOUSE5", "鼠标侧键 2");
            AddKey(choices, "MWHEELUP", "滚轮向上");
            AddKey(choices, "MWHEELDOWN", "滚轮向下");
            AddKey(choices, "ESCAPE", "Esc 键");

            for (int index = 1; index <= 9; index++)
            {
                AddKey(choices, index.ToString(CultureInfo.InvariantCulture),
                    "大键盘 " + index.ToString(CultureInfo.InvariantCulture));
            }
            AddKey(choices, "0", "大键盘 0");

            for (char letter = 'A'; letter <= 'Z'; letter++)
            {
                string key = new string(letter, 1);
                AddKey(choices, key, "字母 " + key);
            }

            for (int index = 1; index <= 12; index++)
            {
                AddKey(choices, "F" + index.ToString(CultureInfo.InvariantCulture),
                    "功能键 F" + index.ToString(CultureInfo.InvariantCulture));
            }

            for (int index = 0; index <= 9; index++)
            {
                AddKey(choices, "KP_" + index.ToString(CultureInfo.InvariantCulture),
                    "小键盘 " + index.ToString(CultureInfo.InvariantCulture));
            }
            AddKey(choices, "KP_PLUS", "小键盘加号");
            AddKey(choices, "KP_MINUS", "小键盘减号");
            AddKey(choices, "KP_MULTIPLY", "小键盘乘号");
            AddKey(choices, "KP_DIVIDE", "小键盘除号");
            AddKey(choices, "KP_ENTER", "小键盘回车");
            AddKey(choices, "KP_DEL", "小键盘小数点");

            AddKey(choices, "UPARROW", "方向键上");
            AddKey(choices, "DOWNARROW", "方向键下");
            AddKey(choices, "LEFTARROW", "方向键左");
            AddKey(choices, "RIGHTARROW", "方向键右");
            AddKey(choices, "INS", "插入键");
            AddKey(choices, "HOME", "Home 键");
            AddKey(choices, "PGUP", "向上翻页");
            AddKey(choices, "DEL", "删除键");
            AddKey(choices, "END", "End 键");
            AddKey(choices, "PGDN", "向下翻页");

            AddKey(choices, "SPACE", "空格");
            AddKey(choices, "ENTER", "回车");
            AddKey(choices, "TAB", "Tab 键");
            AddKey(choices, "BACKSPACE", "退格键");
            AddKey(choices, "CAPSLOCK", "大写锁定");
            AddKey(choices, "LSHIFT", "左 Shift");
            AddKey(choices, "RSHIFT", "右 Shift");
            AddKey(choices, "LCTRL", "左 Ctrl");
            AddKey(choices, "RCTRL", "右 Ctrl");
            AddKey(choices, "LALT", "左 Alt");
            AddKey(choices, "RALT", "右 Alt");

            AddKey(choices, ",", "逗号");
            AddKey(choices, ".", "句号");
            AddKey(choices, "/", "斜杠");
            AddKey(choices, "\\", "反斜杠");
            AddKey(choices, "[", "左方括号");
            AddKey(choices, "]", "右方括号");
            AddKey(choices, "-", "减号");
            AddKey(choices, "=", "等号");
            AddKey(choices, "'", "单引号");
            AddKey(choices, "semicolon", "分号");
            AddKey(choices, "SCANCODE53", "波浪键／控制台键");

            return choices;
        }

        public static List<InstructionChoice> CreateInstructions()
        {
            List<InstructionChoice> choices = new List<InstructionChoice>();

            AddInstructions(choices, "buy secondary", "手枪", 5);
            AddInstructions(choices, "buy midtier", "中级武器", 5);
            AddInstructions(choices, "buy rifle", "步枪", 5);

            AddInstruction(choices, "buy hegrenade", "高爆手雷");
            AddInstruction(choices, "buy flashbang", "闪光弹");
            AddInstruction(choices, "buy smokegrenade", "烟雾弹");
            AddInstruction(choices, "buy molotov", "燃烧瓶");
            AddInstruction(choices, "buy incgrenade", "燃烧弹");
            AddInstruction(choices, "buy decoy", "诱饵弹");
            AddInstruction(choices, "buy vest", "防弹衣");
            AddInstruction(choices, "buy vesthelm", "防弹衣和头盔");
            AddInstruction(choices, "buy defuser", "拆弹器");
            AddInstruction(choices, "buy taser", "电击枪");

            AddInstruction(choices, "slot1", "切换主武器");
            AddInstruction(choices, "slot2", "切换手枪");
            AddInstruction(choices, "slot3", "切换刀");
            AddInstruction(choices, "slot4", "切换手雷");
            AddInstruction(choices, "slot6", "切换高爆手雷");
            AddInstruction(choices, "slot7", "切换闪光弹");
            AddInstruction(choices, "slot8", "切换烟雾弹");
            AddInstruction(choices, "slot9", "切换投掷物");
            AddInstruction(choices, "slot10", "切换燃烧瓶");
            AddInstruction(choices, "slot11", "切换电击枪");
            AddInstruction(choices, "lastinv", "切换回上一把武器");
            AddInstruction(choices, "drop", "丢弃当前武器");
            AddInstruction(choices, "noclip", "开启或关闭飞行");
            AddInstruction(choices, "toggleconsole", "打开或关闭控制台");
            AddInstruction(choices, "+spray_menu", "打开喷漆菜单");
            AddInstruction(choices, "player_ping", "发送标记");
            AddInstruction(choices, "say .prac", "请求服务器练习模式");
            AddInstruction(choices, "say .noflash", "请求关闭闪光弹");
            AddInstruction(choices, "say .nobots", "请求删除所有机器人");
            AddInstruction(choices, "mp_restartgame 1", "一局后重新开始");
            AddInstruction(choices, "host_timescale 1", "恢复游戏时间速度");
            AddInstruction(choices, "disconnect", "断开当前服务器");
            AddInstruction(choices, "quit", "退出游戏");
            AddInstruction(choices, "buy vesthelm;buy vest;", "购买防弹衣和头盔组合");
            AddInstruction(choices,
                "buy flashbang;buy smokegrenade;buy hegrenade;buy molotov;",
                "整套投掷物组合");

            return choices;
        }

        public static string FindKeyDisplay(List<KeyChoice> choices, string key)
        {
            if (key == null)
            {
                return "";
            }
            foreach (KeyChoice choice in choices)
            {
                if (string.Equals(choice.Key, key.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return choice.Display;
                }
            }
            return key.Trim();
        }

        public static string FindInstructionDisplay(List<InstructionChoice> choices, string command)
        {
            if (command == null)
            {
                return "";
            }
            foreach (InstructionChoice choice in choices)
            {
                if (string.Equals(choice.Command, command.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                {
                    return choice.Display;
                }
            }
            return command.Trim();
        }

        public static string ExtractDisplayValue(string display)
        {
            if (display == null)
            {
                return "";
            }
            int separator = display.IndexOf(Separator, StringComparison.Ordinal);
            return separator < 0 ? display.Trim() : display.Substring(0, separator).Trim();
        }

        public static string ResolveKeyText(List<KeyChoice> choices, string input)
        {
            string value = input == null ? "" : input.Trim();
            if (value.Length == 0)
            {
                return "";
            }

            foreach (KeyChoice choice in choices)
            {
                if (string.Equals(value, choice.Display, StringComparison.Ordinal))
                {
                    return choice.Key;
                }
            }

            string firstPart = ExtractDisplayValue(value);
            foreach (KeyChoice choice in choices)
            {
                if (string.Equals(firstPart, choice.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return choice.Key;
                }
            }
            return value;
        }

        public static string ResolveInstructionText(List<InstructionChoice> choices, string input)
        {
            string value = input == null ? "" : input.Trim();
            if (value.Length == 0)
            {
                return "";
            }

            foreach (InstructionChoice choice in choices)
            {
                if (string.Equals(value, choice.Display, StringComparison.Ordinal))
                {
                    return choice.Command;
                }
            }

            string firstPart = ExtractDisplayValue(value);
            foreach (InstructionChoice choice in choices)
            {
                if (string.Equals(firstPart, choice.Command,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return choice.Command;
                }
            }
            return value;
        }

        public static InstructionChoice FindInstruction(List<InstructionChoice> choices,
            string displayOrCommand)
        {
            if (displayOrCommand == null)
            {
                return null;
            }
            foreach (InstructionChoice choice in choices)
            {
                if (string.Equals(choice.Display, displayOrCommand, StringComparison.Ordinal) ||
                    string.Equals(choice.Command, displayOrCommand.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
                }
            }
            return null;
        }

        public static bool RequiresHighRiskConfirmation(string command, string risk)
        {
            if (!string.IsNullOrEmpty(risk) &&
                risk.IndexOf("高风险", StringComparison.Ordinal) >= 0)
            {
                return true;
            }

            string value = command == null ? "" : command.Trim();
            if (value.Length == 0)
            {
                return false;
            }

            string[] dangerousCommands = new string[]
            {
                "quit", "binddefaults", "disconnect", "host_timescale"
            };
            string[] parts = value.Split(';');
            foreach (string part in parts)
            {
                string token = part.Trim();
                if (token.Length == 0)
                {
                    continue;
                }
                int separator = token.IndexOfAny(new char[] { ' ', '\t' });
                if (separator >= 0)
                {
                    token = token.Substring(0, separator);
                }
                foreach (string dangerousCommand in dangerousCommands)
                {
                    if (string.Equals(token, dangerousCommand,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static List<InstructionChoice> Search(List<InstructionChoice> choices,
            string keyword)
        {
            List<InstructionChoice> result = new List<InstructionChoice>();
            string search = keyword == null ? "" : keyword.Trim();
            if (search.Length == 0)
            {
                result.AddRange(choices);
                return result;
            }
            foreach (InstructionChoice choice in choices)
            {
                string searchable = (choice.SearchText == null ? "" :
                    choice.SearchText) + " " + choice.Command + " " +
                    choice.Description + " " + choice.Category + " " +
                    choice.SubCategory;
                if (searchable.IndexOf(search,
                    StringComparison.CurrentCultureIgnoreCase) >= 0)
                {
                    result.Add(choice);
                }
            }
            return result;
        }

        public static KeyChoice FindKeyChoice(List<KeyChoice> choices, string input)
        {
            string key = ResolveKeyText(choices, input);
            foreach (KeyChoice choice in choices)
            {
                if (string.Equals(choice.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
                }
            }
            return null;
        }

        public static string BuildAutomaticDescription(List<KeyChoice> keyChoices,
            List<InstructionChoice> instructionChoices, string keyInput,
            string instructionInput)
        {
            KeyChoice keyChoice = FindKeyChoice(keyChoices, keyInput);
            InstructionChoice instructionChoice = FindInstruction(instructionChoices,
                instructionInput);
            if (keyChoice == null || instructionChoice == null)
            {
                return "";
            }
            return keyChoice.Description + " " + instructionChoice.Description;
        }

        private static void AddKey(List<KeyChoice> choices, string key, string description)
        {
            choices.Add(new KeyChoice
            {
                Key = key,
                Description = description,
                Display = key + Separator + description
            });
        }

        private static void AddInstructions(List<InstructionChoice> choices, string prefix,
            string label, int count)
        {
            for (int index = 0; index < count; index++)
            {
                string number = index.ToString(CultureInfo.InvariantCulture);
                AddInstruction(choices, prefix + number,
                    label + "第" + (index + 1).ToString(CultureInfo.InvariantCulture) + "个槽");
            }
        }

        private static void AddInstruction(List<InstructionChoice> choices, string command,
            string description)
        {
            choices.Add(new InstructionChoice
            {
                Command = command,
                Description = description,
                Category = InferCategory(command),
                SubCategory = "常用",
                Condition = "常规",
                Risk = "常规",
                Source = "内置备用",
                Enabled = true,
                SearchText = command + " " + description,
                Display = command + Separator + description
            });
        }

        private static string InferCategory(string command)
        {
            string value = command == null ? "" : command.Trim().ToLowerInvariant();
            if (value.StartsWith("buy ", StringComparison.Ordinal))
            {
                return "购买类";
            }
            if (value.StartsWith("slot", StringComparison.Ordinal) ||
                value == "lastinv" || value == "drop" || value == "+jump" ||
                value == "+duck" || value == "+voicerecord" ||
                value == "player_ping" || value == "switchhands" ||
                value == "sellbackall" || value == "toggleradarscale")
            {
                return "操作类";
            }
            if (value.StartsWith("bot_", StringComparison.Ordinal) ||
                value == "noclip" || value.StartsWith("mp_warm", StringComparison.Ordinal) ||
                value.StartsWith("mp_freezetime", StringComparison.Ordinal) ||
                value.StartsWith("sv_grenade_trajectory", StringComparison.Ordinal))
            {
                return "跑图类";
            }
            if (value.StartsWith("tv_", StringComparison.Ordinal) ||
                value.StartsWith("demo_", StringComparison.Ordinal) ||
                value.StartsWith("spec_", StringComparison.Ordinal) ||
                value.StartsWith("mirv_", StringComparison.Ordinal) ||
                value.StartsWith("playdemo", StringComparison.Ordinal))
            {
                return "Demo类";
            }
            if (value.StartsWith("cl_", StringComparison.Ordinal) ||
                value.StartsWith("viewmodel_", StringComparison.Ordinal) ||
                value.StartsWith("cq_", StringComparison.Ordinal) ||
                value == "thirdperson" || value == "firstperson")
            {
                return "显示类";
            }
            if (value.StartsWith("mp_", StringComparison.Ordinal) ||
                value.StartsWith("sv_infinite", StringComparison.Ordinal) ||
                value.StartsWith("give ", StringComparison.Ordinal) ||
                value.StartsWith("host_timescale", StringComparison.Ordinal))
            {
                return "作弊类";
            }
            return "其他类";
        }
    }
}
