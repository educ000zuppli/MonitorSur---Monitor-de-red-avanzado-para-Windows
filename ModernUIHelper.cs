using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorSur
{
    public static class ModernUIHelper
    {
        // Paleta de colores moderna (Material Design inspirado)
        public static class Colors
        {
            // Fondos
            public static Color BackgroundDark = Color.FromArgb(15, 15, 20);
            public static Color BackgroundPanel = Color.FromArgb(22, 22, 30);
            public static Color BackgroundCard = Color.FromArgb(28, 28, 38);
            public static Color BackgroundHover = Color.FromArgb(35, 35, 48);
            
            // Acentos
            public static Color Primary = Color.FromArgb(103, 126, 255); // Azul vibrante
            public static Color PrimaryDark = Color.FromArgb(82, 101, 204);
            public static Color PrimaryLight = Color.FromArgb(140, 158, 255);
            public static Color Secondary = Color.FromArgb(156, 39, 176); // Púrpura
            public static Color Success = Color.FromArgb(76, 175, 80); // Verde
            public static Color Warning = Color.FromArgb(255, 152, 0); // Naranja
            public static Color Danger = Color.FromArgb(244, 67, 54); // Rojo
            public static Color Info = Color.FromArgb(33, 150, 243); // Azul claro
            
            // Texto
            public static Color TextPrimary = Color.FromArgb(255, 255, 255);
            public static Color TextSecondary = Color.FromArgb(180, 180, 200);
            public static Color TextTertiary = Color.FromArgb(140, 140, 160);
            
            // Bordes
            public static Color Border = Color.FromArgb(50, 50, 65);
            public static Color BorderLight = Color.FromArgb(70, 70, 85);
            
            // ListView
            public static Color ListViewBackground = Color.FromArgb(25, 25, 35);
            public static Color ListViewRowEven = Color.FromArgb(30, 30, 40);
            public static Color ListViewRowOdd = Color.FromArgb(25, 25, 35);
            public static Color ListViewRowSelected = Color.FromArgb(103, 126, 255);
            public static Color ListViewRowHover = Color.FromArgb(40, 40, 55);
        }

        // Fuentes modernas
        public static class Fonts
        {
            public static Font TitleLarge = new Font("Segoe UI", 20F, FontStyle.Bold, GraphicsUnit.Point);
            public static Font TitleMedium = new Font("Segoe UI", 16F, FontStyle.Bold, GraphicsUnit.Point);
            public static Font TitleSmall = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point);
            public static Font Body = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            public static Font BodyBold = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            public static Font Caption = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            public static Font Monospace = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);
        }

        // Método para crear botones modernos
        public static void ApplyModernButton(Button btn, Color bgColor, Color hoverColor)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = bgColor;
            btn.ForeColor = Colors.TextPrimary;
            btn.Font = Fonts.BodyBold;
            btn.Cursor = Cursors.Hand;
            
            // Ajustar padding según la altura del botón para evitar que el texto se corte
            if (btn.Height <= 40)
            {
                btn.Padding = new Padding(10, 5, 10, 5);
                btn.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
            }
            else if (btn.Height <= 45)
            {
                btn.Padding = new Padding(12, 8, 12, 8);
            }
            else
            {
                btn.Padding = new Padding(15, 10, 15, 10);
            }
            
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.UseVisualStyleBackColor = false;
            
            // Efecto hover
            btn.MouseEnter += (s, e) =>
            {
                btn.BackColor = hoverColor;
                btn.FlatAppearance.BorderColor = Colors.BorderLight;
            };
            
            btn.MouseLeave += (s, e) =>
            {
                btn.BackColor = bgColor;
                btn.FlatAppearance.BorderColor = Color.Empty;
            };
        }

        // Método para crear textboxes modernos
        public static void ApplyModernTextBox(TextBox txt)
        {
            txt.BackColor = Colors.BackgroundCard;
            txt.ForeColor = Colors.TextPrimary;
            txt.BorderStyle = BorderStyle.FixedSingle;
            txt.Font = Fonts.Body;
            
            // Eventos para borde
            txt.Enter += (s, e) =>
            {
                txt.BackColor = Colors.BackgroundHover;
            };
            
            txt.Leave += (s, e) =>
            {
                txt.BackColor = Colors.BackgroundCard;
            };
        }

        // Método para crear combobox modernos
        public static void ApplyModernComboBox(ComboBox cmb)
        {
            cmb.BackColor = Colors.BackgroundCard;
            cmb.ForeColor = Colors.TextPrimary;
            cmb.Font = Fonts.Body;
            cmb.FlatStyle = FlatStyle.Flat;
        }

        // Método para crear checkboxes modernos
        public static void ApplyModernCheckBox(CheckBox chk)
        {
            chk.ForeColor = Colors.TextSecondary;
            chk.Font = Fonts.Body;
            chk.FlatStyle = FlatStyle.Flat;
        }

        // Método para crear paneles modernos
        public static void ApplyModernPanel(Panel pnl, Color bgColor)
        {
            pnl.BackColor = bgColor;
        }

        // Método para mejorar ListView
        public static void ApplyModernListView(ListView lv)
        {
            lv.BackColor = Colors.ListViewBackground;
            lv.ForeColor = Colors.TextPrimary;
            lv.Font = Fonts.Monospace;
            lv.FullRowSelect = true;
            lv.GridLines = false;
            lv.BorderStyle = BorderStyle.None;
            lv.View = View.Details;
            lv.OwnerDraw = false;
            lv.UseCompatibleStateImageBehavior = false;
            
            // Colores de selección personalizados
            lv.HideSelection = false;
        }

        // Método para mejorar TabControl
        public static void ApplyModernTabControl(TabControl tc)
        {
            tc.Appearance = TabAppearance.FlatButtons;
            tc.BackColor = Colors.BackgroundPanel;
            tc.Font = Fonts.BodyBold;
            tc.DrawMode = TabDrawMode.OwnerDrawFixed;
            
            // Dibujar pestañas personalizadas
            tc.DrawItem += (s, e) =>
            {
                TabPage tabPage = tc.TabPages[e.Index];
                Rectangle tabBounds = tc.GetTabRect(e.Index);
                
                bool isSelected = tc.SelectedIndex == e.Index;
                Color backColor = isSelected ? Colors.Primary : Colors.BackgroundCard;
                Color textColor = isSelected ? Colors.TextPrimary : Colors.TextSecondary;
                
                using (Brush bgBrush = new SolidBrush(backColor))
                {
                    e.Graphics.FillRectangle(bgBrush, tabBounds);
                }
                
                TextRenderer.DrawText(e.Graphics, tabPage.Text, Fonts.BodyBold, tabBounds, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
        }

        // Método para crear sombra (simulada con borde)
        public static void ApplyShadow(Control ctrl)
        {
            Panel shadow = new Panel
            {
                BackColor = Color.FromArgb(0, 0, 0),
                Location = new Point(ctrl.Location.X + 2, ctrl.Location.Y + 2),
                Size = ctrl.Size,
                Enabled = false,
                Visible = false // Se puede activar si se quiere efecto de sombra
            };
        }

        // Gradiente para headers (simulado con colores)
        public static Color GetGradientColor(Color baseColor, float factor)
        {
            int r = Math.Min(255, (int)(baseColor.R * factor));
            int g = Math.Min(255, (int)(baseColor.G * factor));
            int b = Math.Min(255, (int)(baseColor.B * factor));
            return Color.FromArgb(r, g, b);
        }
    }
}

