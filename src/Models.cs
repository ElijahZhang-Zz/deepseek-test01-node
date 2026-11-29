using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Serialization;

namespace Moji
{
    public enum NoteFilter
    {
        All = 0,
        Favorites = 1,
        Pinned = 2,
        Trash = 3
    }

    [XmlRoot("Note")]
    public class Note
    {
        [XmlAttribute("id")]
        public string Id = Guid.NewGuid().ToString("N");

        public string Title = "";
        public string Content = "";
        public DateTime CreatedAt = DateTime.Now;
        public DateTime UpdatedAt = DateTime.Now;
        public bool IsPinned = false;
        public bool IsFavorite = false;
        public bool IsDeleted = false;
        public DateTime? DeletedAt = null;

        [XmlIgnore]
        public string DisplayTitle
        {
            get
            {
                string value = (Title ?? "").Trim();
                if (value.Length == 0)
                {
                    return "无标题";
                }
                return value;
            }
        }

        [XmlIgnore]
        public int CharacterCount
        {
            get
            {
                return CountCharacters(Content);
            }
        }

        public static int CountCharacters(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsWhiteSpace(text[i]))
                {
                    count++;
                }
            }
            return count;
        }

        public string Snippet(int maximumLength)
        {
            if (string.IsNullOrEmpty(Content))
            {
                return "空白备忘录";
            }

            StringBuilder builder = new StringBuilder();
            bool previousWasSpace = false;
            for (int i = 0; i < Content.Length; i++)
            {
                char c = Content[i];
                if (char.IsWhiteSpace(c))
                {
                    if (!previousWasSpace && builder.Length > 0)
                    {
                        builder.Append(' ');
                    }
                    previousWasSpace = true;
                }
                else
                {
                    builder.Append(c);
                    previousWasSpace = false;
                }

                if (builder.Length >= maximumLength)
                {
                    break;
                }
            }

            string result = builder.ToString().Trim();
            if (result.Length == 0)
            {
                return "空白备忘录";
            }
            if (Content.Length > result.Length)
            {
                result += "…";
            }
            return result;
        }
    }

    [XmlRoot("Notes")]
    public class NoteCollection
    {
        [XmlAttribute("version")]
        public int Version = 1;

        [XmlElement("Note")]
        public List<Note> Items = new List<Note>();
    }

    [XmlRoot("Settings")]
    public class AppSettings
    {
        public string Theme = "light";
        public int WindowWidth = 1180;
        public int WindowHeight = 760;
        public int WindowX = int.MinValue;
        public int WindowY = int.MinValue;
        public bool WindowMaximized = false;
        public string LastFilter = "all";
        public string LastNoteId = "";
        public float EditorFontSize = 11.5f;
    }
}
