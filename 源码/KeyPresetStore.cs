using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cs2BindTool
{
    public sealed class PresetLoadResult<T>
    {
        public bool Success { get; set; }
        public List<T> Items { get; set; }
        public string Error { get; set; }
    }

    public sealed class KeyPreset
    {
        public string FixedCode { get; set; }
        public string KeyLabel { get; set; }
        public string KeyCode { get; set; }
        public string Key { get; set; }
        public string Name { get; set; }
        public string Command { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public bool Enabled { get; set; }
        public int SortOrder { get; set; }
    }

    public static class KeyPresetStore
    {
        private const string FileName = "键位预设.csv";
        private const string Header =
            "固定代码,按键,键位代码,预设名称,绑定指令,说明,分类,启用,排序";

        public static string GetPath(string appRoot)
        {
            return Path.Combine(appRoot, FileName);
        }

        public static List<KeyPreset> Load(string appRoot)
        {
            PresetLoadResult<KeyPreset> result = TryLoad(appRoot);
            if (!result.Success)
            {
                throw new InvalidDataException(result.Error);
            }
            return result.Items;
        }

        public static PresetLoadResult<KeyPreset> TryLoad(string appRoot)
        {
            string path = GetPath(appRoot);
            List<KeyPreset> presets = new List<KeyPreset>();
            if (!File.Exists(path))
            {
                return new PresetLoadResult<KeyPreset>
                {
                    Success = false,
                    Items = presets,
                    Error = "键位预设文件不存在：" + path
                };
            }

            try
            {
                string[] lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
                if (lines.Length == 0 ||
                    (!lines[0].StartsWith("固定代码,", StringComparison.Ordinal) &&
                     !lines[0].StartsWith("按键,", StringComparison.Ordinal)))
                {
                    return new PresetLoadResult<KeyPreset>
                    {
                        Success = false,
                        Items = presets,
                        Error = "键位预设表头无效：" + path
                    };
                }
                bool currentFormat = lines[0].StartsWith("固定代码,",
                    StringComparison.Ordinal);
                for (int index = 1; index < lines.Length; index++)
                {
                    if (string.IsNullOrWhiteSpace(lines[index]))
                    {
                        continue;
                    }
                    List<string> fields = PresetCsv.ParseLine(lines[index]);
                    if ((currentFormat && fields.Count != 9) ||
                        (!currentFormat && fields.Count != 7))
                    {
                        return new PresetLoadResult<KeyPreset>
                        {
                            Success = false,
                            Items = presets,
                            Error = "键位预设第 " + (index + 1) + " 行列数错误。"
                        };
                    }
                    if (currentFormat)
                    {
                        int orderCurrent;
                        int.TryParse(fields[8].Trim(), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out orderCurrent);
                        presets.Add(new KeyPreset
                        {
                            FixedCode = fields[0].Trim(),
                            KeyLabel = fields[1].Trim(),
                            KeyCode = fields[2].Trim(),
                            Key = fields[0].Trim(),
                            Name = fields[3].Trim(),
                            Command = fields[4].Trim(),
                            Description = fields[5].Trim(),
                            Category = fields[6].Trim(),
                            Enabled = !string.Equals(fields[7].Trim(), "否",
                                StringComparison.Ordinal),
                            SortOrder = orderCurrent
                        });
                        continue;
                    }

                    int order;
                    int.TryParse(fields[6].Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out order);
                    string key = fields[0].Trim();
                    KeyChoice choice = Catalog.FindKeyChoice(Catalog.CreateKeys(), key);
                    presets.Add(new KeyPreset
                    {
                        FixedCode = key,
                        KeyLabel = choice == null ? key : choice.Description,
                        KeyCode = key,
                        Key = key,
                        Name = fields[1].Trim(),
                        Command = fields[2].Trim(),
                        Description = fields[3].Trim(),
                        Category = fields[4].Trim(),
                        Enabled = !string.Equals(fields[5].Trim(), "否",
                            StringComparison.Ordinal),
                        SortOrder = order
                    });
                }
                if (presets.Count == 0)
                {
                    return new PresetLoadResult<KeyPreset>
                    {
                        Success = false,
                        Items = presets,
                        Error = "键位预设文件没有有效数据行。"
                    };
                }
            }
            catch (Exception ex)
            {
                return new PresetLoadResult<KeyPreset>
                {
                    Success = false,
                    Items = presets,
                    Error = "读取键位预设失败：" + path + "。原因：" + ex.Message
                };
            }
            presets.Sort(delegate(KeyPreset left, KeyPreset right)
            {
                int orderCompare = left.SortOrder.CompareTo(right.SortOrder);
                return orderCompare != 0 ? orderCompare :
                    string.Compare(left.FixedCode, right.FixedCode,
                        StringComparison.OrdinalIgnoreCase);
            });
            return new PresetLoadResult<KeyPreset>
            {
                Success = true,
                Items = presets,
                Error = ""
            };
        }

        public static void Save(string appRoot, IList<KeyPreset> presets)
        {
            string path = GetPath(appRoot);
            PresetBackup.Backup(path, appRoot, "键位预设");
            AppSettings.WriteAllTextAtomic(path, Serialize(presets), false);
        }

        public static string Serialize(IList<KeyPreset> presets)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(Header);
            foreach (KeyPreset preset in presets)
            {
                text.Append(PresetCsv.Encode(preset.FixedCode));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.KeyLabel));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.KeyCode));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.Name));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.Command));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.Description));
                text.Append(',');
                text.Append(PresetCsv.Encode(preset.Category));
                text.Append(',');
                text.Append(preset.Enabled ? "是" : "否");
                text.Append(',');
                text.Append(preset.SortOrder.ToString(CultureInfo.InvariantCulture));
                text.AppendLine();
            }
            return text.ToString();
        }

        public static List<KeyPreset> EnsureDefaults(string appRoot,
            IList<KeyPreset> existing)
        {
            List<KeyPreset> result = existing == null
                ? new List<KeyPreset>() : new List<KeyPreset>(existing);
            HashSet<string> existingCodes = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            foreach (KeyPreset preset in result)
            {
                existingCodes.Add(string.IsNullOrEmpty(preset.FixedCode)
                    ? preset.Key : preset.FixedCode);
            }
            int order = 0;
            foreach (KeyChoice choice in Catalog.CreateKeys())
            {
                order += 10;
                if (existingCodes.Contains(choice.Key))
                {
                    continue;
                }
                result.Add(new KeyPreset
                {
                    FixedCode = choice.Key,
                    Key = choice.Key,
                    KeyLabel = choice.Description,
                    KeyCode = choice.Key,
                    Name = "",
                    Command = "",
                    Description = "",
                    Category = "键位代码",
                    Enabled = true,
                    SortOrder = order
                });
            }
            result.Sort(delegate(KeyPreset left, KeyPreset right)
            {
                int orderCompare = left.SortOrder.CompareTo(right.SortOrder);
                return orderCompare != 0 ? orderCompare :
                    string.Compare(left.FixedCode, right.FixedCode,
                        StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        public static List<KeyPreset> LoadWithDefaults(string appRoot)
        {
            bool existed = File.Exists(GetPath(appRoot));
            List<KeyPreset> existing = Load(appRoot);
            int before = existing.Count;
            bool changed = false;
            List<KeyChoice> keyChoices = Catalog.CreateKeys();
            foreach (KeyPreset preset in existing)
            {
                string fixedCode = string.IsNullOrEmpty(preset.FixedCode)
                    ? preset.Key : preset.FixedCode;
                KeyChoice choice = Catalog.FindKeyChoice(keyChoices, fixedCode);
                if (choice != null && !string.Equals(preset.KeyLabel,
                    choice.Description, StringComparison.Ordinal))
                {
                    preset.KeyLabel = choice.Description;
                    changed = true;
                }
            }
            List<KeyPreset> merged = EnsureDefaults(appRoot, existing);
            if (!existed || changed || merged.Count != before)
            {
                Save(appRoot, merged);
            }
            return merged;
        }

        public static string GetEffectiveCode(IList<KeyPreset> presets, string fixedCode)
        {
            if (presets != null)
            {
                foreach (KeyPreset preset in presets)
                {
                    string code = string.IsNullOrEmpty(preset.FixedCode)
                        ? preset.Key : preset.FixedCode;
                    if (preset.Enabled &&
                        string.Equals(code, fixedCode,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return string.IsNullOrEmpty(preset.KeyCode)
                            ? fixedCode : preset.KeyCode;
                    }
                }
            }
            return fixedCode;
        }

        public static List<InstructionChoice> GetForKey(IList<KeyPreset> presets,
            string key)
        {
            List<InstructionChoice> result = new List<InstructionChoice>();
            if (presets == null || string.IsNullOrEmpty(key))
            {
                return result;
            }
            foreach (KeyPreset preset in presets)
            {
                if (!preset.Enabled ||
                    !string.Equals(string.IsNullOrEmpty(preset.FixedCode) ?
                        preset.Key : preset.FixedCode, key,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (string.IsNullOrEmpty(preset.Command))
                {
                    continue;
                }
                result.Add(new InstructionChoice
                {
                    Category = "按键专属",
                    SubCategory = preset.Category,
                    Command = preset.Command,
                    Description = preset.Description,
                    Condition = "按键专属预设",
                    Risk = "自定义",
                    Source = "开发者设置",
                    Enabled = true,
                    SearchText = preset.Name + " " + preset.Category + " " +
                        preset.Command + " " + preset.Description,
                    Display = preset.Command + "  ·  " + preset.Description
                });
            }
            return result;
        }
    }

    public static class PresetCsv
    {
        public static List<string> ParseLine(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool quoted = false;
            for (int index = 0; index < line.Length; index++)
            {
                char character = line[index];
                if (character == '"')
                {
                    if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                    {
                        current.Append('"');
                        index++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (character == ',' && !quoted)
                {
                    fields.Add(current.ToString());
                    current.Length = 0;
                }
                else
                {
                    current.Append(character);
                }
            }
            fields.Add(current.ToString());
            return fields;
        }

        public static string Encode(string value)
        {
            string text = value == null ? "" : value;
            if (text.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0)
            {
                return text;
            }
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }

    public static class PresetBackup
    {
        public static void Backup(string sourcePath, string appRoot, string prefix)
        {
            if (!File.Exists(sourcePath))
            {
                return;
            }
            string backupDir = Path.Combine(appRoot, "preset_backups");
            Directory.CreateDirectory(backupDir);
            string backupPath = Path.Combine(backupDir,
                prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",
                    CultureInfo.InvariantCulture) + ".csv");
            File.Copy(sourcePath, backupPath, false);
        }
    }
}
