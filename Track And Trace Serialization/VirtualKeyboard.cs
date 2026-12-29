using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TrackAndTrace
{
    public partial class VirtualKeyboard : UserControl
    {
        public Control TargetControl { get; set; }
        private TableLayoutPanel layout;
        private bool isShift = false;
        private bool isCapsLock = false;

        public Font KeyFont { get; set; } = new Font("Segoe UI", 12);
        public Color KeyColor { get; set; } = Color.LightGray;
        public Color TextColor { get; set; } = Color.Black;

        private readonly Dictionary<string, string> shiftSymbols = new Dictionary<string, string>
        {
            { "1", "!" }, { "2", "@" }, { "3", "#" }, { "4", "$" }, { "5", "%" },
            { "6", "^" }, { "7", "&" }, { "8", "*" }, { "9", "(" }, { "0", ")" },
            { "-", "_" }, { "=", "+" }, { ";", ":" }, { "'", "\"" }, { ",", "<" },
            { ".", ">" }, { "/", "?" }, { "\\", "|" }, { "[", "{" }, { "]", "}" }
        };

        public VirtualKeyboard()
        {
            InitializeLayout();
            BuildKeyboard();
        }

        // =====================================================
        //  REFLECTION: PHÁT KEYDOWN + KEYPRESS ĐẾN TARGETCONTROL
        // =====================================================
        private void RaiseKeyDown(Keys key)
        {
            if (TargetControl == null) return;

            var e = new KeyEventArgs(key);
            TargetControl.GetType()
                .GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(TargetControl, new object[] { e });
        }

        private void RaiseKeyPress(char c)
        {
            if (TargetControl == null) return;

            var e = new KeyPressEventArgs(c);
            TargetControl.GetType()
                .GetMethod("OnKeyPress", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(TargetControl, new object[] { e });
        }

        // =======================
        //  INIT LAYOUT
        // =======================
        private void InitializeLayout()
        {
            layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 5,
                ColumnCount = 15,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };

            for (int i = 0; i < layout.RowCount; i++)
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));

            for (int i = 0; i < layout.ColumnCount; i++)
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / layout.ColumnCount));

            this.Controls.Add(layout);
        }

        // =======================
        //  BUILD KEYBOARD
        // =======================
        private void BuildKeyboard()
        {
            AddKey("1", 0, 0); AddKey("2", 1, 0); AddKey("3", 2, 0);
            AddKey("4", 3, 0); AddKey("5", 4, 0); AddKey("6", 5, 0);
            AddKey("7", 6, 0); AddKey("8", 7, 0); AddKey("9", 8, 0);
            AddKey("0", 9, 0); AddKey("-", 10, 0); AddKey("=", 11, 0);
            AddKey("Backspace", 12, 0, 3);

            AddKey("Tab", 0, 1, 2); AddKey("Q", 2, 1); AddKey("W", 3, 1);
            AddKey("E", 4, 1); AddKey("R", 5, 1); AddKey("T", 6, 1);
            AddKey("Y", 7, 1); AddKey("U", 8, 1); AddKey("I", 9, 1);
            AddKey("O", 10, 1); AddKey("P", 11, 1); AddKey("[", 12, 1);
            AddKey("]", 13, 1); AddKey("\\", 14, 1);

            AddKey("Caps", 0, 2, 2); AddKey("A", 2, 2); AddKey("S", 3, 2);
            AddKey("D", 4, 2); AddKey("F", 5, 2); AddKey("G", 6, 2);
            AddKey("H", 7, 2); AddKey("J", 8, 2); AddKey("K", 9, 2);
            AddKey("L", 10, 2); AddKey(";", 11, 2); AddKey("'", 12, 2);
            AddKey("Enter", 13, 2, 2);

            AddKey("Shift", 0, 3, 2); AddKey("Z", 2, 3); AddKey("X", 3, 3);
            AddKey("C", 4, 3); AddKey("V", 5, 3); AddKey("B", 6, 3);
            AddKey("N", 7, 3); AddKey("M", 8, 3); AddKey(",", 9, 3);
            AddKey(".", 10, 3); AddKey("/", 11, 3); AddKey("Shift", 12, 3, 3);

            AddKey("Space", 3, 4, 9);
        }

        private void AddKey(string key, int col, int row, int colspan = 1, bool enabled = true)
        {
            Button btn = new Button
            {
                Text = key,
                Dock = DockStyle.Fill,
                Font = KeyFont,
                BackColor = KeyColor,
                ForeColor = TextColor,
                Tag = key,
                Margin = new Padding(1),
                Enabled = enabled
            };

            btn.Click += Key_Click;
            layout.Controls.Add(btn, col, row);
            layout.SetColumnSpan(btn, colspan);
        }

        // =======================
        //  KEY CLICK
        // =======================
        private void Key_Click(object sender, EventArgs e)
        {
            if (TargetControl == null) return;

            Button btn = sender as Button;
            string key = btn.Tag.ToString();

            switch (key)
            {
                case "Backspace":
                    RaiseKeyDown(Keys.Back);
                    RaiseKeyPress('\b');
                    DoBackspace();
                    break;

                case "Space":
                    RaiseKeyDown(Keys.Space);
                    RaiseKeyPress(' ');
                    InsertText(" ");
                    break;

                case "Shift":
                    isShift = !isShift;
                    RefreshKeys();
                    break;

                case "Caps":
                    isCapsLock = !isCapsLock;
                    RefreshKeys();
                    break;

                case "Enter":
                    RaiseKeyDown(Keys.Enter);
                    RaiseKeyPress('\n');
                    InsertText("\r\n");
                    break;

                case "Tab":
                    RaiseKeyDown(Keys.Tab);
                    RaiseKeyPress('\t');
                    InsertText("\t");
                    break;

                default:
                    string text = GetKeyCharacter(key);

                    RaiseKeyDown((Keys)char.ToUpper(text[0]));
                    RaiseKeyPress(text[0]);
                    InsertText(text);

                    if (isShift) { isShift = false; RefreshKeys(); }
                    break;
            }
        }

        // =======================
        //  CHARACTER LOGIC
        // =======================
        private string GetKeyCharacter(string key)
        {
            if (key.Length > 1) return key;
            bool upper = isCapsLock ^ isShift;

            if (shiftSymbols.ContainsKey(key) && isShift)
                return shiftSymbols[key];

            return upper ? key.ToUpper() : key.ToLower();
        }

        // =======================
        //  INSERT TEXT
        // =======================
        private void InsertText(string text)
        {
            if (TargetControl == null) return;

            if (TargetControl is TextBoxBase tb)
            {
                int sel = tb.SelectionStart;

                tb.Text = tb.Text.Remove(sel, tb.SelectionLength);
                tb.Text = tb.Text.Insert(sel, text);

                tb.SelectionStart = sel + text.Length;
            }
            else if (TargetControl.GetType().Name == "Guna2TextBox")
            {
                dynamic g = TargetControl;

                int sel = g.SelectionStart;

                g.Text = g.Text.Remove(sel, g.SelectionLength);
                g.Text = g.Text.Insert(sel, text);

                g.SelectionStart = sel + text.Length;
            }
        }

        private void DoBackspace()
        {
            if (TargetControl == null) return;

            if (TargetControl is TextBoxBase tb)
            {
                int pos = tb.SelectionStart;

                if (tb.SelectionLength > 0)
                {
                    tb.Text = tb.Text.Remove(pos, tb.SelectionLength);
                    tb.SelectionStart = pos;
                }
                else if (pos > 0)
                {
                    tb.Text = tb.Text.Remove(pos - 1, 1);
                    tb.SelectionStart = pos - 1;
                }
            }
            else if (TargetControl.GetType().Name == "Guna2TextBox")
            {
                dynamic g = TargetControl;
                int pos = g.SelectionStart;

                if (g.SelectionLength > 0)
                {
                    g.Text = g.Text.Remove(pos, g.SelectionLength);
                    g.SelectionStart = pos;
                }
                else if (pos > 0)
                {
                    g.Text = g.Text.Remove(pos - 1, 1);
                    g.SelectionStart = pos - 1;
                }
            }
        }

        // =======================
        //  UI REFRESH
        // =======================
        private void RefreshKeys()
        {
            foreach (Control control in layout.Controls)
            {
                if (control is Button btn)
                {
                    string key = btn.Tag.ToString();

                    if (key.Length == 1 || shiftSymbols.ContainsKey(key))
                        btn.Text = GetKeyCharacter(key);
                }
            }

            UpdateSpecialKeysUI();
        }

        private void UpdateSpecialKeysUI()
        {
            foreach (Control c in layout.Controls)
            {
                if (c is Button btn)
                {
                    if (btn.Tag.ToString() == "Shift")
                        btn.BackColor = isShift ? Color.LightBlue : KeyColor;

                    if (btn.Tag.ToString() == "Caps")
                        btn.BackColor = isCapsLock ? Color.LightBlue : KeyColor;
                }
            }
        }

        public void ResetKeyState()
        {
            isCapsLock = false;
            isShift = false;
            RefreshKeys();
        }
    }
}
