using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ilk_uygulamam1
{
    public partial class Form1 : Form
    {
        TextBox display;
        double? firstValue = null;
        string pendingOp = null;
        bool overwrite = true;
        readonly CultureInfo tr = new CultureInfo("tr-TR");

        public Form1()
        {
            // InitializeComponent(); // Designer kullanmıyoruz

            Text = "Hesap Makinesi";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(320, 430);
            Font = new Font("Segoe UI", 11);

            // Ekran
            display = new TextBox
            {
                ReadOnly = true,
                Text = "0",
                TextAlign = HorizontalAlignment.Right,
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(display);

            // Izgara
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 5,
                Padding = new Padding(6),
            };
            for (int i = 0; i < 4; i++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            for (int i = 0; i < 5; i++) panel.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
            Controls.Add(panel);

            // Butonlar
            string[,] rows =
            {
                { "CE","C","←","÷" },
                { "7","8","9","×" },
                { "4","5","6","−" },
                { "1","2","3","+" },
                { "±","0",",","=" }
            };

            for (int r = 0; r < rows.GetLength(0); r++)
            {
                for (int c = 0; c < rows.GetLength(1); c++)
                {
                    var btn = new Button
                    {
                        Text = rows[r, c],
                        Dock = DockStyle.Fill,
                        Margin = new Padding(6)
                    };
                    // >>> ÖNEMLİ: Tıklanan butonun TEXT'ini sender'dan oku
                    btn.Click += OnButtonClick;
                    panel.Controls.Add(btn, c, r);
                }
            }

            // Klavye
            KeyPreview = true;
            KeyDown += Form1_KeyDown;
        }

        // Tıklama: text'i doğrudan butondan al
        void OnButtonClick(object sender, EventArgs e)
        {
            var t = ((Button)sender).Text;
            HandleInput(t);
        }

        // Girdi yorumlayıcı
        void HandleInput(string k)
        {
            switch (k)
            {
                case "C": ClearAll(); break;
                case "CE": ClearEntry(); break;
                case "←": Backspace(); break;
                case "+":
                case "−":
                case "×":
                case "÷":
                    SetOperator(NormalizeOp(k)); break;
                case "=": Evaluate(); break;
                case ",": InsertDecimal(); break;
                case "±": ToggleSign(); break;
                default:
                    if (k.Length == 1 && char.IsDigit(k[0])) InsertDigit(k);
                    break;
            }
        }

        string NormalizeOp(string s)
        {
            if (s == "−") return "-";
            if (s == "×") return "*";
            if (s == "÷") return "/";
            return s;
        }

        // Edit işlemleri
        void InsertDigit(string d)
        {
            if (overwrite || display.Text == "0")
            {
                display.Text = d;
                overwrite = false;
            }
            else display.Text += d;
        }

        void InsertDecimal()
        {
            string sep = tr.NumberFormat.NumberDecimalSeparator; // TR'de ","
            if (overwrite)
            {
                display.Text = "0" + sep; overwrite = false;
            }
            else if (display.Text.IndexOf(sep, StringComparison.Ordinal) < 0)
                display.Text += sep;
        }

        void ToggleSign()
        {
            if (display.Text == "0") return;
            if (display.Text.StartsWith("-", StringComparison.Ordinal))
                display.Text = display.Text.Substring(1);      // C# 7.3 uyumlu
            else
                display.Text = "-" + display.Text;
        }

        void Backspace()
        {
            if (overwrite) return;
            if (display.Text.Length > 1)
                display.Text = display.Text.Substring(0, display.Text.Length - 1); // C# 7.3 uyumlu
            else
                display.Text = "0";
        }

        void ClearEntry() { display.Text = "0"; overwrite = true; }
        void ClearAll() { firstValue = null; pendingOp = null; display.Text = "0"; overwrite = true; }

        // İşlem akışı
        void SetOperator(string op)
        {
            if (firstValue.HasValue && !overwrite)
                Evaluate(); // zincirleme hesap

            firstValue = ParseDisplay();
            pendingOp = op;
            overwrite = true;
        }

        void Evaluate()
        {
            if (!firstValue.HasValue || string.IsNullOrEmpty(pendingOp))
                return;

            double second = ParseDisplay();
            double result;

            try
            {
                switch (pendingOp)
                {
                    case "+": result = firstValue.Value + second; break;
                    case "-": result = firstValue.Value - second; break;
                    case "*": result = firstValue.Value * second; break;
                    case "/":
                        if (second == 0) throw new DivideByZeroException();
                        result = firstValue.Value / second; break;
                    default: result = second; break;
                }
            }
            catch (DivideByZeroException)
            {
                display.Text = "Sıfıra bölünemez";
                firstValue = null; pendingOp = null; overwrite = true;
                return;
            }

            display.Text = result.ToString("0.############", tr);
            firstValue = null; pendingOp = null; overwrite = true;
        }

        double ParseDisplay()
        {
            double v;
            return double.TryParse(display.Text, NumberStyles.Float, tr, out v) ? v : 0;
        }

        // Klavye kısayolları
        void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9 && !e.Shift)
            { InsertDigit(((char)e.KeyCode).ToString()); e.Handled = true; }

            else if (e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9)
            { InsertDigit((e.KeyCode - Keys.NumPad0).ToString()); e.Handled = true; }

            else if (e.KeyCode == Keys.Add || (e.Shift && e.KeyCode == Keys.Oemplus))
            { SetOperator("+"); e.Handled = true; }

            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus)
            { SetOperator("-"); e.Handled = true; }

            else if (e.KeyCode == Keys.Multiply)
            { SetOperator("*"); e.Handled = true; }

            else if (e.KeyCode == Keys.Divide || e.KeyCode == Keys.OemQuestion)
            { SetOperator("/"); e.Handled = true; }

            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Return)
            { Evaluate(); e.Handled = true; }

            else if (e.KeyCode == Keys.Decimal || e.KeyCode == Keys.Oemcomma || e.KeyCode == Keys.OemPeriod)
            { InsertDecimal(); e.Handled = true; }

            else if (e.KeyCode == Keys.Back)
            { Backspace(); e.Handled = true; }

            else if (e.KeyCode == Keys.Escape)
            { ClearAll(); e.Handled = true; }
        }
    }
}