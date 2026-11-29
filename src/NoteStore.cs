using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace Moji
{
    /// <summary>
    /// All memo data lives in a single XML document in the user's roaming profile.
    /// Writes are atomic (temp file + replace) and the previous version is kept as a backup.
    /// </summary>
    public class NoteStore
    {
        private readonly XmlSerializer _serializer = new XmlSerializer(typeof(NoteCollection));
        private readonly XmlSerializer _settingsSerializer = new XmlSerializer(typeof(AppSettings));

        public readonly string DataDir;
        public readonly string NotesPath;
        public readonly string BackupPath;
        public readonly string SettingsPath;

        public List<Note> Notes = new List<Note>();
        public AppSettings Settings = new AppSettings();
        public bool FreshInstall { get; private set; }
        public string LoadWarning { get; private set; }
        public DateTime LastSavedAt { get; private set; }

        public NoteStore(string dataDir)
        {
            DataDir = dataDir;
            NotesPath = Path.Combine(dataDir, "notes.xml");
            BackupPath = Path.Combine(dataDir, "notes.backup.xml");
            SettingsPath = Path.Combine(dataDir, "settings.xml");
        }

        public void Load()
        {
            Directory.CreateDirectory(DataDir);
            LoadSettings();

            bool existed = File.Exists(NotesPath);
            FreshInstall = !existed;

            if (!existed)
            {
                Notes = new List<Note>();
                SeedWelcomeNote();
                SaveNow();
                return;
            }

            try
            {
                Notes = ReadNotes(NotesPath);
            }
            catch (Exception firstError)
            {
                Notes = null;
                string corruptPath = Path.Combine(DataDir, "notes.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".xml");
                try
                {
                    File.Copy(NotesPath, corruptPath, true);
                }
                catch
                {
                }

                if (File.Exists(BackupPath))
                {
                    try
                    {
                        Notes = ReadNotes(BackupPath);
                        LoadWarning = "主数据文件损坏，已从上次备份恢复。";
                    }
                    catch
                    {
                        Notes = null;
                    }
                }

                if (Notes == null)
                {
                    Notes = new List<Note>();
                    LoadWarning = "数据文件无法读取，已新建空白数据。原文件已另存备份。";
                }
                else
                {
                    SaveNow();
                }

                if (firstError != null)
                {
                    // Kept for diagnostics; the UI only shows LoadWarning.
                }
            }

            Sanitize();
        }

        private List<Note> ReadNotes(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            {
                NoteCollection collection = (NoteCollection)_serializer.Deserialize(stream);
                if (collection == null || collection.Items == null)
                {
                    return new List<Note>();
                }
                return collection.Items;
            }
        }

        private void Sanitize()
        {
            if (Notes == null)
            {
                Notes = new List<Note>();
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Note note in Notes)
            {
                if (note.Title == null)
                {
                    note.Title = "";
                }
                if (note.Content == null)
                {
                    note.Content = "";
                }
                if (string.IsNullOrEmpty(note.Id) || ids.Contains(note.Id))
                {
                    note.Id = Guid.NewGuid().ToString("N");
                }
                ids.Add(note.Id);
                if (note.CreatedAt == default(DateTime))
                {
                    note.CreatedAt = DateTime.Now;
                }
                if (note.UpdatedAt == default(DateTime))
                {
                    note.UpdatedAt = note.CreatedAt;
                }
                if (note.DeletedAt.HasValue && note.DeletedAt.Value == default(DateTime))
                {
                    note.DeletedAt = DateTime.Now;
                }
            }
        }

        private void SeedWelcomeNote()
        {
            Note welcome = new Note();
            welcome.Title = "欢迎使用墨记";
            welcome.Content =
                "这是一款放在你电脑里的本地备忘录。\r\n" +
                "没有账号，没有云端，内容只保存在你自己的电脑上。\r\n\r\n" +
                "你可以：\r\n" +
                "· 点击左上角「新建备忘录」，随手记下想法\r\n" +
                "· 按 Ctrl+F 搜索全部内容\r\n" +
                "· 用图钉置顶重要的备忘录，用星标收藏常用内容\r\n" +
                "· 删除的内容会先进入「回收站」，随时都能恢复\r\n\r\n" +
                "输入时会自动保存，不需要手动点保存。\r\n" +
                "现在，写下你的第一条备忘录吧。";
            welcome.IsPinned = true;
            welcome.IsFavorite = true;
            welcome.CreatedAt = DateTime.Now;
            welcome.UpdatedAt = DateTime.Now;
            Notes.Add(welcome);
        }

        public void SaveNow()
        {
            Directory.CreateDirectory(DataDir);
            string tempPath = NotesPath + ".tmp";
            NoteCollection collection = new NoteCollection();
            collection.Items = Notes;

            XmlWriterSettings writerSettings = new XmlWriterSettings();
            writerSettings.Encoding = new UTF8Encoding(false);
            writerSettings.Indent = true;
            writerSettings.NewLineChars = "\r\n";
            writerSettings.CloseOutput = true;

            using (XmlWriter writer = XmlWriter.Create(tempPath, writerSettings))
            {
                _serializer.Serialize(writer, collection);
            }

            if (File.Exists(NotesPath))
            {
                try
                {
                    File.Replace(tempPath, NotesPath, BackupPath, true);
                }
                catch (Exception)
                {
                    File.Copy(NotesPath, BackupPath, true);
                    File.Copy(tempPath, NotesPath, true);
                    File.Delete(tempPath);
                }
            }
            else
            {
                File.Move(tempPath, NotesPath);
            }

            LastSavedAt = DateTime.Now;
        }

        public void LoadSettings()
        {
            Settings = new AppSettings();
            if (!File.Exists(SettingsPath))
            {
                return;
            }

            try
            {
                using (FileStream stream = File.OpenRead(SettingsPath))
                {
                    AppSettings loaded = (AppSettings)_settingsSerializer.Deserialize(stream);
                    if (loaded != null)
                    {
                        Settings = loaded;
                    }
                }
            }
            catch
            {
                Settings = new AppSettings();
            }

            if (Settings.WindowWidth < 900) Settings.WindowWidth = 1180;
            if (Settings.WindowHeight < 600) Settings.WindowHeight = 760;
            if (Settings.EditorFontSize < 9f || Settings.EditorFontSize > 20f) Settings.EditorFontSize = 11.5f;
            if (string.IsNullOrEmpty(Settings.Theme)) Settings.Theme = "light";
        }

        public void SaveSettings()
        {
            Directory.CreateDirectory(DataDir);
            string tempPath = SettingsPath + ".tmp";
            XmlWriterSettings writerSettings = new XmlWriterSettings();
            writerSettings.Encoding = new UTF8Encoding(false);
            writerSettings.Indent = true;
            using (XmlWriter writer = XmlWriter.Create(tempPath, writerSettings))
            {
                _settingsSerializer.Serialize(writer, Settings);
            }

            if (File.Exists(SettingsPath))
            {
                try
                {
                    File.Replace(tempPath, SettingsPath, null, true);
                }
                catch
                {
                    File.Copy(tempPath, SettingsPath, true);
                    File.Delete(tempPath);
                }
            }
            else
            {
                File.Move(tempPath, SettingsPath);
            }
        }

        public Note AddNote(string title, string content)
        {
            Note note = new Note();
            note.Title = title ?? "";
            note.Content = content ?? "";
            note.CreatedAt = DateTime.Now;
            note.UpdatedAt = DateTime.Now;
            Notes.Insert(0, note);
            SaveNow();
            return note;
        }

        public Note Duplicate(Note source)
        {
            Note copy = new Note();
            copy.Title = source.DisplayTitle + "（副本）";
            copy.Content = source.Content;
            copy.IsPinned = source.IsPinned;
            copy.IsFavorite = source.IsFavorite;
            copy.CreatedAt = DateTime.Now;
            copy.UpdatedAt = DateTime.Now;
            Notes.Insert(0, copy);
            SaveNow();
            return copy;
        }

        public void SoftDelete(Note note)
        {
            note.IsDeleted = true;
            note.DeletedAt = DateTime.Now;
            note.UpdatedAt = DateTime.Now;
            SaveNow();
        }

        public void Restore(Note note)
        {
            note.IsDeleted = false;
            note.DeletedAt = null;
            note.UpdatedAt = DateTime.Now;
            SaveNow();
        }

        public void PermanentlyDelete(Note note)
        {
            Notes.Remove(note);
            SaveNow();
        }

        public int EmptyTrash()
        {
            int removed = Notes.RemoveAll(delegate(Note note) { return note.IsDeleted; });
            if (removed > 0)
            {
                SaveNow();
            }
            return removed;
        }

        public int Count(NoteFilter filter)
        {
            switch (filter)
            {
                case NoteFilter.Favorites:
                    return Notes.Count(delegate(Note n) { return !n.IsDeleted && n.IsFavorite; });
                case NoteFilter.Pinned:
                    return Notes.Count(delegate(Note n) { return !n.IsDeleted && n.IsPinned; });
                case NoteFilter.Trash:
                    return Notes.Count(delegate(Note n) { return n.IsDeleted; });
                default:
                    return Notes.Count(delegate(Note n) { return !n.IsDeleted; });
            }
        }

        public List<Note> Query(NoteFilter filter, string search)
        {
            IEnumerable<Note> source = Notes;

            switch (filter)
            {
                case NoteFilter.Favorites:
                    source = source.Where(delegate(Note n) { return !n.IsDeleted && n.IsFavorite; });
                    break;
                case NoteFilter.Pinned:
                    source = source.Where(delegate(Note n) { return !n.IsDeleted && n.IsPinned; });
                    break;
                case NoteFilter.Trash:
                    source = source.Where(delegate(Note n) { return n.IsDeleted; });
                    break;
                default:
                    source = source.Where(delegate(Note n) { return !n.IsDeleted; });
                    break;
            }

            string[] terms = (search ?? "").Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length > 0)
            {
                source = source.Where(delegate(Note note)
                {
                    string haystack = (note.Title ?? "") + "\n" + (note.Content ?? "");
                    for (int i = 0; i < terms.Length; i++)
                    {
                        if (haystack.IndexOf(terms[i], StringComparison.CurrentCultureIgnoreCase) < 0)
                        {
                            return false;
                        }
                    }
                    return true;
                });
            }

            List<Note> result = source.ToList();
            if (filter == NoteFilter.Trash)
            {
                result.Sort(delegate(Note a, Note b)
                {
                    DateTime left = a.DeletedAt.HasValue ? a.DeletedAt.Value : a.UpdatedAt;
                    DateTime right = b.DeletedAt.HasValue ? b.DeletedAt.Value : b.UpdatedAt;
                    return right.CompareTo(left);
                });
            }
            else
            {
                result.Sort(delegate(Note a, Note b)
                {
                    int pin = (b.IsPinned ? 1 : 0).CompareTo(a.IsPinned ? 1 : 0);
                    if (pin != 0)
                    {
                        return pin;
                    }
                    return b.UpdatedAt.CompareTo(a.UpdatedAt);
                });
            }
            return result;
        }

        public Note FindById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            return Notes.FirstOrDefault(delegate(Note n) { return n.Id == id; });
        }

        public static void ExportNote(Note note, string path)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine(note.DisplayTitle);
            text.AppendLine(new string('=', Math.Max(8, Math.Min(32, note.DisplayTitle.Length * 2))));
            text.AppendLine();
            text.AppendLine(note.Content);
            text.AppendLine();
            text.AppendLine("----------------------------------------");
            text.AppendLine("创建时间：" + note.CreatedAt.ToString("yyyy年M月d日 HH:mm", CultureInfo.CurrentCulture));
            text.AppendLine("更新时间：" + note.UpdatedAt.ToString("yyyy年M月d日 HH:mm", CultureInfo.CurrentCulture));
            text.AppendLine("字数：" + note.CharacterCount);
            text.AppendLine("由「墨记」导出");
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        }

        public static void ExportAll(IList<Note> notes, string path)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("墨记备忘录备份");
            text.AppendLine("导出时间：" + DateTime.Now.ToString("yyyy年M月d日 HH:mm", CultureInfo.CurrentCulture));
            text.AppendLine("共 " + notes.Count + " 条");
            text.AppendLine();

            foreach (Note note in notes)
            {
                text.AppendLine("========================================");
                text.AppendLine(note.DisplayTitle);
                text.AppendLine("========================================");
                text.AppendLine(note.Content);
                text.AppendLine();
                text.AppendLine("创建：" + note.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture) +
                                "    更新：" + note.UpdatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture) +
                                "    字数：" + note.CharacterCount);
                text.AppendLine();
            }

            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        }
    }
}
