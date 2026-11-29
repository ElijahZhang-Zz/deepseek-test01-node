墨记 · Moji
本地备忘录，Windows 桌面程序
========================================

「墨记」是一款不联网、不需要账号的本地备忘录。所有内容都保存在你自己的电脑里，
打开就能写，写完自动保存。

它不是网页，也不是浏览器套壳，而是一个可以直接双击运行的 Windows 程序（.exe）。


从 GitHub 直接使用
----------------------------------------
仓库地址：
https://github.com/ElijahZhang-Zz/deepseek-test01-node

不想自己编译的话，打开仓库后进入 dist 文件夹，下载「墨记.exe」，
双击即可运行。也可以下载整个仓库，直接运行 dist\墨记.exe。


一、怎么打开
----------------------------------------
1. 双击「墨记.exe」。
2. 如果 Windows 提示“已保护你的电脑”，点“更多信息”，再点“仍要运行”。
   这是因为程序没有购买数字签名证书，并不是因为有病毒。
3. 第一次打开会看到一条欢迎备忘录，可以直接删掉，也可以留着。

不需要安装，不需要联网，不需要 .NET SDK。
程序使用 Windows 自带的 .NET Framework 4.x 运行；Windows 10 / 11 默认已包含。


二、界面
----------------------------------------
左侧栏：
  · 新建备忘录
  · 搜索框：搜索标题和正文，多个关键词用空格分开
  · 全部 / 收藏 / 置顶 / 回收站
  · 备忘录列表
  · 底部：条数统计、清空回收站、关于、切换明暗主题

右侧：
  · 标题和正文，输入时自动保存
  · 右上角：置顶、收藏、更多
  · 底部：字数与保存状态


三、常用操作
----------------------------------------
新建备忘录        Ctrl + N
搜索              Ctrl + F
立即保存          Ctrl + S
创建副本          Ctrl + D
移入回收站        Delete（列表内）或 更多菜单
导出当前备忘录    Ctrl + E
复制当前全文      Ctrl + Shift + C
切换筛选          Ctrl + 1 / 2 / 3 / 4
编辑标题          F2
关闭搜索/返回     Esc

更多菜单里还有：
  · 创建副本
  · 导出全部备忘录（txt）
  · 打开数据文件夹
  · 恢复 / 彻底删除（在“回收站”中）

删除是软删除：先进入“回收站”，可以随时恢复；
只有在“回收站”里再次删除，或点“清空回收站”，才会真正删除。


四、数据保存在哪里
----------------------------------------
默认位置：
  %APPDATA%\MojiNotes

如果这个位置不可写（例如受限账户或沙箱环境），程序会自动依次尝试
%LOCALAPPDATA%\MojiNotes、程序所在目录的 MojiNotes、“文档”下的
MojiNotes，最后才使用临时目录。实际使用的位置可以在“关于”中查看。

在文件资源管理器地址栏输入上面这一行并回车，就能打开。
里面有：
  notes.xml            备忘录正文
  notes.backup.xml     上一次保存的备份
  settings.xml         窗口位置、主题等设置

每次保存都会先写临时文件，再替换正式文件，并保留上一版备份。
如果主文件损坏，下次启动会尝试从备份恢复。

换电脑时，把整个 MojiNotes 文件夹复制过去即可。
也可以在“更多 → 打开数据文件夹”中直接查看。


五、命令行选项（可选）
----------------------------------------
Moji.exe --data-dir <目录>     指定数据目录
Moji.exe --theme light|dark    指定启动主题
Moji.exe --demo                载入演示内容（只用于预览）
Moji.exe --selftest            运行数据层自检，结果写入 selftest.log
Moji.exe --help                显示帮助

例如把数据放到 D 盘：
  Moji.exe --data-dir "D:\我的备忘录"


六、常见问题
----------------------------------------
问：需要联网吗？
答：不需要。程序没有任何联网代码，也不会上传内容。

问：关掉窗口时没点保存，会丢吗？
答：不会。输入停止约 0.7 秒后会自动保存，关闭窗口前也会再保存一次。

问：为什么杀毒软件会提示？
答：单文件程序没有数字签名，部分安全软件会给出未知发布者提示。
   可以查看源码后自行编译，编译脚本是 build.ps1。

问：可以放 U 盘里用吗？
答：可以。把 Moji.exe 和 MojiNotes 数据文件夹一起放进去，
   用 --data-dir 指向 U 盘里的数据目录即可。

问：支持多开吗？
答：同一个数据目录只允许运行一个实例，避免同时写入造成冲突。


七、从源码编译
----------------------------------------
环境：Windows + .NET Framework 4.x（系统自带 csc.exe），不需要安装 SDK。

在 PowerShell 中进入本目录，执行：
  powershell -ExecutionPolicy Bypass -File .\build.ps1

生成：
  dist\Moji.exe        英文文件名
  dist\墨记.exe        中文文件名（内容相同）
  dist\使用说明.txt

也可以手动编译：
  C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
    /target:winexe /codepage:65001 /langversion:5 ^
    /win32icon:assets\icon.ico /win32manifest:app.manifest ^
    /out:dist\Moji.exe ^
    /reference:System.dll /reference:System.Core.dll ^
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
    /reference:System.Xml.dll ^
    src\*.cs


八、源码结构
----------------------------------------
src\Models.cs       数据模型与设置
src\NoteStore.cs    读写、搜索、回收站、导入导出
src\Theme.cs        明暗配色、字体、圆角绘制、原生窗口效果
src\Controls.cs     自绘按钮、搜索框、列表、编辑框、提示条
src\Dialogs.cs      确认框与关于窗口
src\MainForm.cs     主窗口与全部交互
src\Program.cs      启动、参数、异常处理
src\AssemblyInfo.cs 版本与程序信息
src\DemoData.cs     演示内容
src\SelfTest.cs     数据层自检
app.manifest        高 DPI 与 Windows 兼容性声明
build.ps1           一键编译
tools\IconMaker.cs  生成多尺寸图标


九、隐私
----------------------------------------
不收集任何数据，不发送任何请求，不包含统计或广告代码。
你的备忘录只存在于你指定的数据目录中。

祝你记下值得记住的事。
