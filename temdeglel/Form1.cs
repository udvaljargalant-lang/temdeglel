using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Drawing.Printing;
using System.Linq;

namespace temdeglel
{
    public partial class Form1 : Form
    {
        private readonly MenuStrip menu = new();
        private readonly ToolStrip tools = new();
        private readonly TabControl tabs = new();
        private readonly StatusStrip status = new();

        private readonly ToolStripStatusLabel ready = new("Ready");
        private readonly ToolStripStatusLabel info = new();

        private int fileNumber = 1;
        private bool darkMode = false;

        // Өөрийн мэдээллийг бичнэ
        private string studentName = "Оюутны нэр";
        private string studentCode = "Оюутны код";

        private RichTextBox? Editor =>
            tabs.SelectedTab?.Controls
            .OfType<RichTextBox>().FirstOrDefault();

        public Form1()
        {
            InitializeComponent();
            CreateDesign();
            CreateMenus();
            CreateToolbar();
            NewFile();
        }

        // 1. ҮНДСЭН ДИЗАЙН

        private void CreateDesign()
        {
            Text = "Тэмдэглэлийн дэвтэр";
            Size = new Size(1000, 650);
            MinimumSize = new Size(650, 400);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10);

            menu.Dock = DockStyle.Top;
            menu.BackColor = Color.WhiteSmoke;

            tools.Dock = DockStyle.Top;
            tools.BackColor = Color.WhiteSmoke;
            tools.GripStyle = ToolStripGripStyle.Hidden;

            tabs.Dock = DockStyle.Fill;
            status.Dock = DockStyle.Bottom;

            ready.Spring = true;
            ready.TextAlign = ContentAlignment.MiddleLeft;

            status.Items.Add(ready);
            status.Items.Add(info);

            Controls.Add(tabs);
            Controls.Add(status);
            Controls.Add(tools);
            Controls.Add(menu);

            MainMenuStrip = menu;

            tabs.SelectedIndexChanged +=
                (s, e) => UpdateStatus();

            FormClosing += (s, e) =>
            {
                foreach (TabPage page in tabs.TabPages)
                {
                    tabs.SelectedTab = page;

                    if (!ConfirmSave())
                    {
                        e.Cancel = true;
                        break;
                    }
                }
            };
        }

        // 2. ДЭЭД ТАЛЫН ЦЭСҮҮД

        private void CreateMenus()
        {
            // ФАЙЛ

            ToolStripMenuItem file = new("Файл");

            AddItem(file, "Шинэ файл", NewFile,
                Keys.Control | Keys.N);

            AddItem(file, "Файл нээх", OpenFile,
                Keys.Control | Keys.O);

            AddItem(file, "Хадгалах",
                () => SaveFile(false),
                Keys.Control | Keys.S);

            AddItem(file, "Өөр нэрээр хадгалах",
                () => SaveFile(true),
                Keys.Control | Keys.Shift | Keys.S);

            file.DropDownItems.Add(new ToolStripSeparator());

            AddItem(file, "Хэвлэх", PrintFile,
                Keys.Control | Keys.P);

            AddItem(file, "Таб хаах", CloseTab,
                Keys.Control | Keys.W);

            AddItem(file, "Гарах", Close);

            // ЗАСВАР

            ToolStripMenuItem edit = new("Засвар");

            AddItem(edit, "Буцаах (Undo)",
                () => Editor?.Undo(),
                Keys.Control | Keys.Z);

            AddItem(edit, "Дахин хийх (Redo)",
                () => Editor?.Redo(),
                Keys.Control | Keys.Y);

            edit.DropDownItems.Add(new ToolStripSeparator());

            AddItem(edit, "Хайчлах",
                () => Editor?.Cut(),
                Keys.Control | Keys.X);

            AddItem(edit, "Хуулах",
                () => Editor?.Copy(),
                Keys.Control | Keys.C);

            AddItem(edit, "Буулгах",
                () => Editor?.Paste(),
                Keys.Control | Keys.V);

            AddItem(edit, "Устгах", DeleteText);

            AddItem(edit, "Бүгдийг сонгох",
                () => Editor?.SelectAll(),
                Keys.Control | Keys.A);

            AddItem(edit, "Хайх", FindText,
                Keys.Control | Keys.F);

            AddItem(edit, "Солих", ReplaceText,
                Keys.Control | Keys.H);

            // ҮЗЭХ

            ToolStripMenuItem view = new("Үзэх");

            AddItem(view, "Үсгийн фонт", ChangeFont);
            AddItem(view, "Үсгийн өнгө", ChangeColor);
            AddItem(view, "Дэвсгэр өнгө", ChangeBackground);

            AddItem(view, "Томруулах", () =>
            {
                if (Editor is RichTextBox box)
                    box.ZoomFactor =
                        Math.Min(5f, box.ZoomFactor + 0.1f);
            });

            AddItem(view, "Жижигрүүлэх", () =>
            {
                if (Editor is RichTextBox box)
                    box.ZoomFactor =
                        Math.Max(0.2f, box.ZoomFactor - 0.1f);
            });

            AddItem(view, "Хэвийн хэмжээ", () =>
            {
                if (Editor is RichTextBox box)
                    box.ZoomFactor = 1f;
            });

            AddItem(view, "Мөр шилжүүлэх", () =>
            {
                if (Editor is RichTextBox box)
                    box.WordWrap = !box.WordWrap;
            });

            AddItem(view, "Хэрэгслийн мөр", () =>
            {
                tools.Visible = !tools.Visible;
            });

            AddItem(view, "Төлөвийн мөр", () =>
            {
                status.Visible = !status.Visible;
            });

            AddItem(view, "Харанхуй горим",
                () => SetTheme(true));

            AddItem(view, "Цайвар горим",
                () => SetTheme(false));

            // ВЭБ АПП

            ToolStripMenuItem web = new("Вэб Апп");

            AddItem(web, "Google",
                () => OpenWebsite("https://www.google.com"));

            AddItem(web, "YouTube",
                () => OpenWebsite("https://www.youtube.com"));

            AddItem(web, "Google Translate",
                () => OpenWebsite("https://translate.google.com"));

            AddItem(web, "Wikipedia",
                () => OpenWebsite("https://www.wikipedia.org"));

            // ЦОНХ

            ToolStripMenuItem window = new("Цонх");

            AddItem(window, "Шинэ таб", NewFile);
            AddItem(window, "Таб хаах", CloseTab);

            AddItem(window, "Дараагийн таб", () =>
            {
                if (tabs.TabCount > 0)
                    tabs.SelectedIndex =
                        (tabs.SelectedIndex + 1)
                        % tabs.TabCount;
            });

            AddItem(window, "Өмнөх таб", () =>
            {
                if (tabs.TabCount > 0)
                    tabs.SelectedIndex =
                        (tabs.SelectedIndex - 1 + tabs.TabCount)
                        % tabs.TabCount;
            });

            AddItem(window, "Цонх жижигрүүлэх", () =>
            {
                WindowState = FormWindowState.Minimized;
            });

            AddItem(window, "Цонх томруулах", () =>
            {
                WindowState = FormWindowState.Maximized;
            });

            AddItem(window, "Хэвийн цонх", () =>
            {
                WindowState = FormWindowState.Normal;
            });

            // ТУСЛАМЖ

            ToolStripMenuItem help = new("Тусламж");

            AddItem(help, "Ашиглах заавар", ShowHelp);
            AddItem(help, "Программын тухай", ShowAbout);

            // БУСАД

            ToolStripMenuItem other = new("Бусад");

            AddItem(other, "Огноо, цаг оруулах", () =>
            {
                if (Editor is RichTextBox box)
                    box.SelectedText =
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            });

            AddItem(other, "Үг тоолох", CountWords);

            AddItem(other, "Том үсэг болгох", () =>
            {
                if (Editor is RichTextBox box)
                    box.SelectedText =
                        box.SelectedText.ToUpper();
            });

            AddItem(other, "Жижиг үсэг болгох", () =>
            {
                if (Editor is RichTextBox box)
                    box.SelectedText =
                        box.SelectedText.ToLower();
            });

            AddItem(other, "Бүх текст арилгах", () =>
            {
                if (Editor is RichTextBox box &&
                    MessageBox.Show(
                        "Бүх текстийг арилгах уу?",
                        "Баталгаажуулах",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question)
                    == DialogResult.Yes)
                {
                    box.Clear();
                }
            });

            // МИНИЙ МЭДЭЭЛЭЛ

            ToolStripMenuItem about = new("Миний мэдээлэл");

            about.Alignment = ToolStripItemAlignment.Right;
            about.Click += (s, e) => ShowAbout();

            menu.Items.AddRange(new ToolStripItem[]
            {
                file, edit, view, web,
                window, help, other, about
            });
        }

        private void AddItem(
            ToolStripMenuItem parent,
            string name,
            Action action,
            Keys shortcut = Keys.None)
        {
            ToolStripMenuItem item = new(name);

            if (shortcut != Keys.None)
                item.ShortcutKeys = shortcut;

            item.Click += (s, e) => action();
            parent.DropDownItems.Add(item);
        }

        // 3. ХЭРЭГСЛИЙН ТОВЧЛУУРУУД

        private void CreateToolbar()
        {
            AddButton("📄", "Шинэ файл", NewFile);
            AddButton("📂", "Файл нээх", OpenFile);

            AddButton("💾", "Хадгалах",
                () => SaveFile(false));

            AddButton("▣", "Өөр нэрээр хадгалах",
                () => SaveFile(true));

            AddButton("🖨", "Хэвлэх", PrintFile);

            tools.Items.Add(new ToolStripSeparator());

            AddButton("✂", "Хайчлах",
                () => Editor?.Cut());

            AddButton("▤", "Хуулах",
                () => Editor?.Copy());

            AddButton("📋", "Буулгах",
                () => Editor?.Paste());

            tools.Items.Add(new ToolStripSeparator());

            AddButton("↶", "Буцаах",
                () => Editor?.Undo());

            AddButton("↷", "Дахин хийх",
                () => Editor?.Redo());

            AddButton("🔍", "Хайх", FindText);
            AddButton("↔", "Солих", ReplaceText);
            AddButton("ℹ", "Миний мэдээлэл", ShowAbout);
        }

        private void AddButton(
            string symbol, string title, Action action)
        {
            ToolStripButton button = new(symbol);

            button.Font = new Font("Segoe UI Symbol", 12);
            button.DisplayStyle =
                ToolStripItemDisplayStyle.Text;

            button.ToolTipText = title;
            button.AutoSize = false;
            button.Width = 34;
            button.Height = 32;

            button.Click += (s, e) => action();

            tools.Items.Add(button);
        }

        // 4. ШИНЭ ФАЙЛ

        private void NewFile()
        {
            TabPage page = new(
                "Тэмдэглэл" + fileNumber + ".txt");

            fileNumber++;

            RichTextBox box = new();

            box.Dock = DockStyle.Fill;
            box.BorderStyle = BorderStyle.None;
            box.Font = new Font("Consolas", 12);

            box.BackColor = darkMode
                ? Color.FromArgb(30, 30, 30)
                : Color.White;

            box.ForeColor = darkMode
                ? Color.White
                : Color.Black;

            box.AcceptsTab = true;
            box.WordWrap = true;
            box.DetectUrls = false;
            box.Modified = false;

            box.TextChanged += (s, e) =>
            {
                box.Modified = true;

                if (!page.Text.EndsWith("*"))
                    page.Text += "*";

                UpdateStatus();
            };

            box.SelectionChanged +=
                (s, e) => UpdateStatus();

            page.Controls.Add(box);

            tabs.TabPages.Add(page);
            tabs.SelectedTab = page;

            box.Focus();
            UpdateStatus();
        }

        // 5. ФАЙЛ НЭЭХ

        private void OpenFile()
        {
            using OpenFileDialog dialog = new();

            dialog.Filter =
                "Text files (*.txt)|*.txt|" +
                "Rich text (*.rtf)|*.rtf|" +
                "All files (*.*)|*.*";

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            TabPage? openedPage = null;

            try
            {
                NewFile();

                openedPage = tabs.SelectedTab;

                if (Editor is not RichTextBox box ||
                    openedPage == null)
                    return;

                if (Path.GetExtension(dialog.FileName)
                    .Equals(".rtf",
                    StringComparison.OrdinalIgnoreCase))
                {
                    box.LoadFile(dialog.FileName);
                }
                else
                {
                    box.Text = File.ReadAllText(
                        dialog.FileName);
                }

                openedPage.Tag = dialog.FileName;
                openedPage.Text =
                    Path.GetFileName(dialog.FileName);

                box.Modified = false;
                box.ClearUndo();

                ready.Text = "Файл нээгдлээ";
                UpdateStatus();
            }
            catch (Exception ex)
            {
                if (openedPage != null)
                {
                    tabs.TabPages.Remove(openedPage);
                    openedPage.Dispose();
                }

                if (tabs.TabCount == 0)
                    NewFile();

                MessageBox.Show(ex.Message, "Алдаа");
            }
        }

        // 6. ФАЙЛ ХАДГАЛАХ

        private bool SaveFile(bool saveAs)
        {
            if (Editor is not RichTextBox box ||
                tabs.SelectedTab is not TabPage page)
                return false;

            string? path = page.Tag as string;

            if (saveAs || string.IsNullOrEmpty(path))
            {
                using SaveFileDialog dialog = new();

                dialog.Filter =
                    "Text file (*.txt)|*.txt|" +
                    "Rich text file (*.rtf)|*.rtf";

                dialog.DefaultExt = "txt";
                dialog.AddExtension = true;
                dialog.FileName = page.Text.TrimEnd('*');

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return false;

                path = dialog.FileName;
            }

            try
            {
                if (Path.GetExtension(path).Equals(
                    ".rtf", StringComparison.OrdinalIgnoreCase))
                {
                    box.SaveFile(
                        path, RichTextBoxStreamType.RichText);
                }
                else
                {
                    File.WriteAllText(path, box.Text);
                }

                page.Tag = path;
                page.Text = Path.GetFileName(path);

                box.Modified = false;
                ready.Text = "Амжилттай хадгаллаа";

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Алдаа");
                return false;
            }
        }

        // 7. ХАДГАЛАХ ЭСЭХИЙГ АСУУХ

        private bool ConfirmSave()
        {
            if (Editor is not RichTextBox box ||
                !box.Modified)
                return true;

            DialogResult result = MessageBox.Show(
                "Өөрчлөлтийг хадгалах уу?",
                "Тэмдэглэлийн дэвтэр",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
                return false;

            if (result == DialogResult.Yes)
                return SaveFile(false);

            return true;
        }

        // 8. ТАБ ХААХ

        private void CloseTab()
        {
            if (tabs.SelectedTab is not TabPage page)
                return;

            if (!ConfirmSave())
                return;

            tabs.TabPages.Remove(page);
            page.Dispose();

            if (tabs.TabCount == 0)
                NewFile();

            UpdateStatus();
        }

        // 9. ТЕКСТ УСТГАХ

        private void DeleteText()
        {
            if (Editor is not RichTextBox box)
                return;

            if (box.SelectionLength > 0)
            {
                box.SelectedText = "";
            }
            else if (box.SelectionStart < box.TextLength)
            {
                box.Select(box.SelectionStart, 1);
                box.SelectedText = "";
            }
        }

        // 10. ТЕКСТ ХАЙХ

        private void FindText()
        {
            if (Editor is not RichTextBox box)
                return;

            string? word = InputDialog(
                "Хайх", "Хайх үгээ бичнэ үү:");

            if (string.IsNullOrEmpty(word))
                return;

            int start =
                box.SelectionStart + box.SelectionLength;

            int index = box.Text.IndexOf(
                word, start,
                StringComparison.OrdinalIgnoreCase);

            if (index == -1)
            {
                index = box.Text.IndexOf(
                    word, StringComparison.OrdinalIgnoreCase);
            }

            if (index >= 0)
            {
                box.Select(index, word.Length);
                box.Focus();
                box.ScrollToCaret();

                ready.Text = "Үг олдлоо";
            }
            else
            {
                MessageBox.Show("Хайсан үг олдсонгүй.");
            }
        }

        // 11. ТЕКСТ СОЛИХ

        private void ReplaceText()
        {
            if (Editor is not RichTextBox box)
                return;

            string? oldText = InputDialog(
                "Солих", "Солих үгээ бичнэ үү:");

            if (string.IsNullOrEmpty(oldText))
                return;

            string? newText = InputDialog(
                "Солих", "Шинэ үгээ бичнэ үү:");

            if (newText == null)
                return;

            if (!box.Text.Contains(oldText))
            {
                MessageBox.Show("Солих үг олдсонгүй.");
                return;
            }

            box.SelectAll();
            box.SelectedText =
                box.SelectedText.Replace(oldText, newText);

            box.Modified = true;

            ready.Text = "Солих үйлдэл дууслаа";
        }

        // 12. ОРОЛТ АВАХ ЦОНХ

        private string? InputDialog(
            string title, string message)
        {
            using Form form = new();

            form.Text = title;
            form.ClientSize = new Size(350, 145);

            form.StartPosition =
                FormStartPosition.CenterParent;

            form.FormBorderStyle =
                FormBorderStyle.FixedDialog;

            form.MaximizeBox = false;
            form.MinimizeBox = false;

            Label label = new();
            label.Text = message;
            label.SetBounds(15, 15, 320, 25);

            TextBox input = new();
            input.SetBounds(15, 45, 320, 30);

            Button ok = new();
            ok.Text = "OK";
            ok.SetBounds(165, 95, 75, 30);
            ok.DialogResult = DialogResult.OK;

            Button cancel = new();
            cancel.Text = "Болих";
            cancel.SetBounds(250, 95, 85, 30);
            cancel.DialogResult = DialogResult.Cancel;

            form.Controls.AddRange(new Control[]
            {
                label, input, ok, cancel
            });

            form.AcceptButton = ok;
            form.CancelButton = cancel;
            form.ActiveControl = input;

            return form.ShowDialog(this) == DialogResult.OK
                ? input.Text
                : null;
        }

        // 13. ФОНТ СОЛИХ

        private void ChangeFont()
        {
            if (Editor is not RichTextBox box)
                return;

            using FontDialog dialog = new();

            dialog.Font = box.Font;

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                box.Font = dialog.Font;
            }
        }

        // 14. ҮСГИЙН ӨНГӨ

        private void ChangeColor()
        {
            if (Editor is not RichTextBox box)
                return;

            using ColorDialog dialog = new();

            dialog.Color = box.ForeColor;

            if (dialog.ShowDialog(this) == DialogResult.OK)
                box.ForeColor = dialog.Color;
        }

        // 15. ДЭВСГЭР ӨНГӨ

        private void ChangeBackground()
        {
            if (Editor is not RichTextBox box)
                return;

            using ColorDialog dialog = new();

            dialog.Color = box.BackColor;

            if (dialog.ShowDialog(this) == DialogResult.OK)
                box.BackColor = dialog.Color;
        }

        // 16. ХАРАНХУЙ, ЦАЙВАР ГОРИМ

        private void SetTheme(bool dark)
        {
            darkMode = dark;

            foreach (TabPage page in tabs.TabPages)
            {
                RichTextBox? box = page.Controls
                    .OfType<RichTextBox>().FirstOrDefault();

                if (box == null)
                    continue;

                box.BackColor = dark
                    ? Color.FromArgb(30, 30, 30)
                    : Color.White;

                box.ForeColor = dark
                    ? Color.White
                    : Color.Black;
            }

            ready.Text = dark
                ? "Харанхуй горим"
                : "Цайвар горим";
        }

        // 17. ВЭБ ХУУДАС НЭЭХ

        private void OpenWebsite(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Алдаа");
            }
        }

        // 18. ХЭВЛЭХ

        private void PrintFile()
        {
            if (Editor is not RichTextBox box)
                return;

            using PrintDocument document = new();
            using Font printFont = new("Arial", 12);

            string original = box.Text;
            string remaining = original;

            document.BeginPrint += (s, e) =>
            {
                remaining = original;
            };

            document.PrintPage += (s, e) =>
            {
                if (e.Graphics is not Graphics graphics)
                {
                    e.HasMorePages = false;
                    return;
                }

                graphics.MeasureString(
                    remaining,
                    printFont,
                    e.MarginBounds.Size,
                    StringFormat.GenericTypographic,
                    out int characters,
                    out int lines);

                if (characters <= 0)
                {
                    e.HasMorePages = false;
                    return;
                }

                graphics.DrawString(
                    remaining.Substring(0, characters),
                    printFont,
                    Brushes.Black,
                    e.MarginBounds,
                    StringFormat.GenericTypographic);

                remaining = remaining.Substring(characters);

                e.HasMorePages = remaining.Length > 0;
            };

            using PrintDialog dialog = new();

            dialog.Document = document;

            try
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    document.Print();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Хэвлэх алдаа");
            }
        }

        // 19. ҮГ ТООЛОХ

        private void CountWords()
        {
            if (Editor is not RichTextBox box)
                return;

            int words = box.Text.Split(
                new char[] { ' ', '\n', '\r', '\t' },
                StringSplitOptions.RemoveEmptyEntries).Length;

            MessageBox.Show(
                "Үгийн тоо: " + words +
                "\nТэмдэгтийн тоо: " + box.TextLength +
                "\nМөрийн тоо: " +
                Math.Max(1, box.Lines.Length),
                "Текстийн мэдээлэл",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // 20. ДООД ТАЛЫН МЭДЭЭЛЭЛ

        private void UpdateStatus()
        {
            if (Editor is not RichTextBox box)
            {
                info.Text = "";
                return;
            }

            int position = box.SelectionStart;

            int line = box.GetLineFromCharIndex(position);

            int first = box.GetFirstCharIndexFromLine(line);

            int column = position - Math.Max(0, first);

            info.Text =
                "Мөр: " + (line + 1) +
                "   Багана: " + (column + 1) +
                "   Line: " + Math.Max(1, box.Lines.Length) +
                "   Тэмдэгт: " + box.TextLength;
        }

        // 21. АШИГЛАХ ЗААВАР

        private void ShowHelp()
        {
            MessageBox.Show(
                "ТЭМДЭГЛЭЛИЙН ДЭВТЭР\n\n" +
                "Ctrl + N : Шинэ файл\n" +
                "Ctrl + O : Файл нээх\n" +
                "Ctrl + S : Хадгалах\n" +
                "Ctrl + P : Хэвлэх\n" +
                "Ctrl + Z : Буцаах\n" +
                "Ctrl + Y : Дахин хийх\n" +
                "Ctrl + X : Хайчлах\n" +
                "Ctrl + C : Хуулах\n" +
                "Ctrl + V : Буулгах\n" +
                "Ctrl + F : Хайх\n" +
                "Ctrl + H : Солих\n" +
                "Ctrl + A : Бүгдийг сонгох\n" +
                "Ctrl + W : Таб хаах",
                "Ашиглах заавар",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // 22. МИНИЙ МЭДЭЭЛЭЛ

        private void ShowAbout()
        {
            using Form about = new();

            about.Text = "About";
            about.ClientSize = new Size(420, 305);

            about.StartPosition =
                FormStartPosition.CenterParent;

            about.FormBorderStyle =
                FormBorderStyle.FixedDialog;

            about.MaximizeBox = false;
            about.MinimizeBox = false;

            about.BackColor =
                Color.FromArgb(0, 128, 128);

            Label title = new();

            title.Text = "Тэмдэглэлийн дэвтэр";

            title.Font = new Font(
                "Segoe UI", 15, FontStyle.Bold);

            title.ForeColor = Color.White;

            title.SetBounds(24, 20, 375, 35);

            Label details = new();

            details.Text =
                "Version 1.0\n\n" +
                "Copyright : © 2026 МУБИС\n\n" +
                "All rights reserved\n\n" +
                "Оюутан: " + "M.IT24D022" + "\n\n" +
                "Оюутны код: " +  "M.IT24D022"
                ;

            details.Font = new Font("Segoe UI", 11);
            details.ForeColor = Color.White;

            details.SetBounds(24, 65, 380, 195);

            Button ok = new();

            ok.Text = "OK";
            ok.ForeColor = Color.White;

            ok.BackColor =
                Color.FromArgb(0, 105, 105);

            ok.FlatStyle = FlatStyle.Flat;

            ok.FlatAppearance.BorderColor = Color.White;

            ok.SetBounds(320, 265, 75, 27);

            ok.Click += (s, e) => about.Close();

            about.Controls.Add(title);
            about.Controls.Add(details);
            about.Controls.Add(ok);

            about.AcceptButton = ok;
            about.ShowDialog(this);
        }
    }
}
