using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Cs2BindTool
{
    public sealed class AppPaths
    {
        public string Root { get; private set; }
        public string SettingsFile { get; private set; }
        public string BackupDir { get; private set; }
        public string LastActionFile { get; private set; }
        public string LogFile { get; private set; }

        public AppPaths(string root)
        {
            Root = Path.GetFullPath(root);
            SettingsFile = Path.Combine(Root, "settings.ini");
            BackupDir = Path.Combine(Root, "backups");
            LastActionFile = Path.Combine(Root, "last_action.ini");
            LogFile = Path.Combine(Root, "使用记录.log");
        }

        public static AppPaths ForExecutable()
        {
            return new AppPaths(Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath));
        }
    }

    public sealed class AppSettings
    {
        private readonly AppPaths _paths;

        public string CfgPath { get; set; }

        public AppSettings(AppPaths paths)
        {
            _paths = paths;
            CfgPath = "";
        }

        public static AppSettings Load(AppPaths paths)
        {
            AppSettings settings = new AppSettings(paths);
            if (File.Exists(paths.SettingsFile))
            {
                settings.CfgPath = ReadIniValue(paths.SettingsFile, "CfgPath");
            }
            return settings;
        }

        public void Save()
        {
            Directory.CreateDirectory(_paths.Root);
            StringBuilder text = new StringBuilder();
            text.AppendLine("[CS2一键绑键工具]");
            text.Append("CfgPath=");
            text.AppendLine(CfgPath == null ? "" : CfgPath.Trim());
            WriteAllTextAtomic(_paths.SettingsFile, text.ToString(), false);
        }

        public string GetResolvedCfgPath()
        {
            string value = (CfgPath == null ? "" : CfgPath.Trim());
            if (value.Length == 0)
            {
                return "";
            }

            value = Environment.ExpandEnvironmentVariables(value);
            if (!Path.IsPathRooted(value))
            {
                value = Path.Combine(_paths.Root, value);
            }
            return Path.GetFullPath(value);
        }

        public string GetValidationMessage()
        {
            if (CfgPath == null || CfgPath.Trim().Length == 0)
            {
                return "尚未设置 CFG 文件路径。";
            }

            string resolved;
            try
            {
                resolved = GetResolvedCfgPath();
            }
            catch (Exception ex)
            {
                return "配置路径无效：" + ex.Message;
            }

            if (!File.Exists(resolved))
            {
                return "找不到配置文件：" + resolved;
            }

            if (!string.Equals(Path.GetExtension(resolved), ".cfg", StringComparison.OrdinalIgnoreCase))
            {
                return "配置文件扩展名应为 .cfg。";
            }

            try
            {
                byte[] header = new byte[2];
                using (FileStream peek = new FileStream(resolved, FileMode.Open,
                    FileAccess.Read, FileShare.ReadWrite))
                {
                    int read = peek.Read(header, 0, header.Length);
                    if (read == 2 &&
                        ((header[0] == 0xFF && header[1] == 0xFE) ||
                         (header[0] == 0xFE && header[1] == 0xFF)))
                    {
                        return "不支持 UTF-16 配置文件，请另存为 UTF-8 后再使用。";
                    }
                }
            }
            catch (IOException ex)
            {
                return "无法读取配置文件：" + ex.Message;
            }

            try
            {
                using (FileStream writable = new FileStream(resolved, FileMode.Open,
                    FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    if (!writable.CanWrite)
                    {
                        return "配置文件当前不可写，请取消只读属性或检查权限。";
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                return "配置文件当前不可写，请取消只读属性或检查权限。";
            }
            catch (IOException ex)
            {
                return "配置文件当前无法写入：" + ex.Message;
            }

            try
            {
                Directory.CreateDirectory(_paths.BackupDir);
                string probePath = Path.Combine(_paths.BackupDir,
                    ".write_probe_" + Guid.NewGuid().ToString("N"));
                using (FileStream probe = new FileStream(probePath, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 1,
                    FileOptions.DeleteOnClose))
                {
                    probe.WriteByte((byte)'1');
                    probe.Flush();
                }
            }
            catch (Exception ex)
            {
                return "程序目录中的 backups 无法写入，便携性检查失败：" + ex.Message;
            }

            return "配置已就绪";
        }

        public bool IsValid()
        {
            return string.Equals(GetValidationMessage(), "配置已就绪", StringComparison.Ordinal);
        }

        private static string ReadIniValue(string path, string key)
        {
            try
            {
                string[] lines = File.ReadAllLines(path, new UTF8Encoding(false, false));
                foreach (string sourceLine in lines)
                {
                    string line = sourceLine.Trim();
                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    if (string.Equals(line.Substring(0, separator).Trim(), key,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return line.Substring(separator + 1).Trim();
                    }
                }
            }
            catch
            {
                return "";
            }
            return "";
        }

        internal static void WriteAllTextAtomic(string path, string text, bool withBom)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string temporary = path + ".tmp";
            Encoding encoding = new UTF8Encoding(withBom);
            try
            {
                byte[] bytes = encoding.GetBytes(text);
                using (FileStream stream = new FileStream(temporary,
                    FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try
                    {
                        File.Delete(temporary);
                    }
                    catch
                    {
                    }
                }
            }
        }
    }

    public sealed class InputValidation
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
    }

    public sealed class BindResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string BackupPath { get; set; }
    }

    public sealed class BindingDraft
    {
        public string Key { get; set; }
        public string Command { get; set; }
        public string Description { get; set; }
    }

    public sealed class ExternalModificationException : IOException
    {
        public ExternalModificationException(string message) : base(message)
        {
        }
    }

    public sealed class LastAction
    {
        public string CfgPath { get; set; }
        public long OriginalLength { get; set; }
        public byte[] AppendedBytes { get; set; }
        public string OriginalHash { get; set; }
        public string BackupPath { get; set; }
        public string BackupHash { get; set; }
        public string ResultHash { get; set; }
        public string CreatedAt { get; set; }
    }

    public sealed class BindService
    {
        private readonly AppSettings _settings;
        private readonly AppPaths _paths;
        private readonly Regex _bindPattern;

        public BindService(AppSettings settings, AppPaths paths)
        {
            _settings = settings;
            _paths = paths;
            _bindPattern = new Regex(
                "^\\s*bind\\s+(?:\"(?<quotedKey>[^\"\\r\\n]+)\"|(?<rawKey>[^\\s\\r\\n]+))" +
                "\\s+(?:\"[^\"\\r\\n]*\"|[^\\r\\n]+)",
                RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);
        }

        public InputValidation Validate(string key, string command, string description)
        {
            InputValidation result = new InputValidation();
            key = key == null ? "" : key.Trim();
            command = command == null ? "" : command.Trim();
            description = description == null ? "" : description.Trim();

            if (key.Length == 0)
            {
                return Fail("请选择或输入按键。");
            }
            if (key.IndexOfAny(new char[] { '"', '\r', '\n', '\t' }) >= 0 ||
                key.IndexOf(' ') >= 0)
            {
                return Fail("按键名称不能包含空格、制表符、换行或双引号。");
            }
            if (command.Length == 0)
            {
                return Fail("请输入要执行的 CFG 指令。");
            }
            if (command.IndexOf('\r') >= 0 || command.IndexOf('\n') >= 0)
            {
                return Fail("指令不能包含换行。");
            }
            if (command.IndexOf('"') >= 0)
            {
                return Fail("指令中不能使用双引号，请改成不需要引号的写法。");
            }
            if (description.Length == 0)
            {
                return Fail("请填写说明，说明会加到绑定指令末尾。");
            }
            if (description.IndexOf('\r') >= 0 || description.IndexOf('\n') >= 0)
            {
                return Fail("说明不能包含换行。");
            }
            if (description.Length > 200)
            {
                return Fail("说明过长，请控制在 200 个字符以内。");
            }

            result.IsValid = true;
            result.Message = "可以写入";
            return result;
        }

        public string BuildLine(string key, string command, string description)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "bind \"{0}\" \"{1}\"; //{2}", key.Trim(), command.Trim(), description.Trim());
        }

        public List<string> FindExistingBindings(string key)
        {
            List<string> matches = new List<string>();
            if (!_settings.IsValid())
            {
                return matches;
            }

            string normalizedKey = NormalizeKey(key);
            string[] lines = File.ReadAllLines(_settings.GetResolvedCfgPath(),
                new UTF8Encoding(false, false));
            foreach (string line in lines)
            {
                Match match = _bindPattern.Match(line);
                if (!match.Success)
                {
                    continue;
                }

                string foundKey = match.Groups["quotedKey"].Success
                    ? match.Groups["quotedKey"].Value
                    : match.Groups["rawKey"].Value;
                if (string.Equals(NormalizeKey(foundKey), normalizedKey,
                    StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(line.Trim());
                }
            }
            return matches;
        }

        public BindResult AppendBinding(string key, string command, string description)
        {
            List<BindingDraft> bindings = new List<BindingDraft>();
            bindings.Add(new BindingDraft
            {
                Key = key,
                Command = command,
                Description = description
            });
            return AppendBindings(bindings);
        }

        public BindResult AppendBindings(IList<BindingDraft> bindings)
        {
            BindResult result = new BindResult();
            if (bindings == null || bindings.Count == 0)
            {
                result.Message = "没有可写入的绑定。";
                return result;
            }

            foreach (BindingDraft binding in bindings)
            {
                InputValidation validation = Validate(binding.Key,
                    binding.Command, binding.Description);
                if (!validation.IsValid)
                {
                    result.Message = "按键 " + binding.Key + "：" + validation.Message;
                    return result;
                }
            }

            if (!_settings.IsValid())
            {
                result.Message = _settings.GetValidationMessage();
                return result;
            }

            string cfgPath = _settings.GetResolvedCfgPath();
            string backupPath = null;
            bool configChanged = false;
            bool targetReplaced = false;
            byte[] originalBytes = null;
            byte[] updatedBytes = null;
            string originalHash = "";
            string backupHash = "";
            string resultHash = "";
            try
            {
                originalBytes = File.ReadAllBytes(cfgPath);
                bool hasBom;
                string originalText = DecodeCfgUtf8(originalBytes, out hasBom);
                int replacedCount;
                bool addedNewLine;
                string updatedText = ApplyBindingsToText(originalText, bindings,
                    out replacedCount, out addedNewLine);
                updatedBytes = EncodeCfgUtf8(updatedText, hasBom);
                configChanged = !ByteArraysEqual(originalBytes, updatedBytes);

                if (!configChanged)
                {
                    result.Success = true;
                    result.Message = "当前绑定与 CFG 中已有内容一致，未重复写入。";
                    PortableLog.Write(_paths, "跳过写入", result.Message);
                    return result;
                }

                originalHash = ComputeSha256(originalBytes);
                resultHash = ComputeSha256(updatedBytes);
                Directory.CreateDirectory(_paths.BackupDir);
                backupPath = Path.Combine(_paths.BackupDir,
                    "cfg_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",
                        CultureInfo.InvariantCulture) + ".cfg");
                WriteBytesDurable(backupPath, originalBytes);
                backupHash = ComputeSha256(File.ReadAllBytes(backupPath));

                AtomicReplaceWithHashCheck(cfgPath, originalHash, updatedBytes);
                targetReplaced = true;

                try
                {
                    SaveLastAction(new LastAction
                    {
                        CfgPath = cfgPath,
                        OriginalLength = originalBytes.Length,
                        AppendedBytes = new byte[0],
                        OriginalHash = originalHash,
                        BackupPath = backupPath,
                        BackupHash = backupHash,
                        ResultHash = resultHash,
                        CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",
                            CultureInfo.InvariantCulture)
                    });
                }
                catch (Exception recordError)
                {
                    try
                    {
                        RestoreOriginal(cfgPath, backupPath, originalHash);
                        targetReplaced = false;
                    }
                    catch (Exception restoreError)
                    {
                        result.Message = "绑定已经写入，但撤销记录保存失败，且自动恢复失败。" +
                            "请使用备份恢复：" + backupPath + "。恢复错误：" +
                            restoreError.Message;
                        PortableLog.Write(_paths, "撤销记录失败", result.Message);
                        return result;
                    }

                    throw new IOException("撤销记录保存失败，配置文件已恢复到添加前状态。",
                        recordError);
                }

                PortableLog.Write(_paths, "写入绑定", "共 " + bindings.Count +
                    " 条，替换 " + replacedCount + " 个按键");
                result.Success = true;
                result.BackupPath = backupPath;
                result.Message = "已写入 " + bindings.Count + " 条绑定";
                if (replacedCount > 0)
                {
                    result.Message += "，替换并清理了 " + replacedCount +
                        " 个原有按键的重复绑定";
                }
                if (addedNewLine)
                {
                    result.Message += "，新按键已追加";
                }
                result.Message += "。";
                return result;
            }
            catch (DecoderFallbackException)
            {
                result.Message = "该 CFG 不是有效的 UTF-8 编码，已拒绝写入，原文件未修改。" +
                    "请先用编辑器另存为 UTF-8。";
            }
            catch (ExternalModificationException ex)
            {
                result.Message = ex.Message;
            }
            catch (UnauthorizedAccessException)
            {
                result.Message = "没有权限修改配置文件。请检查文件是否只读，或换一个可写路径。";
            }
            catch (IOException ex)
            {
                if (targetReplaced)
                {
                    try
                    {
                        RestoreOriginal(cfgPath, backupPath, originalHash);
                        targetReplaced = false;
                    }
                    catch (Exception restoreError)
                    {
                        result.Message = "写入失败且自动恢复失败。请使用备份恢复：" +
                            backupPath + "。恢复错误：" + restoreError.Message;
                        PortableLog.Write(_paths, "回滚失败", result.Message);
                        return result;
                    }
                }
                result.Message = "写入失败：" + ex.Message;
            }
            catch (Exception ex)
            {
                if (targetReplaced)
                {
                    try
                    {
                        RestoreOriginal(cfgPath, backupPath, originalHash);
                    }
                    catch (Exception restoreError)
                    {
                        result.Message = "操作失败且自动恢复失败。请使用备份恢复：" +
                            backupPath + "。恢复错误：" + restoreError.Message;
                        PortableLog.Write(_paths, "回滚失败", result.Message);
                        return result;
                    }
                }
                result.Message = "操作失败：" + ex.Message;
            }

            PortableLog.Write(_paths, "写入失败", result.Message);
            return result;
        }

        private string ApplyBindingsToText(string originalText,
            IList<BindingDraft> bindings, out int replacedKeyCount,
            out bool addedNewLine)
        {
            string lineEnding = DetectLineEnding(originalText);
            bool endedWithLineBreak = originalText.EndsWith("\n",
                StringComparison.Ordinal) || originalText.EndsWith("\r",
                StringComparison.Ordinal);
            string[] split = Regex.Split(originalText, "\r\n|\n|\r");
            List<string> lines = new List<string>();
            if (!(split.Length == 1 && split[0].Length == 0))
            {
                lines.AddRange(split);
            }
            bool trailingEmpty = lines.Count > 0 &&
                lines[lines.Count - 1].Length == 0 && endedWithLineBreak;
            if (trailingEmpty)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            HashSet<string> processedKeys = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            HashSet<int> removeIndexes = new HashSet<int>();
            replacedKeyCount = 0;
            addedNewLine = false;
            foreach (BindingDraft binding in bindings)
            {
                string normalized = NormalizeKey(binding.Key);
                if (!processedKeys.Add(normalized))
                {
                    continue;
                }

                List<int> matchingIndexes = new List<int>();
                for (int index = 0; index < lines.Count; index++)
                {
                    string boundKey = GetBindingKey(lines[index]);
                    if (boundKey != null &&
                        string.Equals(NormalizeKey(boundKey), normalized,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        matchingIndexes.Add(index);
                    }
                }

                string newLine = BuildLine(binding.Key, binding.Command,
                    binding.Description);
                if (matchingIndexes.Count > 0)
                {
                    int target = matchingIndexes[matchingIndexes.Count - 1];
                    lines[target] = newLine;
                    for (int index = 0; index < matchingIndexes.Count - 1; index++)
                    {
                        removeIndexes.Add(matchingIndexes[index]);
                    }
                    replacedKeyCount++;
                }
                else
                {
                    lines.Add(newLine);
                    addedNewLine = true;
                }
            }

            List<string> finalLines = new List<string>();
            for (int index = 0; index < lines.Count; index++)
            {
                if (!removeIndexes.Contains(index))
                {
                    finalLines.Add(lines[index]);
                }
            }
            StringBuilder result = new StringBuilder();
            result.Append(string.Join(lineEnding, finalLines));
            if (endedWithLineBreak || addedNewLine)
            {
                result.Append(lineEnding);
            }
            return result.ToString();
        }

        private string GetBindingKey(string line)
        {
            Match match = _bindPattern.Match(line);
            if (!match.Success)
            {
                return null;
            }
            return match.Groups["quotedKey"].Success
                ? match.Groups["quotedKey"].Value
                : match.Groups["rawKey"].Value;
        }

        private static string DetectLineEnding(string text)
        {
            if (text.IndexOf("\r\n", StringComparison.Ordinal) >= 0)
            {
                return "\r\n";
            }
            if (text.IndexOf("\r", StringComparison.Ordinal) >= 0 &&
                text.IndexOf("\n", StringComparison.Ordinal) < 0)
            {
                return "\r";
            }
            return "\n";
        }

        private static bool ByteArraysEqual(byte[] left, byte[] right)
        {
            if (left.Length != right.Length)
            {
                return false;
            }
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                {
                    return false;
                }
            }
            return true;
        }

        private static string ComputeSha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data))
                    .Replace("-", "").ToLowerInvariant();
            }
        }

        private static void WriteBytesDurable(string path, byte[] bytes)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create,
                FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        internal static void AtomicReplaceWithHashCheck(string path,
            string expectedOriginalHash, byte[] newBytes)
        {
            string currentHash = ComputeSha256(File.ReadAllBytes(path));
            if (!string.Equals(currentHash, expectedOriginalHash,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ExternalModificationException(
                    "CFG 在读取后被其他程序修改，已取消写入，未覆盖外部修改。");
            }

            string directory = Path.GetDirectoryName(path);
            string temporary = Path.Combine(directory,
                "." + Path.GetFileName(path) + ".tmp_" +
                Guid.NewGuid().ToString("N"));
            try
            {
                WriteBytesDurable(temporary, newBytes);
                if (!string.Equals(ComputeSha256(File.ReadAllBytes(temporary)),
                    ComputeSha256(newBytes), StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException("临时文件完整性校验失败。");
                }
                string beforeReplaceHash = ComputeSha256(File.ReadAllBytes(path));
                if (!string.Equals(beforeReplaceHash, expectedOriginalHash,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new ExternalModificationException(
                        "CFG 在写入前再次被外部修改，已取消替换。");
                }
                File.Replace(temporary, path, null);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try
                    {
                        File.Delete(temporary);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static void RestoreOriginal(string cfgPath, string backupPath,
            string expectedOriginalHash)
        {
            if (string.IsNullOrEmpty(backupPath) || !File.Exists(backupPath))
            {
                throw new FileNotFoundException("原始备份不存在，无法恢复。", backupPath);
            }
            byte[] backupBytes = File.ReadAllBytes(backupPath);
            string backupHash = ComputeSha256(backupBytes);
            if (!string.Equals(backupHash, expectedOriginalHash,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("原始备份哈希校验失败，拒绝使用损坏的备份恢复。");
            }

            string directory = Path.GetDirectoryName(cfgPath);
            string temporary = Path.Combine(directory,
                "." + Path.GetFileName(cfgPath) + ".restore_" +
                Guid.NewGuid().ToString("N"));
            try
            {
                WriteBytesDurable(temporary, backupBytes);
                File.Replace(temporary, cfgPath, null);
                string restoredHash = ComputeSha256(File.ReadAllBytes(cfgPath));
                if (!string.Equals(restoredHash, expectedOriginalHash,
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new IOException("配置文件恢复后的哈希校验失败。");
                }
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try
                    {
                        File.Delete(temporary);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static string DecodeCfgUtf8(byte[] bytes, out bool hasBom)
        {
            if (bytes.Length >= 2 &&
                ((bytes[0] == 0xFF && bytes[1] == 0xFE) ||
                 (bytes[0] == 0xFE && bytes[1] == 0xFF)))
            {
                throw new DecoderFallbackException("不支持 UTF-16 配置文件。");
            }

            hasBom = bytes.Length >= 3 && bytes[0] == 0xEF &&
                bytes[1] == 0xBB && bytes[2] == 0xBF;
            int offset = hasBom ? 3 : 0;
            return new UTF8Encoding(false, true).GetString(bytes, offset,
                bytes.Length - offset);
        }

        private static byte[] EncodeCfgUtf8(string text, bool withBom)
        {
            byte[] content = new UTF8Encoding(false).GetBytes(text);
            if (!withBom)
            {
                return content;
            }
            byte[] result = new byte[content.Length + 3];
            result[0] = 0xEF;
            result[1] = 0xBB;
            result[2] = 0xBF;
            Buffer.BlockCopy(content, 0, result, 3, content.Length);
            return result;
        }

        public bool CanUndo()
        {
            LastAction action = LoadLastAction();
            if (action == null || !_settings.IsValid())
            {
                return false;
            }

            string cfgPath = _settings.GetResolvedCfgPath();
            if (!string.Equals(cfgPath, action.CfgPath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                byte[] current = File.ReadAllBytes(cfgPath);
                if (!string.IsNullOrEmpty(action.BackupPath) &&
                    !string.IsNullOrEmpty(action.ResultHash))
                {
                    if (!File.Exists(action.BackupPath) ||
                        !string.Equals(ComputeSha256(current), action.ResultHash,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                    if (string.IsNullOrEmpty(action.BackupHash))
                    {
                        return false;
                    }
                    return string.Equals(
                        ComputeSha256(File.ReadAllBytes(action.BackupPath)),
                        action.BackupHash, StringComparison.OrdinalIgnoreCase);
                }
                if (current.Length < action.OriginalLength ||
                    current.Length != action.OriginalLength +
                        action.AppendedBytes.Length)
                {
                    return false;
                }
                return TailEquals(current, action.AppendedBytes);
            }
            catch
            {
                return false;
            }
        }

        public BindResult UndoLast()
        {
            BindResult result = new BindResult();
            LastAction action = LoadLastAction();
            if (action == null)
            {
                result.Message = "没有可撤销的添加记录。";
                return result;
            }
            if (!CanUndo())
            {
                result.Message = "配置文件在添加后被修改过，已停止自动撤销。可在 backups 文件夹中恢复备份。";
                return result;
            }

            string cfgPath = _settings.GetResolvedCfgPath();
            try
            {
                Directory.CreateDirectory(_paths.BackupDir);
                string backupPath = Path.Combine(_paths.BackupDir,
                    "cfg_撤销前_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",
                        CultureInfo.InvariantCulture) + ".cfg");
                WriteBytesDurable(backupPath, File.ReadAllBytes(cfgPath));

                if (!string.IsNullOrEmpty(action.BackupPath) &&
                    File.Exists(action.BackupPath))
                {
                    byte[] restoreBytes = File.ReadAllBytes(action.BackupPath);
                    if (!string.Equals(ComputeSha256(restoreBytes),
                        action.BackupHash, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Message = "备份文件哈希校验失败，已停止撤销。";
                        return result;
                    }
                    AtomicReplaceWithHashCheck(cfgPath, action.ResultHash,
                        restoreBytes);
                    string restoredHash = ComputeSha256(File.ReadAllBytes(cfgPath));
                    if (!string.IsNullOrEmpty(action.OriginalHash) &&
                        !string.Equals(restoredHash, action.OriginalHash,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        result.Message = "撤销后的配置哈希校验失败，撤销记录已保留。";
                        return result;
                    }
                }
                else
                {
                    using (FileStream stream = new FileStream(cfgPath, FileMode.Open,
                        FileAccess.Write, FileShare.Read))
                    {
                        stream.SetLength(action.OriginalLength);
                        stream.Flush();
                    }
                }

                ClearLastAction();
                PortableLog.Write(_paths, "撤销添加", "已移除 " + action.CreatedAt + " 添加的绑定");
                result.Success = true;
                result.BackupPath = backupPath;
                result.Message = "已撤销上一次添加。";
                return result;
            }
            catch (Exception ex)
            {
                result.Message = "撤销失败：" + ex.Message;
                PortableLog.Write(_paths, "撤销失败", result.Message);
                return result;
            }
        }

        private void SaveLastAction(LastAction action)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("[LastAction]");
            text.Append("CfgPath=");
            text.AppendLine(action.CfgPath);
            text.Append("OriginalLength=");
            text.AppendLine(action.OriginalLength.ToString(CultureInfo.InvariantCulture));
            text.Append("AppendedBase64=");
            text.AppendLine(Convert.ToBase64String(action.AppendedBytes));
            text.Append("OriginalHash=");
            text.AppendLine(action.OriginalHash);
            text.Append("BackupPath=");
            text.AppendLine(action.BackupPath);
            text.Append("BackupHash=");
            text.AppendLine(action.BackupHash);
            text.Append("ResultHash=");
            text.AppendLine(action.ResultHash);
            text.Append("CreatedAt=");
            text.AppendLine(action.CreatedAt);
            AppSettings.WriteAllTextAtomic(_paths.LastActionFile, text.ToString(), false);
        }

        private LastAction LoadLastAction()
        {
            try
            {
                if (!File.Exists(_paths.LastActionFile))
                {
                    return null;
                }

                string cfgPath = "";
                string lengthText = "";
                string base64 = "";
                string originalHash = "";
                string backupPath = "";
                string backupHash = "";
                string resultHash = "";
                string createdAt = "";
                string[] lines = File.ReadAllLines(_paths.LastActionFile,
                    new UTF8Encoding(false, false));
                foreach (string sourceLine in lines)
                {
                    string line = sourceLine.Trim();
                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string name = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();
                    if (string.Equals(name, "CfgPath", StringComparison.OrdinalIgnoreCase))
                    {
                        cfgPath = value;
                    }
                    else if (string.Equals(name, "OriginalLength", StringComparison.OrdinalIgnoreCase))
                    {
                        lengthText = value;
                    }
                    else if (string.Equals(name, "AppendedBase64", StringComparison.OrdinalIgnoreCase))
                    {
                        base64 = value;
                    }
                    else if (string.Equals(name, "OriginalHash", StringComparison.OrdinalIgnoreCase))
                    {
                        originalHash = value;
                    }
                    else if (string.Equals(name, "BackupPath", StringComparison.OrdinalIgnoreCase))
                    {
                        backupPath = value;
                    }
                    else if (string.Equals(name, "BackupHash", StringComparison.OrdinalIgnoreCase))
                    {
                        backupHash = value;
                    }
                    else if (string.Equals(name, "ResultHash", StringComparison.OrdinalIgnoreCase))
                    {
                        resultHash = value;
                    }
                    else if (string.Equals(name, "CreatedAt", StringComparison.OrdinalIgnoreCase))
                    {
                        createdAt = value;
                    }
                }

                long originalLength;
                if (cfgPath.Length == 0 ||
                    (base64.Length == 0 && backupPath.Length == 0) ||
                    !long.TryParse(lengthText, NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out originalLength))
                {
                    return null;
                }

                return new LastAction
                {
                    CfgPath = cfgPath,
                    OriginalLength = originalLength,
                    AppendedBytes = Convert.FromBase64String(base64),
                    OriginalHash = originalHash,
                    BackupPath = backupPath,
                    BackupHash = backupHash,
                    ResultHash = resultHash,
                    CreatedAt = createdAt
                };
            }
            catch
            {
                return null;
            }
        }

        private void ClearLastAction()
        {
            AppSettings.WriteAllTextAtomic(_paths.LastActionFile,
                "[LastAction]\r\n", false);
        }

        private static bool TailEquals(byte[] complete, byte[] tail)
        {
            if (complete.Length < tail.Length)
            {
                return false;
            }
            int offset = complete.Length - tail.Length;
            for (int index = 0; index < tail.Length; index++)
            {
                if (complete[offset + index] != tail[index])
                {
                    return false;
                }
            }
            return true;
        }

        private static string NormalizeKey(string key)
        {
            string normalized = key == null ? "" : key.Trim().ToLowerInvariant();
            if (normalized == "undefined")
            {
                return "scancode53";
            }
            if (normalized == "shift")
            {
                return "lshift";
            }
            if (normalized == "ctrl")
            {
                return "lctrl";
            }
            if (normalized == "alt")
            {
                return "lalt";
            }
            if (normalized == ";")
            {
                return "semicolon";
            }
            return normalized;
        }

        private static InputValidation Fail(string message)
        {
            return new InputValidation { IsValid = false, Message = message };
        }
    }

    public static class PortableLog
    {
        public static void Write(AppPaths paths, string action, string detail)
        {
            try
            {
                string line = string.Format(CultureInfo.InvariantCulture,
                    "[{0}] {1} | {2}{3}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                    action == null ? "" : action,
                    detail == null ? "" : detail.Replace("\r", " ").Replace("\n", " "),
                    Environment.NewLine);
                File.AppendAllText(paths.LogFile, line, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static string ReadTail(AppPaths paths, int maximumLines)
        {
            try
            {
                if (!File.Exists(paths.LogFile))
                {
                    return "";
                }
                string[] lines = File.ReadAllLines(paths.LogFile,
                    new UTF8Encoding(false, false));
                int start = Math.Max(0, lines.Length - maximumLines);
                StringBuilder text = new StringBuilder();
                for (int index = start; index < lines.Length; index++)
                {
                    text.AppendLine(lines[index]);
                }
                return text.ToString();
            }
            catch
            {
                return "";
            }
        }
    }
}
