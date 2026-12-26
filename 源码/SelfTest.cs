using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Cs2BindTool
{
    internal static class SelfTest
    {
        public static int Run()
        {
            AppPaths appPaths = AppPaths.ForExecutable();
            string testRoot = Path.Combine(appPaths.Root,
                "_自测_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));
            StringBuilder report = new StringBuilder();
            int passed = 0;
            int failed = 0;

            try
            {
                Directory.CreateDirectory(testRoot);
                AppPaths paths = new AppPaths(testRoot);
                AppSettings settings = new AppSettings(paths);
                string cfgPath = Path.Combine(testRoot, "autoexec.cfg");
                string originalText = "alias +test slot3\nalias \"refund\" \"sellback 0;\"\n";
                File.WriteAllText(cfgPath, originalText, new UTF8Encoding(false));
                settings.CfgPath = cfgPath;
                settings.Save();
                KeyPresetStore.Save(testRoot, KeyPresetStore.EnsureDefaults(
                    testRoot, new List<KeyPreset>()));
                List<InstructionChoice> selfTestInstructions =
                    Catalog.CreateInstructions();
                selfTestInstructions.Add(new InstructionChoice
                {
                    Category = "显示类",
                    SubCategory = "测试",
                    Command = "cl_showpos 0",
                    Description = "关闭坐标、视角和速度显示",
                    Condition = "测试",
                    Risk = "常规",
                    Enabled = true
                });
                selfTestInstructions.Add(new InstructionChoice
                {
                    Category = "显示类",
                    SubCategory = "测试",
                    Command = "cl_showpos 1",
                    Description = "显示坐标、视角和速度",
                    Condition = "测试",
                    Risk = "常规",
                    Enabled = true
                });
                InstructionPresetStore.Save(testRoot, selfTestInstructions);

                AppSettings loaded = AppSettings.Load(paths);
                Assert(loaded.IsValid(), "设置保存后可重新载入并识别有效路径",
                    report, ref passed, ref failed);

                BindService service = new BindService(loaded, paths);
                InputValidation invalidQuote = service.Validate("KP_1",
                    "say \"hello\"", "测试");
                Assert(!invalidQuote.IsValid, "拒绝会破坏 bind 语法的双引号指令",
                    report, ref passed, ref failed);
                InputValidation emptyDescription = service.Validate("KP_1",
                    "buy rifle0", "");
                Assert(!emptyDescription.IsValid, "说明为空时拒绝写入",
                    report, ref passed, ref failed);
                InputValidation valid = service.Validate("KP_1",
                    "buy rifle0", "小键盘1买第一把步枪");
                Assert(valid.IsValid, "正常按键、指令、说明通过校验",
                    report, ref passed, ref failed);
                List<KeyChoice> keyChoices = Catalog.CreateKeys();
                List<InstructionChoice> instructionChoices = Catalog.CreateInstructions();
                string resolvedKey = Catalog.ResolveKeyText(keyChoices,
                    "KP_2  ·  小键盘 2");
                string resolvedCommand = Catalog.ResolveInstructionText(
                    instructionChoices,
                    "say .nobots  ·  请求删除所有机器人");
                string automaticDescription = Catalog.BuildAutomaticDescription(
                    keyChoices, instructionChoices,
                    "KP_2  ·  小键盘 2",
                    "say .nobots  ·  请求删除所有机器人");
                string exactLine = service.BuildLine(resolvedKey, resolvedCommand,
                    automaticDescription);
                Assert(string.Equals(exactLine,
                    "bind \"KP_2\" \"say .nobots\"; //小键盘 2 请求删除所有机器人",
                    StringComparison.Ordinal),
                    "下拉显示文字与自动说明生成正确",
                    report, ref passed, ref failed);

                KeyboardPicker keyboard = new KeyboardPicker();
                string selectedByKeyboard = "";
                keyboard.SelectedKeyChanged += delegate
                {
                    selectedByKeyboard = keyboard.SelectedToken;
                };
                bool keyboardSelected = keyboard.SelectToken("KP_2");
                Assert(keyboardSelected &&
                    string.Equals(selectedByKeyboard, "KP_2", StringComparison.Ordinal),
                    "键盘点击事件返回真实按键名",
                    report, ref passed, ref failed);

                MouseKeyStrip mouseStrip = new MouseKeyStrip();
                string selectedByMouse = "";
                mouseStrip.SelectedKeyChanged += delegate
                {
                    selectedByMouse = mouseStrip.SelectedToken;
                };
                bool mouseSelected = mouseStrip.SelectToken("MOUSE4");
                Assert(mouseSelected &&
                    string.Equals(selectedByMouse, "MOUSE4", StringComparison.Ordinal),
                    "鼠标键点击事件返回真实按键名",
                    report, ref passed, ref failed);
                KeyChoice wheelClick = Catalog.FindKeyChoice(Catalog.CreateKeys(),
                    "MOUSE3");
                Assert(wheelClick != null &&
                    string.Equals(wheelClick.Description, "滚轮按下",
                        StringComparison.Ordinal),
                    "滚轮按下按键名称正确",
                    report, ref passed, ref failed);

                using (MainForm categoryForm = new MainForm(paths))
                {
                    categoryForm.Show();
                    Application.DoEvents();
                    string categoryDiagnostic = categoryForm.RunCategoryMenuDiagnostic();
                    Assert(string.Equals(categoryDiagnostic, "OK", StringComparison.Ordinal),
                        "分类菜单切换无异常 | " + categoryDiagnostic,
                        report, ref passed, ref failed);
                    Assert(categoryForm.RunInstructionSearchSelfCheck(),
                        "主界面关键词搜索可匹配英文和中文",
                        report, ref passed, ref failed);
                    string toggleDiagnostic =
                        categoryForm.RunToggleButtonDiagnostic();
                    Assert(string.Equals(toggleDiagnostic, "OK",
                        StringComparison.Ordinal),
                        "循环切换可生成并恢复指令 | " + toggleDiagnostic,
                        report, ref passed, ref failed);
                    string commandFirst = categoryForm.RunCommandFirstDiagnostic();
                    Assert(string.Equals(commandFirst, "OK", StringComparison.Ordinal),
                        "先选指令再选按键不会清空指令 | " + commandFirst,
                        report, ref passed, ref failed);
                    categoryForm.Close();
                }

                BindResult first = service.AppendBinding("KP_1",
                    "buy rifle0", "小键盘1买第一把步枪");
                Assert(first.Success, "可追加绑定到临时配置",
                    report, ref passed, ref failed);
                byte[] afterAppend = File.ReadAllBytes(cfgPath);
                string appendedText = new UTF8Encoding(false, false).GetString(afterAppend);
                Assert(appendedText.StartsWith(originalText, StringComparison.Ordinal),
                    "追加操作完整保留原文件内容",
                    report, ref passed, ref failed);
                Assert(appendedText.Contains(
                    "bind \"KP_1\" \"buy rifle0\"; //小键盘1买第一把步枪"),
                    "写入行包含指定指令与中文说明",
                    report, ref passed, ref failed);
                Assert(service.FindExistingBindings("KP_1").Count == 1,
                    "能识别同一按键的已有绑定",
                    report, ref passed, ref failed);
                Assert(File.Exists(first.BackupPath),
                    "写入前备份文件真实存在",
                    report, ref passed, ref failed);

                BindResult noChange = service.AppendBinding("KP_1",
                    "buy rifle0", "小键盘1买第一把步枪");
                Assert(noChange.Success && noChange.BackupPath == null &&
                    service.CanUndo(),
                    "相同绑定重复写入不覆盖撤销记录",
                    report, ref passed, ref failed);

                BindResult undo = service.UndoLast();
                Assert(undo.Success, "可撤销临时文件中的上一次添加",
                    report, ref passed, ref failed);
                string restored = File.ReadAllText(cfgPath,
                    new UTF8Encoding(false, false));
                Assert(string.Equals(originalText, restored, StringComparison.Ordinal),
                    "撤销后临时配置逐字恢复",
                    report, ref passed, ref failed);
                Assert(!service.CanUndo(), "撤销后不再重复提供同一撤销记录",
                    report, ref passed, ref failed);

                string crlfPath = Path.Combine(testRoot, "autoexec_crlf.cfg");
                string crlfOriginal =
                    "alias +pwa_fn \"pwa_fn_down\"\r\n" +
                    "bind \"F2\" \"vote option2\"; //反对票\r\n";
                File.WriteAllText(crlfPath, crlfOriginal, new UTF8Encoding(false));
                AppSettings crlfSettings = new AppSettings(paths);
                crlfSettings.CfgPath = crlfPath;
                BindService crlfService = new BindService(crlfSettings, paths);
                BindResult crlfAppend = crlfService.AppendBinding("KP_2",
                    "buy rifle1", "步枪第2个槽");
                string crlfText = File.ReadAllText(crlfPath,
                    new UTF8Encoding(false, false));
                Assert(crlfAppend.Success &&
                    crlfText.StartsWith(crlfOriginal, StringComparison.Ordinal) &&
                    crlfText.IndexOf("\r\nbind \"KP_2\"", StringComparison.Ordinal) >= 0,
                    "CRLF 换行风格保持", report, ref passed, ref failed);

                File.AppendAllText(crlfPath, "//外部修改\r\n", new UTF8Encoding(false));
                Assert(!crlfService.CanUndo(),
                    "外部修改后拒绝撤销", report, ref passed, ref failed);

                string noNewlinePath = Path.Combine(testRoot, "autoexec_no_newline.cfg");
                string noNewlineOriginal = "bind \"F3\" \"toggleconsole\"; //控制台";
                File.WriteAllText(noNewlinePath, noNewlineOriginal,
                    new UTF8Encoding(false));
                AppSettings noNewlineSettings = new AppSettings(paths);
                noNewlineSettings.CfgPath = noNewlinePath;
                BindService noNewlineService = new BindService(noNewlineSettings, paths);
                BindResult noNewlineResult = noNewlineService.AppendBinding("KP_3",
                    "buy smokegrenade", "购买烟雾弹");
                string noNewlineText = File.ReadAllText(noNewlinePath,
                    new UTF8Encoding(false, false));
                Assert(noNewlineResult.Success &&
                    noNewlineText.StartsWith(noNewlineOriginal + "\nbind ",
                        StringComparison.Ordinal),
                    "原文件末尾无换行时自动补行", report, ref passed, ref failed);

                string aliasPath = Path.Combine(testRoot, "autoexec_alias.cfg");
                File.WriteAllText(aliasPath,
                    "bind \"scancode53\" \"toggleconsole\"; //控制台\n",
                    new UTF8Encoding(false));
                AppSettings aliasSettings = new AppSettings(paths);
                aliasSettings.CfgPath = aliasPath;
                BindService aliasService = new BindService(aliasSettings, paths);
                Assert(aliasService.FindExistingBindings("undefined").Count == 1,
                    "波浪键别名按同一按键识别", report, ref passed, ref failed);

                string semicolonPath = Path.Combine(testRoot, "autoexec_semicolon.cfg");
                File.WriteAllText(semicolonPath,
                    "bind \";\" \"say .drop\"; //发刀\n",
                    new UTF8Encoding(false));
                AppSettings semicolonSettings = new AppSettings(paths);
                semicolonSettings.CfgPath = semicolonPath;
                BindService semicolonService = new BindService(semicolonSettings, paths);
                Assert(semicolonService.FindExistingBindings("semicolon").Count == 1,
                    "分号键使用统一代码 semicolon",
                    report, ref passed, ref failed);

                string bomPath = Path.Combine(testRoot, "autoexec_bom.cfg");
                byte[] bomPrefix = new byte[] { 0xEF, 0xBB, 0xBF };
                byte[] bomContent = new UTF8Encoding(false).GetBytes(
                    "alias bom_test \"slot1\"\n");
                byte[] bomOriginal = new byte[bomPrefix.Length + bomContent.Length];
                Buffer.BlockCopy(bomPrefix, 0, bomOriginal, 0, bomPrefix.Length);
                Buffer.BlockCopy(bomContent, 0, bomOriginal, bomPrefix.Length,
                    bomContent.Length);
                File.WriteAllBytes(bomPath, bomOriginal);
                AppSettings bomSettings = new AppSettings(paths);
                bomSettings.CfgPath = bomPath;
                BindService bomService = new BindService(bomSettings, paths);
                BindResult bomResult = bomService.AppendBinding("KP_5",
                    "buy flashbang", "小键盘 5 购买闪光弹");
                byte[] bomAfter = File.ReadAllBytes(bomPath);
                Assert(bomResult.Success && bomAfter.Length > 3 &&
                    bomAfter[0] == 0xEF && bomAfter[1] == 0xBB &&
                    bomAfter[2] == 0xBF,
                    "UTF-8 BOM 写入后保持",
                    report, ref passed, ref failed);

                string invalidPath = Path.Combine(testRoot, "autoexec_invalid_utf8.cfg");
                byte[] invalidBytes = new byte[] { 0xC3, 0x28, 0x0A };
                File.WriteAllBytes(invalidPath, invalidBytes);
                AppSettings invalidSettings = new AppSettings(paths);
                invalidSettings.CfgPath = invalidPath;
                BindService invalidService = new BindService(invalidSettings, paths);
                BindResult invalidResult = invalidService.AppendBinding("KP_6",
                    "buy vest", "小键盘 6 购买防弹衣");
                Assert(!invalidResult.Success &&
                    BytesEqual(File.ReadAllBytes(invalidPath), invalidBytes),
                    "非 UTF-8 文件被拒绝且原文件不变",
                    report, ref passed, ref failed);

                string corruptBackupPath = Path.Combine(testRoot, "autoexec_bad_backup.cfg");
                File.WriteAllText(corruptBackupPath, "alias original \"slot2\"\n",
                    new UTF8Encoding(false));
                AppSettings corruptBackupSettings = new AppSettings(paths);
                corruptBackupSettings.CfgPath = corruptBackupPath;
                BindService corruptBackupService = new BindService(
                    corruptBackupSettings, paths);
                BindResult corruptBackupResult = corruptBackupService.AppendBinding(
                    "KP_7", "buy taser", "小键盘 7 购买电击枪");
                File.WriteAllBytes(corruptBackupResult.BackupPath, new byte[] { 1, 2, 3 });
                Assert(!corruptBackupService.CanUndo() &&
                    !corruptBackupService.UndoLast().Success,
                    "备份损坏时拒绝撤销",
                    report, ref passed, ref failed);

                string racePath = Path.Combine(testRoot, "autoexec_race.cfg");
                byte[] raceOriginal = new UTF8Encoding(false).GetBytes(
                    "alias race_test \"slot3\"\n");
                File.WriteAllBytes(racePath, raceOriginal);
                bool externalGuard;
                try
                {
                    BindService.AtomicReplaceWithHashCheck(racePath,
                        "not-the-original-hash",
                        new UTF8Encoding(false).GetBytes("bind \"F4\" \"noclip\";\n"));
                    externalGuard = false;
                }
                catch (ExternalModificationException)
                {
                    externalGuard = true;
                }
                Assert(externalGuard &&
                    BytesEqual(File.ReadAllBytes(racePath), raceOriginal),
                    "外部修改检测阻止覆盖",
                    report, ref passed, ref failed);

                string corruptPresetRoot = Path.Combine(testRoot, "bad_presets");
                Directory.CreateDirectory(corruptPresetRoot);
                File.WriteAllBytes(KeyPresetStore.GetPath(corruptPresetRoot),
                    new byte[] { 0xFF, 0x81, 0x0A });
                File.WriteAllText(InstructionPresetStore.GetPath(corruptPresetRoot),
                    "分类,子分类,指令,中文说明\n坏数据\n",
                    new UTF8Encoding(false));
                PresetLoadResult<KeyPreset> badKeyResult =
                    KeyPresetStore.TryLoad(corruptPresetRoot);
                PresetLoadResult<InstructionChoice> badInstructionResult =
                    InstructionPresetStore.TryLoad(corruptPresetRoot);
                Assert(!badKeyResult.Success && !badInstructionResult.Success,
                    "损坏预设文件返回具体错误而不崩溃",
                    report, ref passed, ref failed);

                string transactionRoot = Path.Combine(testRoot, "preset_transaction");
                Directory.CreateDirectory(transactionRoot);
                List<KeyPreset> transactionKeyOriginal = new List<KeyPreset>();
                transactionKeyOriginal.Add(new KeyPreset
                {
                    FixedCode = "KP_2",
                    Key = "KP_2",
                    KeyLabel = "小键盘 2",
                    KeyCode = "KP_2",
                    Enabled = true,
                    SortOrder = 1
                });
                List<InstructionChoice> transactionInstructionOriginal =
                    new List<InstructionChoice>();
                transactionInstructionOriginal.Add(new InstructionChoice
                {
                    Category = "操作类",
                    SubCategory = "测试",
                    Command = "say .nobots",
                    Description = "请求删除所有机器人",
                    Condition = "测试",
                    Risk = "常规",
                    Source = "测试",
                    Enabled = true
                });
                PresetTransaction.Save(transactionRoot, transactionKeyOriginal,
                    transactionInstructionOriginal);
                byte[] keyBeforeFailure = File.ReadAllBytes(
                    KeyPresetStore.GetPath(transactionRoot));
                byte[] instructionBeforeFailure = File.ReadAllBytes(
                    InstructionPresetStore.GetPath(transactionRoot));
                List<KeyPreset> transactionKeyChanged =
                    new List<KeyPreset>(transactionKeyOriginal);
                transactionKeyChanged[0].KeyCode = "KP_8";
                List<InstructionChoice> transactionInstructionChanged =
                    new List<InstructionChoice>(transactionInstructionOriginal);
                transactionInstructionChanged.Add(new InstructionChoice
                {
                    Category = "操作类",
                    SubCategory = "测试",
                    Command = "buy rifle0",
                    Description = "购买步枪",
                    Condition = "测试",
                    Risk = "常规",
                    Source = "测试",
                    Enabled = true
                });
                bool transactionRolledBack = false;
                using (FileStream lockedInstruction = new FileStream(
                    InstructionPresetStore.GetPath(transactionRoot),
                    FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    try
                    {
                        PresetTransaction.Save(transactionRoot,
                            transactionKeyChanged, transactionInstructionChanged);
                    }
                    catch
                    {
                        transactionRolledBack = true;
                    }
                }
                Assert(transactionRolledBack &&
                    BytesEqual(File.ReadAllBytes(KeyPresetStore.GetPath(
                        transactionRoot)), keyBeforeFailure) &&
                    BytesEqual(File.ReadAllBytes(
                        InstructionPresetStore.GetPath(transactionRoot)),
                        instructionBeforeFailure),
                    "双预设保存失败时整体回滚",
                    report, ref passed, ref failed);

                List<InstructionChoice> localPresets =
                    InstructionPresetStore.Load(appPaths.Root);
                Assert(localPresets.Count >= 150 &&
                    InstructionPresetStore.GetCategories(localPresets).Contains("购买类") &&
                    InstructionPresetStore.GetCategories(localPresets).Contains("Demo类"),
                    "本地指令预设与分类可加载", report, ref passed, ref failed);
                List<InstructionChoice> buySearch = Catalog.Search(localPresets, "bu");
                List<InstructionChoice> rifleSearch = Catalog.Search(localPresets, "步枪");
                Assert(buySearch.Count >= 2 &&
                    HasCommand(buySearch, "buy midtier2") &&
                    HasCommand(buySearch, "buy rifle4") &&
                    rifleSearch.Count >= 1 &&
                    HasCommand(rifleSearch, "buy rifle4"),
                    "指令搜索支持英文和中文模糊匹配",
                    report, ref passed, ref failed);
                ToggleCommandResult twoStateToggle =
                    ToggleCommandBuilder.TryBuild("cl_showpos 0", localPresets);
                ToggleCommandResult threeStateToggle =
                    ToggleCommandBuilder.TryBuild("sv_infinite_ammo 1",
                        localPresets);
                ToggleCommandResult fixedValueToggle =
                    ToggleCommandBuilder.TryBuild("mp_startmoney 16000",
                        localPresets);
                ToggleCommandResult newCommandToggle =
                    ToggleCommandBuilder.TryBuild("cl_new_mode 2",
                        localPresets);
                ToggleCommandResult fixedCommandToggle =
                    ToggleCommandBuilder.TryBuild("give weapon_awp",
                        localPresets);
                ToggleCommandResult comboCommandToggle =
                    ToggleCommandBuilder.TryBuild(
                        "cl_drawhud 0;cl_showpos 1", localPresets);
                Assert(twoStateToggle.Success &&
                    twoStateToggle.ToggleCommand ==
                        "toggle cl_showpos 0 1" &&
                    threeStateToggle.Success &&
                    threeStateToggle.ToggleCommand ==
                        "toggle sv_infinite_ammo 0 1 2" &&
                    fixedValueToggle.Success &&
                    fixedValueToggle.ToggleCommand ==
                        "toggle mp_startmoney 0 16000" &&
                    newCommandToggle.Success &&
                    newCommandToggle.ToggleCommand ==
                        "toggle cl_new_mode 0 2" &&
                    !fixedCommandToggle.Success &&
                    !comboCommandToggle.Success,
                    "循环切换支持预设内外数值指令并拒绝固定指令",
                    report, ref passed, ref failed);
                Assert(Catalog.RequiresHighRiskConfirmation("quit", "常规") &&
                    Catalog.RequiresHighRiskConfirmation("say hello; disconnect",
                        "常规") &&
                    Catalog.RequiresHighRiskConfirmation("binddefaults", "") &&
                    !Catalog.RequiresHighRiskConfirmation("say quit", "常规"),
                    "手输高风险指令需要二次确认",
                    report, ref passed, ref failed);

                List<InstructionChoice> editableInstructions =
                    new List<InstructionChoice>();
                editableInstructions.Add(new InstructionChoice
                {
                    Category = "操作类",
                    SubCategory = "测试",
                    Command = "test.command",
                    Description = "测试指令",
                    Condition = "测试",
                    Risk = "常规",
                    Source = "自测",
                    Enabled = false,
                    Display = "test.command  ·  测试指令"
                });
                InstructionPresetStore.Save(testRoot, editableInstructions);
                List<InstructionChoice> savedInstructions =
                    InstructionPresetStore.Load(testRoot);
                Assert(savedInstructions.Count == 1 &&
                    !savedInstructions[0].Enabled &&
                    savedInstructions[0].Command == "test.command",
                    "开发者指令预设可保存并保留停用状态",
                    report, ref passed, ref failed);

                List<KeyPreset> editableKeys = new List<KeyPreset>();
                editableKeys.Add(new KeyPreset
                {
                    FixedCode = "KP_2",
                    KeyLabel = "小键盘 2",
                    KeyCode = "KP_2",
                    Key = "KP_2",
                    Name = "测试专属预设",
                    Command = "say .nobots",
                    Description = "请求删除所有机器人",
                    Category = "测试",
                    Enabled = true,
                    SortOrder = 10
                });
                KeyPresetStore.Save(testRoot, editableKeys);
                List<KeyPreset> savedKeys = KeyPresetStore.Load(testRoot);
                Assert(savedKeys.Count == 1 &&
                    savedKeys[0].FixedCode == "KP_2" &&
                    savedKeys[0].KeyCode == "KP_2" &&
                    savedKeys[0].Command == "say .nobots",
                    "按键专属预设可保存并重新载入",
                    report, ref passed, ref failed);
                List<InstructionChoice> keyPresetChoices =
                    KeyPresetStore.GetForKey(savedKeys, "KP_2");
                Assert(keyPresetChoices.Count == 1 &&
                    keyPresetChoices[0].Category == "按键专属" &&
                    keyPresetChoices[0].Command == "say .nobots",
                    "按键专属预设可转换为主界面选项",
                    report, ref passed, ref failed);
                List<KeyPreset> codeOverride = new List<KeyPreset>();
                codeOverride.Add(new KeyPreset
                {
                    FixedCode = "KP_2",
                    Key = "KP_2",
                    KeyLabel = "小键盘 2",
                    KeyCode = "KP_9",
                    Enabled = true
                });
                Assert(KeyPresetStore.GetEffectiveCode(codeOverride, "KP_2") == "KP_9",
                    "按键代码覆盖可单独修改",
                    report, ref passed, ref failed);

                string replacePath = Path.Combine(testRoot, "autoexec_replace.cfg");
                string replaceOriginal =
                    "bind \"KP_1\" \"old.command\"; //旧绑定一\r\n" +
                    "bind \"KP_1\" \"old.command2\"; //旧绑定二\r\n" +
                    "alias keep_me \"slot3\"\r\n";
                File.WriteAllText(replacePath, replaceOriginal,
                    new UTF8Encoding(false));
                AppSettings replaceSettings = new AppSettings(paths);
                replaceSettings.CfgPath = replacePath;
                BindService replaceService = new BindService(replaceSettings, paths);
                BindResult replaceResult = replaceService.AppendBinding("KP_1",
                    "buy rifle0", "小键盘 1 购买第一把步枪");
                string replacedText = File.ReadAllText(replacePath,
                    new UTF8Encoding(false, false));
                Assert(replaceResult.Success &&
                    CountOccurrences(replacedText, "bind \"KP_1\"") == 1 &&
                    replacedText.Contains("buy rifle0") &&
                    replacedText.Contains("alias keep_me") &&
                    !replacedText.Contains("old.command"),
                    "同一按键重复绑定时替换并清理旧行",
                    report, ref passed, ref failed);
                Assert(replaceService.UndoLast().Success &&
                    File.ReadAllText(replacePath,
                        new UTF8Encoding(false, false)) == replaceOriginal,
                    "按键替换后可恢复原始配置",
                    report, ref passed, ref failed);

                string batchPath = Path.Combine(testRoot, "autoexec_batch.cfg");
                string batchOriginal = "// 批写测试\r\n";
                File.WriteAllText(batchPath, batchOriginal, new UTF8Encoding(false));
                AppSettings batchSettings = new AppSettings(paths);
                batchSettings.CfgPath = batchPath;
                BindService batchService = new BindService(batchSettings, paths);
                List<BindingDraft> batch = new List<BindingDraft>();
                batch.Add(new BindingDraft
                {
                    Key = "KP_4",
                    Command = "buy smokegrenade",
                    Description = "小键盘 4 购买烟雾弹"
                });
                batch.Add(new BindingDraft
                {
                    Key = "MOUSE4",
                    Command = "+voicerecord",
                    Description = "鼠标侧键 1 按住语音"
                });
                BindResult batchResult = batchService.AppendBindings(batch);
                string batchText = File.ReadAllText(batchPath,
                    new UTF8Encoding(false, false));
                Assert(batchResult.Success &&
                    batchText.Contains("bind \"KP_4\" \"buy smokegrenade\";") &&
                    batchText.Contains("bind \"MOUSE4\" \"+voicerecord\";") &&
                    batchText.IndexOf("CS2一键绑键工具", StringComparison.Ordinal) < 0,
                    "多条绑定一次写入且不写时间注释",
                    report, ref passed, ref failed);
                Assert(batchService.UndoLast().Success &&
                    File.ReadAllText(batchPath,
                        new UTF8Encoding(false, false)) == batchOriginal,
                    "批量绑定可一次撤销",
                    report, ref passed, ref failed);
            }
            catch (Exception ex)
            {
                failed++;
                report.AppendLine("FAIL | 自测异常 | " + ex.Message);
                report.AppendLine(ex.StackTrace);
            }
            finally
            {
                try
                {
                    string fullTestRoot = Path.GetFullPath(testRoot);
                    string expectedPrefix = Path.GetFullPath(appPaths.Root) +
                        Path.DirectorySeparatorChar + "_自测_";
                    if (fullTestRoot.StartsWith(expectedPrefix,
                        StringComparison.OrdinalIgnoreCase) &&
                        Directory.Exists(fullTestRoot))
                    {
                        Directory.Delete(fullTestRoot, true);
                    }
                }
                catch
                {
                }
            }

            report.Insert(0, "通过 " + passed + " 项，失败 " + failed + " 项\r\n" +
                "结论：" + (failed == 0 ? "通过" : "失败") + "\r\n\r\n");
            try
            {
                File.WriteAllText(Path.Combine(appPaths.Root, "自测结果.txt"),
                    report.ToString(), new UTF8Encoding(false));
            }
            catch
            {
            }

            return failed == 0 ? 0 : 1;
        }

        private static bool HasCommand(List<InstructionChoice> choices, string command)
        {
            foreach (InstructionChoice choice in choices)
            {
                if (string.Equals(choice.Command, command,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index,
                StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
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

        private static void Assert(bool condition, string name, StringBuilder report,
            ref int passed, ref int failed)
        {
            if (condition)
            {
                passed++;
                report.AppendLine("PASS | " + name);
            }
            else
            {
                failed++;
                report.AppendLine("FAIL | " + name);
            }
        }
    }
}
