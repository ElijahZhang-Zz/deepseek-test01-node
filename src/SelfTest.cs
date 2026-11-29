using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Moji
{
    /// <summary>
    /// Headless checks for the storage layer. Run with: Moji.exe --selftest
    /// A plain-text log is written next to the data directory so the result is
    /// readable even though the application itself is a windowed executable.
    /// </summary>
    public static class SelfTest
    {
        private static StringBuilder _log;
        private static int _passed;
        private static int _failed;

        public static bool Run(string dataRoot, string logPath)
        {
            _log = new StringBuilder();
            _passed = 0;
            _failed = 0;
            string root = Path.Combine(Path.GetTempPath(), "MojiSelfTest-" + Guid.NewGuid().ToString("N"));

            _log.AppendLine("墨记 · 数据层自检");
            _log.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _log.AppendLine("临时目录：" + root);
            _log.AppendLine();

            try
            {
                Directory.CreateDirectory(root);
                TestFirstRun(root);
                TestEditing(root);
                TestFilters(root);
                TestTrash(root);
                TestExport(root);
                TestSettings(root);
                TestPersistence(root);
                TestCorruptRecovery(root);
            }
            catch (Exception exception)
            {
                _failed++;
                _log.AppendLine("FAIL  未捕获异常：" + exception);
            }
            finally
            {
                try
                {
                    Directory.Delete(root, true);
                }
                catch
                {
                }
            }

            _log.AppendLine();
            _log.AppendLine("结果：" + (_failed == 0 ? "PASS" : "FAIL"));
            _log.AppendLine("通过 " + _passed + " 项，失败 " + _failed + " 项。");

            try
            {
                string directory = Path.GetDirectoryName(logPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                File.WriteAllText(logPath, _log.ToString(), new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                try
                {
                    File.WriteAllText(Path.Combine(dataRoot, "selftest.log"), _log.ToString(), new UTF8Encoding(false));
                }
                catch
                {
                    Console.Error.WriteLine("无法写入自检日志：" + exception.Message);
                }
            }
            return _failed == 0;
        }

        private static void Check(bool condition, string label)
        {
            if (condition)
            {
                _passed++;
                _log.AppendLine("PASS  " + label);
            }
            else
            {
                _failed++;
                _log.AppendLine("FAIL  " + label);
            }
        }

        private static void TestFirstRun(string root)
        {
            _log.AppendLine("[首次启动]");
            string dir = Path.Combine(root, "fresh");
            NoteStore store = new NoteStore(dir);
            store.Load();

            Check(store.FreshInstall, "首次启动被识别为 FreshInstall");
            Check(store.Notes.Count == 1, "首次启动生成一条欢迎备忘录");
            Check(File.Exists(store.NotesPath), "notes.xml 已创建");
            if (store.Notes.Count > 0)
            {
                Note welcome = store.Notes[0];
                Check(welcome.Title == "欢迎使用墨记", "欢迎备忘录标题正确");
                Check(welcome.IsPinned && welcome.IsFavorite, "欢迎备忘录默认置顶并收藏");
                Check(welcome.Content.Length > 50, "欢迎备忘录带有使用说明");
            }
            _log.AppendLine();
        }

        private static void TestEditing(string root)
        {
            _log.AppendLine("[新建与编辑]");
            string dir = Path.Combine(root, "editing");
            NoteStore store = new NoteStore(dir);
            store.Load();

            Note first = store.AddNote("项目想法", "把每天的想法记下来。\r\n第二行。");
            Check(first.Id.Length == 32, "新备忘录获得 32 位 Id");
            Check(store.Notes[0] == first, "新备忘录插入到列表最前");
            Check(store.FindById(first.Id) == first, "FindById 能找回备忘录");
            Check(store.FindById("不存在") == null, "FindById 对未知 Id 返回 null");

            first.Content = "更新后的内容";
            first.UpdatedAt = DateTime.Now;
            store.SaveNow();
            Check(File.Exists(store.BackupPath), "第二次保存后生成 notes.backup.xml");

            Note copy = store.Duplicate(first);
            Check(copy.Title == "项目想法（副本）", "副本标题带（副本）后缀");
            Check(copy.Content == first.Content, "副本内容一致");
            Check(copy.Id != first.Id, "副本拥有独立 Id");

            Note empty = store.AddNote("", "");
            Check(empty.DisplayTitle == "无标题", "空标题显示为无标题");
            Check(Note.CountCharacters(" 你 好 \r\n 世界 ") == 4, "字数统计忽略空白");
            _log.AppendLine();
        }

        private static void TestFilters(string root)
        {
            _log.AppendLine("[搜索与筛选]");
            string dir = Path.Combine(root, "filters");
            NoteStore store = new NoteStore(dir);
            store.Load();

            Note alpha = store.AddNote("Alpha 计划", "这是关于 alpha 的内容");
            Note beta = store.AddNote("Beta 记录", "这里只有 beta");
            alpha.IsPinned = true;
            alpha.IsFavorite = true;
            store.SaveNow();

            List<Note> all = store.Query(NoteFilter.All, "");
            Check(all.Count == 3, "全部筛选返回 3 条");
            Check(all[0] == alpha, "置顶备忘录排在最前");

            Check(store.Query(NoteFilter.All, "alpha").Count == 1, "按标题关键词搜索命中一条");
            Check(store.Query(NoteFilter.All, "ALPHA").Count == 1, "搜索忽略大小写");
            Check(store.Query(NoteFilter.All, "alpha 内容").Count == 1, "多关键词需要全部匹配");
            Check(store.Query(NoteFilter.All, "不存在的词").Count == 0, "无结果时返回空列表");

            Check(store.Count(NoteFilter.Favorites) == 2, "收藏筛选包含欢迎与 Alpha");
            Check(store.Count(NoteFilter.Pinned) == 2, "置顶筛选包含欢迎与 Alpha");
            Check(store.Query(NoteFilter.Favorites, "beta").Count == 0, "筛选与搜索可以叠加");
            _log.AppendLine();
        }

        private static void TestTrash(string root)
        {
            _log.AppendLine("[回收站]");
            string dir = Path.Combine(root, "trash");
            NoteStore store = new NoteStore(dir);
            store.Load();

            Note note = store.AddNote("待删除", "稍后恢复");
            store.SoftDelete(note);
            Check(store.Count(NoteFilter.All) == 1, "软删除后全部列表少一条");
            Check(store.Count(NoteFilter.Trash) == 1, "软删除后回收站多一条");
            Check(store.Query(NoteFilter.Trash, "")[0] == note, "回收站包含被删除的备忘录");

            store.Restore(note);
            Check(store.Count(NoteFilter.Trash) == 0, "恢复后回收站清空");
            Check(store.Count(NoteFilter.All) == 2, "恢复后全部列表恢复数量");

            store.SoftDelete(note);
            store.PermanentlyDelete(note);
            Check(store.Count(NoteFilter.Trash) == 0, "彻底删除后回收站为空");
            Check(store.FindById(note.Id) == null, "彻底删除后无法按 Id 找到");

            Note a = store.AddNote("垃圾一", "");
            Note b = store.AddNote("垃圾二", "");
            store.SoftDelete(a);
            store.SoftDelete(b);
            int removed = store.EmptyTrash();
            Check(removed == 2, "清空回收站返回删除数量");
            Check(store.Count(NoteFilter.Trash) == 0, "清空回收站后没有残留");
            _log.AppendLine();
        }

        private static void TestExport(string root)
        {
            _log.AppendLine("[导出]");
            string dir = Path.Combine(root, "export");
            NoteStore store = new NoteStore(dir);
            store.Load();
            Note note = store.AddNote("导出测试", "第一行\r\n第二行");

            string single = Path.Combine(dir, "one.txt");
            NoteStore.ExportNote(note, single);
            Check(File.Exists(single), "单条导出文件存在");
            string singleText = File.ReadAllText(single);
            Check(singleText.Contains("导出测试") && singleText.Contains("第二行"), "单条导出包含标题与正文");

            string all = Path.Combine(dir, "all.txt");
            NoteStore.ExportAll(store.Query(NoteFilter.All, ""), all);
            Check(File.Exists(all), "全部导出文件存在");
            string allText = File.ReadAllText(all);
            Check(allText.Contains("墨记备忘录备份") && allText.Contains("导出测试"), "全部导出包含说明与内容");
            _log.AppendLine();
        }

        private static void TestSettings(string root)
        {
            _log.AppendLine("[设置]");
            string dir = Path.Combine(root, "settings");
            NoteStore store = new NoteStore(dir);
            store.Load();
            store.Settings.Theme = "dark";
            store.Settings.WindowWidth = 1280;
            store.Settings.WindowHeight = 820;
            store.Settings.WindowX = 120;
            store.Settings.WindowY = 80;
            store.Settings.LastFilter = "favorites";
            store.Settings.LastNoteId = "abcdef";
            store.SaveSettings();
            Check(File.Exists(store.SettingsPath), "settings.xml 已创建");

            NoteStore reloaded = new NoteStore(dir);
            reloaded.LoadSettings();
            Check(reloaded.Settings.Theme == "dark", "主题设置持久化");
            Check(reloaded.Settings.WindowWidth == 1280 && reloaded.Settings.WindowHeight == 820, "窗口尺寸持久化");
            Check(reloaded.Settings.WindowX == 120 && reloaded.Settings.WindowY == 80, "窗口位置持久化");
            Check(reloaded.Settings.LastFilter == "favorites", "最后筛选持久化");
            Check(reloaded.Settings.LastNoteId == "abcdef", "最后备忘录持久化");
            _log.AppendLine();
        }

        private static void TestPersistence(string root)
        {
            _log.AppendLine("[重新载入]");
            string dir = Path.Combine(root, "persist");
            NoteStore store = new NoteStore(dir);
            store.Load();
            Note note = store.AddNote("跨进程保存", "下次打开还应该在");
            note.IsPinned = true;
            store.SaveNow();

            NoteStore reloaded = new NoteStore(dir);
            reloaded.Load();
            Check(reloaded.FreshInstall == false, "已有数据不会被当成首次启动");
            Check(reloaded.Notes.Count == 2, "重新载入后备忘录数量一致");
            Note found = reloaded.FindById(note.Id);
            Check(found != null, "重新载入后仍能按 Id 找到");
            if (found != null)
            {
                Check(found.Title == "跨进程保存", "标题在重新载入后一致");
                Check(found.Content == "下次打开还应该在", "正文在重新载入后一致");
                Check(found.IsPinned, "置顶状态在重新载入后保留");
            }
            _log.AppendLine();
        }

        private static void TestCorruptRecovery(string root)
        {
            _log.AppendLine("[损坏恢复]");
            string dir = Path.Combine(root, "corrupt");
            NoteStore store = new NoteStore(dir);
            store.Load();
            store.AddNote("备份中的内容", "should survive");
            store.SaveNow();
            store.SaveNow();

            File.WriteAllText(store.NotesPath, "this is not valid xml", new UTF8Encoding(false));
            NoteStore recovered = new NoteStore(dir);
            recovered.Load();
            Check(!string.IsNullOrEmpty(recovered.LoadWarning), "损坏时给出恢复提示");
            Check(recovered.Notes.Count >= 1, "损坏时仍能读到备份内容");
            bool found = false;
            foreach (Note note in recovered.Notes)
            {
                if (note.Title == "备份中的内容")
                {
                    found = true;
                    break;
                }
            }
            Check(found, "备份内容完整恢复");
            Check(Directory.GetFiles(dir, "notes.corrupt-*.xml").Length >= 1, "损坏文件已另存副本");
            _log.AppendLine();
        }
    }
}
