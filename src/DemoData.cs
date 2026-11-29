using System;
using System.Collections.Generic;

namespace Moji
{
    /// <summary>
    /// Optional demo content for screenshots and first impressions. It only replaces
    /// the automatically generated welcome note, never an existing collection.
    /// </summary>
    public static class DemoData
    {
        public static void Populate(NoteStore store)
        {
            if (store.Notes.Count > 1)
            {
                return;
            }
            if (store.Notes.Count == 1 && store.Notes[0].Title != "欢迎使用墨记")
            {
                return;
            }

            store.Notes.Clear();
            DateTime now = DateTime.Now;

            Note review = NewNote("周五的产品评审", now.AddDays(-1).AddHours(-3));
            review.Content =
                "下周五 14:00，会议室 B。\r\n\r\n" +
                "要带上：\r\n" +
                "· 新版首页的交互稿\r\n" +
                "· 最近两周的用户反馈汇总\r\n" +
                "· 下个版本的范围和取舍\r\n\r\n" +
                "先讲结论，再讲过程。讨论时间控制在四十分钟以内。";
            review.IsPinned = true;
            review.IsFavorite = true;

            Note reading = NewNote("读书笔记 · 《步履不停》", now.AddDays(-2).AddHours(-1));
            reading.Content =
                "“人生总会犯下不管付出多少代价都无法挽回的过错。”\r\n\r\n" +
                "这本书写的是一个普通家庭的一天。没有大事发生，但每一顿饭、每一次沉默，" +
                "都在提醒我们：来得及的时候，多说一句话。\r\n\r\n" +
                "想记住的句子：\r\n" +
                "· 你才二十五岁，你可以成为任何你想成为的人。\r\n" +
                "· 人生总有那么一点来不及。";
            reading.IsFavorite = true;

            Note places = NewNote("今年想去的三个地方", now.AddDays(-4));
            places.Content =
                "1. 泉州\r\n" +
                "   去看开元寺，走一走西街，吃一碗面线糊。\r\n\r\n" +
                "2. 大理\r\n" +
                "   住在洱海边，早上骑车，下午发呆。\r\n\r\n" +
                "3. 京都\r\n" +
                "   秋天的哲学之道，以及一家不用赶时间的旧书店。";

            Note groceries = NewNote("买菜清单", now.AddHours(-2));
            groceries.Content =
                "西红柿 3 个\r\n" +
                "鸡蛋一盒\r\n" +
                "小葱\r\n" +
                "嫩豆腐\r\n" +
                "酸奶（无糖）\r\n" +
                "柠檬\r\n\r\n" +
                "路过面包店的话，带一个可颂。";
            groceries.IsPinned = true;

            Note morning = NewNote("一个关于清晨的想法", now.AddDays(-7));
            morning.Content =
                "如果把一天里最清醒的半小时留给自己，而不是留给消息列表，" +
                "生活会有什么不同？\r\n\r\n" +
                "明天试试：起床后不看手机，先写三句话。写什么都行。";

            Note old = NewNote("旧版本的配色记录", now.AddDays(-14));
            old.Content =
                "纸张 #FBFAF7\r\n" +
                "侧栏 #F3F0EA\r\n" +
                "强调色 #B65C3D\r\n\r\n" +
                "留给以后参考。";
            old.IsDeleted = true;
            old.DeletedAt = now.AddDays(-1);

            store.Notes.Add(review);
            store.Notes.Add(reading);
            store.Notes.Add(places);
            store.Notes.Add(groceries);
            store.Notes.Add(morning);
            store.Notes.Add(old);
            store.SaveNow();
        }

        private static Note NewNote(string title, DateTime updated)
        {
            Note note = new Note();
            note.Title = title;
            note.CreatedAt = updated.AddMinutes(-20);
            note.UpdatedAt = updated;
            return note;
        }
    }
}
