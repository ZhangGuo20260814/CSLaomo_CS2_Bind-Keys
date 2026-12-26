using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cs2BindTool
{
    public static class PresetTransaction
    {
        public static void Save(string appRoot, IList<KeyPreset> keyPresets,
            IList<InstructionChoice> instructions)
        {
            string keyPath = KeyPresetStore.GetPath(appRoot);
            string instructionPath = InstructionPresetStore.GetPath(appRoot);
            byte[] keyBytes = new UTF8Encoding(false).GetBytes(
                KeyPresetStore.Serialize(keyPresets));
            byte[] instructionBytes = new UTF8Encoding(false).GetBytes(
                InstructionPresetStore.Serialize(instructions));

            byte[] originalKey = File.Exists(keyPath)
                ? File.ReadAllBytes(keyPath) : null;
            byte[] originalInstructions = File.Exists(instructionPath)
                ? File.ReadAllBytes(instructionPath) : null;
            string backupDir = Path.Combine(appRoot, "preset_backups");
            Directory.CreateDirectory(backupDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff",
                CultureInfo.InvariantCulture);
            if (originalKey != null)
            {
                string backupPath = Path.Combine(backupDir,
                    "键位预设_" + stamp + ".csv");
                WriteDurable(backupPath, originalKey);
                if (!BytesEqual(File.ReadAllBytes(backupPath), originalKey))
                {
                    throw new IOException("键位预设备份完整性校验失败：" +
                        backupPath);
                }
            }
            if (originalInstructions != null)
            {
                string backupPath = Path.Combine(backupDir,
                    "指令预设_" + stamp + ".csv");
                WriteDurable(backupPath, originalInstructions);
                if (!BytesEqual(File.ReadAllBytes(backupPath),
                    originalInstructions))
                {
                    throw new IOException("指令预设备份完整性校验失败：" +
                        backupPath);
                }
            }

            string keyTemp = Path.Combine(appRoot, ".key_presets_" +
                Guid.NewGuid().ToString("N") + ".tmp");
            string instructionTemp = Path.Combine(appRoot, ".instruction_presets_" +
                Guid.NewGuid().ToString("N") + ".tmp");
            bool keyReplaced = false;
            bool instructionReplaced = false;
            try
            {
                WriteDurable(keyTemp, keyBytes);
                WriteDurable(instructionTemp, instructionBytes);
                if (!BytesEqual(File.ReadAllBytes(keyTemp), keyBytes) ||
                    !BytesEqual(File.ReadAllBytes(instructionTemp), instructionBytes))
                {
                    throw new IOException("预设临时文件完整性校验失败。");
                }

                ReplaceFile(keyTemp, keyPath);
                keyReplaced = true;
                ReplaceFile(instructionTemp, instructionPath);
                instructionReplaced = true;

                PresetLoadResult<KeyPreset> keyCheck = KeyPresetStore.TryLoad(appRoot);
                PresetLoadResult<InstructionChoice> instructionCheck =
                    InstructionPresetStore.TryLoad(appRoot);
                if (!keyCheck.Success || !instructionCheck.Success)
                {
                    throw new IOException("预设保存后的回读校验失败：" +
                        keyCheck.Error + instructionCheck.Error);
                }
            }
            catch (Exception saveError)
            {
                List<Exception> rollbackErrors = new List<Exception>();
                rollbackErrors.Add(saveError);
                if (keyReplaced)
                {
                    TryRestore(keyPath, originalKey, rollbackErrors);
                }
                if (instructionReplaced)
                {
                    TryRestore(instructionPath, originalInstructions,
                        rollbackErrors);
                }
                if (rollbackErrors.Count > 1)
                {
                    throw new IOException(
                        "预设保存失败，且自动回滚未能完整恢复。请从备份目录手工恢复：" +
                        backupDir, new AggregateException(rollbackErrors));
                }
                throw;
            }
            finally
            {
                if (!keyReplaced && File.Exists(keyTemp))
                {
                    TryDelete(keyTemp);
                }
                if (!instructionReplaced && File.Exists(instructionTemp))
                {
                    TryDelete(instructionTemp);
                }
                if (File.Exists(keyTemp))
                {
                    TryDelete(keyTemp);
                }
                if (File.Exists(instructionTemp))
                {
                    TryDelete(instructionTemp);
                }
            }
        }

        private static void ReplaceFile(string temporary, string destination)
        {
            if (File.Exists(destination))
            {
                File.Replace(temporary, destination, null);
            }
            else
            {
                File.Move(temporary, destination);
            }
        }

        private static void TryRestore(string path, byte[] original,
            IList<Exception> errors)
        {
            string temporary = path + ".restore_" +
                Guid.NewGuid().ToString("N");
            try
            {
                if (original == null)
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                    if (File.Exists(path))
                    {
                        throw new IOException("删除新建预设文件后仍检测到该文件：" +
                            path);
                    }
                    return;
                }
                WriteDurable(temporary, original);
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
                if (!BytesEqual(File.ReadAllBytes(path), original))
                {
                    throw new IOException("预设回滚后的内容校验失败：" + path);
                }
            }
            catch (Exception ex)
            {
                errors.Add(new IOException("无法恢复预设文件：" + path, ex));
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    TryDelete(temporary);
                }
            }
        }

        private static void WriteDurable(string path, byte[] bytes)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create,
                FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static bool BytesEqual(byte[] left, byte[] right)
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

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
