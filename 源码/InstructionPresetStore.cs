using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Cs2BindTool
{
    public static class InstructionPresetStore
    {
        private const string FileName = "指令预设.csv";
        private const string Separator = "  ·  ";
        private const string Header =
            "分类,子分类,指令,中文说明,使用条件,风险等级,建议预设,来源";

        public static string GetPath(string appRoot)
        {
            return Path.Combine(appRoot, FileName);
        }

        public static List<InstructionChoice> Load(string appRoot)
        {
            PresetLoadResult<InstructionChoice> result = TryLoad(appRoot);
            if (!result.Success)
            {
                throw new InvalidDataException(result.Error);
            }
            return result.Items;
        }

        public static PresetLoadResult<InstructionChoice> TryLoad(string appRoot)
        {
            string path = GetPath(appRoot);
            List<InstructionChoice> choices = new List<InstructionChoice>();
            if (!File.Exists(path))
            {
                return new PresetLoadResult<InstructionChoice>
                {
                    Success = false,
                    Items = choices,
                    Error = "指令预设文件不存在：" + path
                };
            }

            try
            {
                string[] lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
                if (lines.Length == 0 ||
                    !lines[0].StartsWith("分类,", StringComparison.Ordinal))
                {
                    return new PresetLoadResult<InstructionChoice>
                    {
                        Success = false,
                        Items = choices,
                        Error = "指令预设表头无效：" + path
                    };
                }
                for (int index = 1; index < lines.Length; index++)
                {
                    if (string.IsNullOrWhiteSpace(lines[index]))
                    {
                        continue;
                    }

                    List<string> fields = PresetCsv.ParseLine(lines[index]);
                    if (fields.Count != 8)
                    {
                        return new PresetLoadResult<InstructionChoice>
                        {
                            Success = false,
                            Items = choices,
                            Error = "指令预设第 " + (index + 1) + " 行列数错误。"
                        };
                    }

                    string category = fields[0].Trim();
                    string subCategory = fields[1].Trim();
                    string command = fields[2].Trim();
                    string description = fields[3].Trim();
                    if (category.Length == 0 || command.Length == 0 ||
                        description.Length == 0)
                    {
                        return new PresetLoadResult<InstructionChoice>
                        {
                            Success = false,
                            Items = choices,
                            Error = "指令预设第 " + (index + 1) +
                                " 行缺少分类、指令或说明。"
                        };
                    }

                    choices.Add(new InstructionChoice
                    {
                        Category = category,
                        SubCategory = subCategory,
                        Command = command,
                        Description = description,
                        Condition = fields[4].Trim(),
                        Risk = fields[5].Trim(),
                        Source = fields[7].Trim(),
                        Enabled = !string.Equals(fields[6].Trim(), "否",
                            StringComparison.Ordinal),
                        SearchText = category + " " + subCategory + " " +
                            command + " " + description + " " + fields[4],
                        Display = command + Separator + description
                    });
                }
                if (choices.Count == 0)
                {
                    return new PresetLoadResult<InstructionChoice>
                    {
                        Success = false,
                        Items = choices,
                        Error = "指令预设文件没有有效数据行。"
                    };
                }
                return new PresetLoadResult<InstructionChoice>
                {
                    Success = true,
                    Items = choices,
                    Error = ""
                };
            }
            catch (Exception ex)
            {
                return new PresetLoadResult<InstructionChoice>
                {
                    Success = false,
                    Items = choices,
                    Error = "读取指令预设失败：" + path + "。原因：" + ex.Message
                };
            }
        }

        public static List<string> GetCategories(List<InstructionChoice> choices)
        {
            string[] preferred = new string[] { "购买类", "操作类", "跑图类",
                "作弊类", "Demo类", "显示类", "其他类" };
            List<string> categories = new List<string>();
            categories.Add("全部");
            foreach (string category in preferred)
            {
                foreach (InstructionChoice choice in choices)
                {
                    if (string.Equals(choice.Category, category,
                        StringComparison.Ordinal))
                    {
                        categories.Add(category);
                        break;
                    }
                }
            }
            foreach (InstructionChoice choice in choices)
            {
                if (!categories.Contains(choice.Category))
                {
                    categories.Add(choice.Category);
                }
            }
            return categories;
        }

        public static List<InstructionChoice> LoadEnabled(string appRoot)
        {
            List<InstructionChoice> all = Load(appRoot);
            return FilterEnabled(all);
        }

        public static List<InstructionChoice> FilterEnabled(
            IList<InstructionChoice> all)
        {
            List<InstructionChoice> enabled = new List<InstructionChoice>();
            foreach (InstructionChoice choice in all)
            {
                if (choice.Enabled)
                {
                    enabled.Add(choice);
                }
            }
            return enabled;
        }

        public static void Save(string appRoot, IList<InstructionChoice> choices)
        {
            string path = GetPath(appRoot);
            PresetBackup.Backup(path, appRoot, "指令预设");
            AppSettings.WriteAllTextAtomic(path, Serialize(choices), false);
        }

        public static string Serialize(IList<InstructionChoice> choices)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(Header);
            foreach (InstructionChoice choice in choices)
            {
                text.Append(PresetCsv.Encode(choice.Category));
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.SubCategory));
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.Command));
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.Description));
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.Condition));
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.Risk));
                text.Append(',');
                text.Append(choice.Enabled ? "是" : "否");
                text.Append(',');
                text.Append(PresetCsv.Encode(choice.Source));
                text.AppendLine();
            }
            return text.ToString();
        }
    }
}
