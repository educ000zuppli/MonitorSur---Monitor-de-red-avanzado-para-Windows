// Form1.cs - Monitor de Red con Navegación por Pestañas
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Http;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.IO;

namespace MonitorSur
{
    public partial class Form1 : Form
    {
        private ListView mainListView;
        private System.Windows.Forms.Timer refreshTimer;
        private System.Windows.Forms.Timer processMonitorTimer; // Timer separado para monitorear procesos nuevos
        private CheckBox autoRefreshCheckBox;
        private Button refreshButton;
        private Button switchViewButton;
        private Button homeButton;
        private Button infoButton;
        private Label statusLabel;
        private Label titleLabel;
        private Label creditsLabel;
        private Panel headerPanel;
        private TabControl mainTabControl;
        private TextBox searchTextBox;
        private CheckBox filterWithConnections;
        private CheckBox filterEstablished;
        private CheckBox filterListening;
        private ComboBox filterCountryComboBox;
        private NotifyIcon notifyIcon;
        private CheckBox enableNotificationsCheckBox;
        private CheckBox addToStartupCheckBox;
        private ListView firewallRulesListView;
        private Button deleteFirewallRuleButton;
        private Button refreshFirewallRulesButton;
        private ListView notificationHistoryListView;
        private TextBox blockIPTextBox;
        private Button blockIPButton;
        private ListView blockedIPsListView;
        private Button unblockIPButton;
        private List<NotificationHistoryItem> notificationHistory = new List<NotificationHistoryItem>();
        private List<BlockedIPItem> blockedIPsHistory = new List<BlockedIPItem>();
        private Dictionary<string, GeoLocationInfo> geoLocationCache = new Dictionary<string, GeoLocationInfo>();
        private HashSet<int> knownProcesses = new HashSet<int>();
        private Dictionary<int, DateTime> processFirstSeen = new Dictionary<int, DateTime>();
        private Dictionary<int, bool> processNotified = new Dictionary<int, bool>(); // Para evitar notificaciones múltiples del mismo proceso
        private HashSet<string> ignoredBrowsers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "firefox", "msedge", "edge", "opera", "brave", "vivaldi", 
            "safari", "iexplore", "browser", "chromium", "waterfox", "palemoon"
        };
        private HttpClient httpClient = new HttpClient();
        private bool isRefreshing = false;
        private bool isClosing = false;
        private bool isUpdatingFilter = false;
        private int lastSortedColumn = -1;
        private SortOrder currentSortOrder = SortOrder.None;
        private bool isRefreshingConnections = false; // Para evitar múltiples actualizaciones simultáneas
        private Dictionary<string, int> cachedConnectionPIDs = new Dictionary<string, int>(); // Cache de PIDs de conexiones
        private DateTime lastNetstatUpdate = DateTime.MinValue; // Última vez que se actualizó netstat
        private const int NETSTAT_CACHE_SECONDS = 3; // Cachear resultados de netstat por 3 segundos

        private Dictionary<string, ConnectionInfo> connections = new Dictionary<string, ConnectionInfo>();
        private Dictionary<int, List<ConnectionInfo>> processConnections = new Dictionary<int, List<ConnectionInfo>>();

        private enum ViewMode { Processes, Connections, ProcessConnections }
        private ViewMode currentView = ViewMode.Processes;
        private int selectedProcessPID = 0;
        private string selectedProcessName = "";

        public Form1()
        {
            InitializeComponent();
            // Configurar icono del formulario
            try
            {
                // Intentar cargar desde recursos o usar icono del sistema
                this.Icon = SystemIcons.Application;
            }
            catch
            {
                this.Icon = SystemIcons.Information;
            }
            SetupUI();
            SetupTimer();
            SetupNotifications();
            httpClient.Timeout = TimeSpan.FromSeconds(5);
            // Verificar estado de startup después de crear los controles
            CheckStartupStatus();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            
            // Asegurar que la ventana se muestre
            this.WindowState = FormWindowState.Normal;
            this.Show();
            this.Activate();
            this.BringToFront();
            
            RefreshData();
            
            // Inicializar lista de procesos conocidos para evitar notificaciones de procesos existentes al inicio
            // Estos procesos se limpiarán cuando terminen, permitiendo monitorear nuevas ejecuciones
            knownProcesses = Process.GetProcesses().Select(p => p.Id).ToHashSet();
            
            // Mostrar mensaje de bienvenida si el programa está configurado para iniciar con Windows
            ShowWelcomeMessageIfStartup();
        }

        private void ShowWelcomeMessageIfStartup()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null)
                    {
                        string appName = "MonitorSur";
                        if (key.GetValue(appName) != null)
                        {
                            // El programa está configurado para iniciar con Windows
                            // Mostrar mensaje de bienvenida después de un pequeño delay para que la UI esté lista
                            Task.Delay(500).ContinueWith(t =>
                            {
                                if (this.InvokeRequired)
                                {
                                    this.Invoke(new Action(() =>
                                    {
                                        MessageBox.Show(
                                            "Bienvenido. Escuchando conexiones - Monitor Sur",
                                            "MonitorSur",
                                            MessageBoxButtons.OK,
                                            MessageBoxIcon.Information);
                                    }));
                                }
                                else
                                {
                                    MessageBox.Show(
                                        "Bienvenido. Escuchando conexiones - Monitor Sur",
                                        "MonitorSur",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Information);
                                }
                            });
                        }
                    }
                }
            }
            catch { }
        }

        private void SetupUI()
        {
            // Configuración del formulario con diseño moderno
            this.Text = "MonitorSur - Monitor de Red Avanzado";
            this.Size = new Size(1650, 950);
            this.BackColor = ModernUIHelper.Colors.BackgroundDark;
            this.ForeColor = ModernUIHelper.Colors.TextPrimary;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            
            // Manejar el cierre para minimizar a la bandeja
            this.FormClosing += Form1_FormClosing;

            // Panel superior moderno (aumentado para créditos)
            headerPanel = new Panel
            {
                Height = 95,
                Dock = DockStyle.Top,
                BackColor = ModernUIHelper.Colors.BackgroundPanel,
                Padding = new Padding(20, 15, 20, 15)
            };
            ModernUIHelper.ApplyModernPanel(headerPanel, ModernUIHelper.Colors.BackgroundPanel);
            
            // Panel para botones de navegación (arriba de las pestañas)
            Panel navPanel = new Panel
            {
                Height = 50,
                Dock = DockStyle.Top,
                BackColor = ModernUIHelper.Colors.BackgroundCard,
                Padding = new Padding(15, 10, 15, 10)
            };
            ModernUIHelper.ApplyModernPanel(navPanel, ModernUIHelper.Colors.BackgroundCard);

            titleLabel = new Label
            {
                Text = "📊 Procesos Activos",
                Font = ModernUIHelper.Fonts.TitleLarge,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(20, 12)
            };

            Label subtitleLabel = new Label
            {
                Text = "Doble click en un proceso para ver sus conexiones",
                Font = ModernUIHelper.Fonts.Caption,
                ForeColor = ModernUIHelper.Colors.TextTertiary,
                AutoSize = true,
                Location = new Point(20, 48)
            };

            refreshButton = new Button
            {
                Text = "🔄 Actualizar",
                Location = new Point(520, 15),
                Size = new Size(140, 45),
            };
            ModernUIHelper.ApplyModernButton(refreshButton, ModernUIHelper.Colors.Primary, ModernUIHelper.Colors.PrimaryLight);
            refreshButton.Click += RefreshButton_Click;

            switchViewButton = new Button
            {
                Text = "🌐 Ver Conexiones de Red",
                Location = new Point(680, 15),
                Size = new Size(220, 45),
            };
            ModernUIHelper.ApplyModernButton(switchViewButton, ModernUIHelper.Colors.Secondary, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Secondary, 1.2f));
            switchViewButton.Click += SwitchViewButton_Click;

            // Botón de inicio (arriba de las pestañas)
            homeButton = new Button
            {
                Text = "🏠 Inicio",
                Location = new Point(920, 15),
                Size = new Size(140, 45),
                Visible = true
            };
            ModernUIHelper.ApplyModernButton(homeButton, ModernUIHelper.Colors.BackgroundCard, ModernUIHelper.Colors.BackgroundHover);
            homeButton.Click += HomeButton_Click;

            // Botón de información
            infoButton = new Button
            {
                Text = "ℹ️",
                Location = new Point(1540, 15),
                Size = new Size(40, 40),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };
            infoButton.FlatAppearance.BorderSize = 0;
            infoButton.BackColor = ModernUIHelper.Colors.BackgroundPanel;
            infoButton.ForeColor = ModernUIHelper.Colors.PrimaryLight;
            infoButton.Cursor = Cursors.Hand;
            infoButton.Click += InfoButton_Click;
            
            // Efecto hover para botón info
            infoButton.MouseEnter += (s, e) => {
                infoButton.BackColor = ModernUIHelper.Colors.BackgroundHover;
                infoButton.ForeColor = ModernUIHelper.Colors.Primary;
            };
            infoButton.MouseLeave += (s, e) => {
                infoButton.BackColor = ModernUIHelper.Colors.BackgroundPanel;
                infoButton.ForeColor = ModernUIHelper.Colors.PrimaryLight;
            };

            autoRefreshCheckBox = new CheckBox
            {
                Text = "⏱️ Auto-actualizar (3s)",
                Location = new Point(1090, 28),
                AutoSize = true,
                Checked = false
            };
            ModernUIHelper.ApplyModernCheckBox(autoRefreshCheckBox);
            autoRefreshCheckBox.CheckedChanged += AutoRefreshCheckBox_CheckedChanged;

            statusLabel = new Label
            {
                Text = "● Listo",
                Location = new Point(1280, 30),
                AutoSize = true,
                ForeColor = ModernUIHelper.Colors.Success,
                Font = ModernUIHelper.Fonts.Caption
            };

            // Créditos
            creditsLabel = new Label
            {
                Text = "Creado por @souuljaaa",
                Location = new Point(20, 65),
                AutoSize = true,
                ForeColor = ModernUIHelper.Colors.TextTertiary,
                Font = ModernUIHelper.Fonts.Caption,
                Cursor = Cursors.Hand
            };
            creditsLabel.Click += CreditsLabel_Click;
            creditsLabel.MouseEnter += (s, e) => {
                creditsLabel.ForeColor = ModernUIHelper.Colors.Primary;
                creditsLabel.Font = new Font(ModernUIHelper.Fonts.Caption, FontStyle.Underline);
            };
            creditsLabel.MouseLeave += (s, e) => {
                creditsLabel.ForeColor = ModernUIHelper.Colors.TextTertiary;
                creditsLabel.Font = ModernUIHelper.Fonts.Caption;
            };

            headerPanel.Controls.AddRange(new Control[] {
                titleLabel, subtitleLabel, refreshButton, switchViewButton,
                homeButton, autoRefreshCheckBox, statusLabel, infoButton, creditsLabel
            });

            // Panel de filtros y opciones moderno
            Panel filterPanel = new Panel
            {
                Height = 130,
                Dock = DockStyle.Top,
                Padding = new Padding(15, 12, 15, 12)
            };
            ModernUIHelper.ApplyModernPanel(filterPanel, ModernUIHelper.Colors.BackgroundCard);

            Label searchLabel = new Label
            {
                Text = "🔍 Búsqueda:",
                Location = new Point(15, 15),
                AutoSize = true,
                ForeColor = ModernUIHelper.Colors.TextSecondary,
                Font = ModernUIHelper.Fonts.BodyBold
            };

            searchTextBox = new TextBox
            {
                Location = new Point(110, 12),
                Size = new Size(320, 28),
            };
            ModernUIHelper.ApplyModernTextBox(searchTextBox);
            searchTextBox.TextChanged += SearchTextBox_TextChanged;

            filterWithConnections = new CheckBox
            {
                Text = "✓ Solo con conexiones",
                Location = new Point(450, 18),
                AutoSize = true,
            };
            ModernUIHelper.ApplyModernCheckBox(filterWithConnections);
            filterWithConnections.CheckedChanged += Filter_CheckedChanged;

            filterEstablished = new CheckBox
            {
                Text = "✓ Solo establecidas",
                Location = new Point(600, 18),
                AutoSize = true,
            };
            ModernUIHelper.ApplyModernCheckBox(filterEstablished);
            filterEstablished.CheckedChanged += Filter_CheckedChanged;

            filterListening = new CheckBox
            {
                Text = "✓ Solo listening",
                Location = new Point(750, 18),
                AutoSize = true,
            };
            ModernUIHelper.ApplyModernCheckBox(filterListening);
            filterListening.CheckedChanged += Filter_CheckedChanged;

            Label countryLabel = new Label
            {
                Text = "🌍 País:",
                Location = new Point(15, 55),
                AutoSize = true,
                ForeColor = ModernUIHelper.Colors.TextSecondary,
                Font = ModernUIHelper.Fonts.BodyBold
            };

            filterCountryComboBox = new ComboBox
            {
                Location = new Point(90, 52),
                Size = new Size(220, 28),
                DropDownStyle = ComboBoxStyle.DropDown
            };
            ModernUIHelper.ApplyModernComboBox(filterCountryComboBox);
            filterCountryComboBox.Items.Add("Todos los países");
            filterCountryComboBox.SelectedIndex = 0;
            filterCountryComboBox.SelectedIndexChanged += Filter_CheckedChanged;

            enableNotificationsCheckBox = new CheckBox
            {
                Text = "🔔 Notificaciones de programas nuevos",
                Location = new Point(330, 55),
                AutoSize = true,
                Checked = true
            };
            ModernUIHelper.ApplyModernCheckBox(enableNotificationsCheckBox);

            addToStartupCheckBox = new CheckBox
            {
                Text = "▶️ Agregar al inicio de Windows",
                Location = new Point(630, 55),
                AutoSize = true,
            };
            ModernUIHelper.ApplyModernCheckBox(addToStartupCheckBox);
            addToStartupCheckBox.CheckedChanged += AddToStartupCheckBox_CheckedChanged;

            filterPanel.Controls.AddRange(new Control[] {
                searchLabel, searchTextBox, filterWithConnections, filterEstablished,
                filterListening, countryLabel, filterCountryComboBox,
                enableNotificationsCheckBox, addToStartupCheckBox
            });

            // TabControl principal moderno
            mainTabControl = new TabControl
            {
                Dock = DockStyle.Fill,
            };
            ModernUIHelper.ApplyModernTabControl(mainTabControl);
            mainTabControl.SelectedIndexChanged += MainTabControl_SelectedIndexChanged;

            // Pestaña 1: Procesos y Conexiones
            TabPage monitorTab = new TabPage("📊 Monitor");
            monitorTab.BackColor = ModernUIHelper.Colors.BackgroundDark;

            mainListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                Padding = new Padding(10)
            };
            ModernUIHelper.ApplyModernListView(mainListView);

            mainListView.DoubleClick += MainListView_DoubleClick;
            mainListView.MouseClick += MainListView_MouseClick;
            mainListView.ColumnClick += MainListView_ColumnClick;

            monitorTab.Controls.Add(mainListView);
            mainTabControl.TabPages.Add(monitorTab);

            // Pestaña 2: Reglas de Firewall
            TabPage firewallTab = new TabPage("🔥 Firewall");
            firewallTab.BackColor = ModernUIHelper.Colors.BackgroundDark;

            Panel firewallPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ModernUIHelper.Colors.BackgroundDark
            };
            ModernUIHelper.ApplyModernPanel(firewallPanel, ModernUIHelper.Colors.BackgroundDark);

            Panel firewallButtonPanel = new Panel
            {
                Height = 80,
                Dock = DockStyle.Top,
                Padding = new Padding(20, 15, 20, 15),
                BackColor = ModernUIHelper.Colors.BackgroundCard
            };
            ModernUIHelper.ApplyModernPanel(firewallButtonPanel, ModernUIHelper.Colors.BackgroundCard);

            refreshFirewallRulesButton = new Button
            {
                Text = "🔄 Actualizar Reglas",
                Location = new Point(20, 15),
                Size = new Size(240, 45),
                AutoSize = false,
            };
            ModernUIHelper.ApplyModernButton(refreshFirewallRulesButton, ModernUIHelper.Colors.Info, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Info, 1.2f));
            refreshFirewallRulesButton.Click += RefreshFirewallRulesButton_Click;

            deleteFirewallRuleButton = new Button
            {
                Text = "🗑️ Eliminar Regla Seleccionada",
                Location = new Point(280, 15),
                Size = new Size(320, 45),
                AutoSize = false,
            };
            ModernUIHelper.ApplyModernButton(deleteFirewallRuleButton, ModernUIHelper.Colors.Danger, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Danger, 1.2f));
            deleteFirewallRuleButton.Click += DeleteFirewallRuleButton_Click;

            firewallButtonPanel.Controls.AddRange(new Control[] { refreshFirewallRulesButton, deleteFirewallRuleButton });

            firewallRulesListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
            };
            ModernUIHelper.ApplyModernListView(firewallRulesListView);
            firewallRulesListView.Columns.Add("Nombre", 300);
            firewallRulesListView.Columns.Add("Dirección", 100);
            firewallRulesListView.Columns.Add("Protocolo", 100);
            firewallRulesListView.Columns.Add("IP Remota", 200);
            firewallRulesListView.Columns.Add("Acción", 100);
            firewallRulesListView.Columns.Add("Estado", 100);
            firewallRulesListView.Columns.Add("Fecha Creación", 200);

            firewallPanel.Controls.Add(firewallRulesListView);
            firewallPanel.Controls.Add(firewallButtonPanel);

            firewallTab.Controls.Add(firewallPanel);
            mainTabControl.TabPages.Add(firewallTab);

            // Pestaña 3: Historial de Notificaciones
            TabPage historyTab = new TabPage("📋 Historial");
            historyTab.BackColor = ModernUIHelper.Colors.BackgroundDark;

            Panel historyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ModernUIHelper.Colors.BackgroundDark
            };
            ModernUIHelper.ApplyModernPanel(historyPanel, ModernUIHelper.Colors.BackgroundDark);

            Panel historyButtonPanel = new Panel
            {
                Height = 60,
                Dock = DockStyle.Top,
                Padding = new Padding(20, 15, 20, 15),
                BackColor = ModernUIHelper.Colors.BackgroundCard
            };
            ModernUIHelper.ApplyModernPanel(historyButtonPanel, ModernUIHelper.Colors.BackgroundCard);

            Label historyTitleLabel = new Label
            {
                Text = "📋 Historial de las últimas 5 notificaciones",
                Font = ModernUIHelper.Fonts.TitleSmall,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(20, 18)
            };

            Button clearHistoryButton = new Button
            {
                Text = "🗑️ Limpiar Historial",
                Location = new Point(500, 10),
                Size = new Size(200, 40),
            };
            ModernUIHelper.ApplyModernButton(clearHistoryButton, ModernUIHelper.Colors.Danger, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Danger, 1.2f));
            clearHistoryButton.Click += ClearHistoryButton_Click;

            historyButtonPanel.Controls.AddRange(new Control[] { historyTitleLabel, clearHistoryButton });

            notificationHistoryListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
            };
            ModernUIHelper.ApplyModernListView(notificationHistoryListView);
            notificationHistoryListView.Columns.Add("Fecha/Hora", 180);
            notificationHistoryListView.Columns.Add("Programa", 200);
            notificationHistoryListView.Columns.Add("IP", 150);
            notificationHistoryListView.Columns.Add("Puerto", 100);
            notificationHistoryListView.Columns.Add("País", 150);
            notificationHistoryListView.Columns.Add("Estado", 100);
            notificationHistoryListView.MouseClick += NotificationHistoryListView_MouseClick;

            historyPanel.Controls.Add(notificationHistoryListView);
            historyPanel.Controls.Add(historyButtonPanel);

            historyTab.Controls.Add(historyPanel);
            mainTabControl.TabPages.Add(historyTab);

            // Pestaña 4: Bloquear IP
            TabPage blockIPTab = new TabPage("🚫 Bloquear IP");
            blockIPTab.BackColor = ModernUIHelper.Colors.BackgroundDark;

            Panel blockIPPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ModernUIHelper.Colors.BackgroundDark,
                Padding = new Padding(30)
            };
            ModernUIHelper.ApplyModernPanel(blockIPPanel, ModernUIHelper.Colors.BackgroundDark);

            Label blockIPTitleLabel = new Label
            {
                Text = "🚫 Bloquear IP en Firewall",
                Font = ModernUIHelper.Fonts.TitleLarge,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(30, 30)
            };

            Label blockIPDescriptionLabel = new Label
            {
                Text = "Ingrese una dirección IP para bloquear todas las conexiones entrantes y salientes desde/hacia esa IP.",
                Font = ModernUIHelper.Fonts.Body,
                ForeColor = ModernUIHelper.Colors.TextSecondary,
                AutoSize = true,
                Location = new Point(30, 70),
                Size = new Size(700, 50)
            };

            Label ipLabel = new Label
            {
                Text = "Dirección IP:",
                Font = ModernUIHelper.Fonts.BodyBold,
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                AutoSize = true,
                Location = new Point(30, 140)
            };

            blockIPTextBox = new TextBox
            {
                Location = new Point(30, 165),
                Size = new Size(400, 35),
                Font = ModernUIHelper.Fonts.Body
            };
            ModernUIHelper.ApplyModernTextBox(blockIPTextBox);
            
            // Agregar label de ejemplo debajo del TextBox
            Label ipExampleLabel = new Label
            {
                Text = "Ejemplo: 192.168.1.100 o 8.8.8.8",
                Font = ModernUIHelper.Fonts.Caption,
                ForeColor = ModernUIHelper.Colors.TextTertiary,
                AutoSize = true,
                Location = new Point(30, 203)
            };

            blockIPButton = new Button
            {
                Text = "🚫 Bloquear IP (Entrada y Salida)",
                Location = new Point(450, 163),
                Size = new Size(320, 45),
            };
            ModernUIHelper.ApplyModernButton(blockIPButton, ModernUIHelper.Colors.Danger, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Danger, 1.2f));
            blockIPButton.Click += BlockIPButton_Click;

            Label infoLabel = new Label
            {
                Text = "⚠️ Nota: Esta acción creará reglas permanentes en el Firewall de Windows.\n" +
                       "Se bloquearán tanto las conexiones entrantes como salientes para la IP especificada.\n" +
                       "Se requiere ejecutar como Administrador.",
                Font = ModernUIHelper.Fonts.Caption,
                ForeColor = ModernUIHelper.Colors.Warning,
                AutoSize = true,
                Location = new Point(30, 220),
                Size = new Size(700, 60)
            };

            // Panel para historial de IPs bloqueadas
            Panel blockedIPsPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 350,
                BackColor = ModernUIHelper.Colors.BackgroundCard,
                Padding = new Padding(20)
            };
            ModernUIHelper.ApplyModernPanel(blockedIPsPanel, ModernUIHelper.Colors.BackgroundCard);

            Label blockedIPsTitleLabel = new Label
            {
                Text = "📋 Historial de IPs Bloqueadas Manualmente",
                Font = ModernUIHelper.Fonts.TitleSmall,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(20, 18)
            };

            unblockIPButton = new Button
            {
                Text = "🔓 Desbloquear IP Seleccionada",
                Location = new Point(500, 10),
                Size = new Size(270, 40),
            };
            ModernUIHelper.ApplyModernButton(unblockIPButton, ModernUIHelper.Colors.Warning, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Warning, 1.2f));
            unblockIPButton.Click += UnblockIPButton_Click;

            Button refreshBlockedIPsButton = new Button
            {
                Text = "🔄 Actualizar",
                Location = new Point(780, 10),
                Size = new Size(130, 40),
            };
            ModernUIHelper.ApplyModernButton(refreshBlockedIPsButton, ModernUIHelper.Colors.Info, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Info, 1.2f));
            refreshBlockedIPsButton.Click += RefreshBlockedIPsButton_Click;

            Panel blockedIPsHeaderPanel = new Panel
            {
                Height = 65,
                Dock = DockStyle.Top,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = ModernUIHelper.Colors.BackgroundCard
            };
            blockedIPsHeaderPanel.Controls.AddRange(new Control[] { blockedIPsTitleLabel, unblockIPButton, refreshBlockedIPsButton });

            blockedIPsListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
            };
            ModernUIHelper.ApplyModernListView(blockedIPsListView);
            blockedIPsListView.Columns.Add("IP", 180);
            blockedIPsListView.Columns.Add("Fecha/Hora Bloqueo", 200);
            blockedIPsListView.Columns.Add("Regla Entrada", 300);
            blockedIPsListView.Columns.Add("Regla Salida", 300);
            blockedIPsListView.Columns.Add("Estado", 100);
            blockedIPsListView.MouseClick += BlockedIPsListView_MouseClick;

            blockedIPsPanel.Controls.Add(blockedIPsListView);
            blockedIPsPanel.Controls.Add(blockedIPsHeaderPanel);

            blockIPPanel.Controls.AddRange(new Control[] {
                blockIPTitleLabel, blockIPDescriptionLabel, ipLabel, blockIPTextBox,
                ipExampleLabel, blockIPButton, infoLabel
            });

            // Contenedor principal que incluye el panel de bloqueo y el historial
            Panel mainBlockIPPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ModernUIHelper.Colors.BackgroundDark
            };
            mainBlockIPPanel.Controls.Add(blockedIPsPanel);
            mainBlockIPPanel.Controls.Add(blockIPPanel);

            blockIPTab.Controls.Add(mainBlockIPPanel);
            mainTabControl.TabPages.Add(blockIPTab);

            // Mover botón inicio al panel de navegación
            homeButton.Parent = navPanel;
            homeButton.Location = new Point(15, 5);
            
            // Agregar controles al formulario (orden importante para Dock)
            // Primero los que están abajo, luego los de arriba
            this.Controls.Add(mainTabControl);
            this.Controls.Add(filterPanel);
            this.Controls.Add(navPanel);
            this.Controls.Add(headerPanel);

            SetupProcessView();
            
            // Cargar reglas de firewall después de que se haya inicializado la UI
            if (firewallRulesListView != null)
            {
                LoadFirewallRules();
            }
            
            // Inicializar lista de IPs bloqueadas
            if (blockedIPsListView != null)
            {
                UpdateBlockedIPsListView();
            }
        }

        private void SetupProcessView()
        {
            mainListView.Columns.Clear();
            mainListView.Columns.Add("PID", 100);
            mainListView.Columns.Add("Nombre del Proceso", 320);
            mainListView.Columns.Add("Memoria (MB)", 130);
            mainListView.Columns.Add("Threads", 100);
            mainListView.Columns.Add("Handles", 100);
            mainListView.Columns.Add("Conexiones", 110);
            mainListView.Columns.Add("Ruta", 480);
        }

        private void SetupConnectionsView()
        {
            mainListView.Columns.Clear();
            mainListView.Columns.Add("Protocolo", 100);
            mainListView.Columns.Add("Dirección Local", 180);
            mainListView.Columns.Add("Puerto Local", 100);
            mainListView.Columns.Add("Dirección Remota", 180);
            mainListView.Columns.Add("Puerto Remoto", 100);
            mainListView.Columns.Add("País", 120);
            mainListView.Columns.Add("Estado", 120);
            mainListView.Columns.Add("PID", 80);
            mainListView.Columns.Add("Proceso", 200);
        }

        private void SetupProcessConnectionsView()
        {
            mainListView.Columns.Clear();
            mainListView.Columns.Add("Protocolo", 120);
            mainListView.Columns.Add("Dirección Local", 220);
            mainListView.Columns.Add("Puerto Local", 120);
            mainListView.Columns.Add("Dirección Remota", 220);
            mainListView.Columns.Add("Puerto Remoto", 120);
            mainListView.Columns.Add("País", 120);
            mainListView.Columns.Add("Estado", 180);
        }

        private void SwitchViewButton_Click(object sender, EventArgs e)
        {
            if (currentView == ViewMode.Processes)
            {
                currentView = ViewMode.Connections;
                titleLabel.Text = "🌐 Conexiones de Red Activas";
                titleLabel.Location = new Point(15, 25);
                switchViewButton.Text = "📊 Ver Procesos";
                ModernUIHelper.ApplyModernButton(switchViewButton, ModernUIHelper.Colors.Success, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Success, 1.2f));
                SetupConnectionsView();
            }
            else if (currentView == ViewMode.Connections)
            {
                currentView = ViewMode.Processes;
                titleLabel.Text = "📊 Procesos Activos";
                titleLabel.Location = new Point(15, 10);
                switchViewButton.Text = "🌐 Ver Conexiones de Red";
                ModernUIHelper.ApplyModernButton(switchViewButton, ModernUIHelper.Colors.Secondary, ModernUIHelper.GetGradientColor(ModernUIHelper.Colors.Secondary, 1.2f));
                SetupProcessView();
            }

            RefreshData();
        }

        private void HomeButton_Click(object sender, EventArgs e)
        {
            currentView = ViewMode.Processes;
            titleLabel.Text = "📊 Procesos Activos";
            titleLabel.Location = new Point(15, 10);
            switchViewButton.Visible = true;
            SetupProcessView();
            RefreshData();
        }

        private void MainListView_DoubleClick(object sender, EventArgs e)
        {
            if (currentView == ViewMode.Processes && mainListView.SelectedItems.Count > 0)
            {
                var item = mainListView.SelectedItems[0];
                selectedProcessPID = (int)item.Tag;
                selectedProcessName = item.SubItems[1].Text;

                if (!processConnections.ContainsKey(selectedProcessPID) ||
                    processConnections[selectedProcessPID].Count == 0)
                {
                    MessageBox.Show(
                        $"El proceso '{selectedProcessName}' (PID: {selectedProcessPID}) no tiene conexiones activas.",
                        "Sin Conexiones",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                currentView = ViewMode.ProcessConnections;
                titleLabel.Text = $"🔗 {selectedProcessName} (PID: {selectedProcessPID})";
                titleLabel.Location = new Point(15, 25);
                switchViewButton.Visible = false;
                SetupProcessConnectionsView();
                ShowProcessConnections();
            }
        }

        private void MainListView_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && mainListView.SelectedItems.Count > 0)
            {
                if (currentView == ViewMode.Connections || currentView == ViewMode.ProcessConnections)
                {
                    var item = mainListView.SelectedItems[0];
                    var connInfo = item.Tag as ConnectionInfo;

                    if (connInfo != null && !string.IsNullOrEmpty(connInfo.RemoteIP) &&
                        connInfo.RemoteIP != "0.0.0.0" && connInfo.RemoteIP != "127.0.0.1" &&
                        connInfo.RemoteIP != "*" && connInfo.RemoteIP != "::")
                    {
                        ShowBlockMenu(connInfo, e.Location);
                    }
                }
            }
        }

        private void MainListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (isRefreshing)
                return;

            // Determinar el orden de clasificación
            if (e.Column == lastSortedColumn)
            {
                // Cambiar entre ascendente y descendente
                if (currentSortOrder == SortOrder.Ascending)
                    currentSortOrder = SortOrder.Descending;
                else if (currentSortOrder == SortOrder.Descending)
                    currentSortOrder = SortOrder.Ascending;
                else
                    currentSortOrder = SortOrder.Descending;
            }
            else
            {
                lastSortedColumn = e.Column;
                currentSortOrder = SortOrder.Descending; // Por defecto, orden descendente (mayor a menor)
            }

            // Ordenar la lista
            mainListView.ListViewItemSorter = new ListViewItemComparer(e.Column, currentSortOrder);
            mainListView.Sort();
        }

        private void SetupTimer()
        {
            // Timer para auto-actualización de la interfaz
            refreshTimer = new System.Windows.Forms.Timer();
            refreshTimer.Interval = 3000;
            refreshTimer.Tick += RefreshTimer_Tick;
            // El timer se inicia cuando el usuario activa el checkbox
            
            // Timer separado para monitorear procesos nuevos (siempre activo)
            // Intervalo aumentado a 5 segundos para reducir carga
            processMonitorTimer = new System.Windows.Forms.Timer();
            processMonitorTimer.Interval = 5000; // Verificar cada 5 segundos (más ligero)
            processMonitorTimer.Tick += ProcessMonitorTimer_Tick;
            processMonitorTimer.Start(); // Siempre activo
        }

        private void AutoRefreshCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (autoRefreshCheckBox.Checked)
            {
                refreshTimer.Start();
            }
            else
            {
                refreshTimer.Stop();
            }
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (autoRefreshCheckBox.Checked)
            {
                // Solo actualizar la interfaz cuando el auto-actualización está activado
                RefreshData();
            }
        }
        
        private void ProcessMonitorTimer_Tick(object sender, EventArgs e)
        {
            // Este timer siempre está activo para monitorear procesos nuevos
            // Ejecutar todo en hilo de fondo para no bloquear UI
            if (!isRefreshingConnections && !isClosing)
            {
                Task.Run(() =>
                {
                    try
                    {
                        // Actualizar conexiones de procesos monitoreados
                        RefreshConnectionsForMonitoredProcesses();
                        // Verificar procesos nuevos (independientemente del auto-actualización)
                        CheckForNewProcesses();
                    }
                    catch { }
                });
            }
        }

        private void RefreshButton_Click(object sender, EventArgs e)
        {
            RefreshData();
        }

        private void RefreshData()
        {
            if (isRefreshing)
                return;

            isRefreshing = true;
            
            try
            {
                if (statusLabel != null)
                {
                    statusLabel.Text = "Actualizando...";
                    statusLabel.ForeColor = Color.Yellow;
                }

                RefreshConnections();

                // Actualizar lista de países disponibles
                UpdateCountryFilter();

                if (currentView == ViewMode.Processes)
                {
                    RefreshProcesses();
                }
                else if (currentView == ViewMode.Connections)
                {
                    ShowAllConnections();
                }
                else if (currentView == ViewMode.ProcessConnections)
                {
                    ShowProcessConnections();
                }

                // Restaurar ordenamiento si existía
                if (lastSortedColumn >= 0 && mainListView.Columns.Count > lastSortedColumn)
                {
                    mainListView.ListViewItemSorter = new ListViewItemComparer(lastSortedColumn, currentSortOrder);
                    mainListView.Sort();
                }

                statusLabel.Text = $"Actualizado: {DateTime.Now:HH:mm:ss}";
                statusLabel.ForeColor = Color.LightGreen;
            }
            catch (Exception ex)
            {
                statusLabel.Text = $"Error: {ex.Message}";
                statusLabel.ForeColor = Color.Red;
            }
            finally
            {
                isRefreshing = false;
            }
        }

        private void UpdateCountryFilter()
        {
            if (filterCountryComboBox == null || isUpdatingFilter)
                return;

            isUpdatingFilter = true;
            
            try
            {
                int selectedIndex = filterCountryComboBox.SelectedIndex;
                string selectedText = selectedIndex >= 0 ? filterCountryComboBox.SelectedItem.ToString() : "";

                filterCountryComboBox.SelectedIndexChanged -= Filter_CheckedChanged;
                filterCountryComboBox.Items.Clear();
                filterCountryComboBox.Items.Add("Todos los países");

                var countries = new HashSet<string>();
                foreach (var conn in connections.Values)
                {
                    if (!string.IsNullOrEmpty(conn.RemoteIP) && 
                        conn.RemoteIP != "0.0.0.0" && 
                        conn.RemoteIP != "127.0.0.1" &&
                        conn.RemoteIP != "*" && 
                        conn.RemoteIP != "::")
                    {
                        string country = GetCountryForIP(conn.RemoteIP);
                        if (country != "Local" && country != "Consultando...")
                        {
                            countries.Add(country);
                        }
                    }
                }

                foreach (var country in countries.OrderBy(c => c))
                {
                    filterCountryComboBox.Items.Add(country);
                }

                // Restaurar selección
                if (!string.IsNullOrEmpty(selectedText))
                {
                    int index = filterCountryComboBox.Items.IndexOf(selectedText);
                    filterCountryComboBox.SelectedIndex = index >= 0 ? index : 0;
                }
                else
                {
                    filterCountryComboBox.SelectedIndex = 0;
                }
                
                filterCountryComboBox.SelectedIndexChanged += Filter_CheckedChanged;
            }
            finally
            {
                isUpdatingFilter = false;
            }
        }

        private void RefreshProcesses()
        {
            mainListView.BeginUpdate();
            mainListView.Items.Clear();

            var processes = Process.GetProcesses()
                .OrderByDescending(p => GetMemoryMB(p))
                .Take(100);

            foreach (var proc in processes)
            {
                try
                {
                    string path = "";
                    try { path = proc.MainModule?.FileName ?? "N/A"; }
                    catch { path = "Acceso denegado"; }

                    int connCount = 0;
                    if (processConnections.ContainsKey(proc.Id))
                    {
                        connCount = processConnections[proc.Id].Count;
                    }

                    // Filtros para procesos
                    if (filterWithConnections.Checked && connCount == 0)
                        continue;

                    if (!string.IsNullOrEmpty(searchTextBox.Text))
                    {
                        string search = searchTextBox.Text.ToLower();
                        if (!proc.ProcessName.ToLower().Contains(search) &&
                            !proc.Id.ToString().Contains(search) &&
                            !path.ToLower().Contains(search))
                            continue;
                    }

                    var item = new ListViewItem(proc.Id.ToString());
                    item.SubItems.Add(proc.ProcessName);
                    item.SubItems.Add(GetMemoryMB(proc).ToString("F2"));
                    item.SubItems.Add(proc.Threads.Count.ToString());
                    item.SubItems.Add(proc.HandleCount.ToString());
                    item.SubItems.Add(connCount.ToString());
                    item.SubItems.Add(path);
                    item.Tag = proc.Id;

                    if (connCount > 0)
                    {
                        // Color más legible para procesos con conexiones
                        item.BackColor = Color.FromArgb(40, 60, 120);
                        item.ForeColor = Color.FromArgb(200, 220, 255);
                    }

                    mainListView.Items.Add(item);
                }
                catch { }
            }
            mainListView.EndUpdate();
        }

        private double GetMemoryMB(Process proc)
        {
            try { return proc.WorkingSet64 / 1024.0 / 1024.0; }
            catch { return 0; }
        }

        // Versión ligera que solo actualiza conexiones de procesos monitoreados
        // Usa un método más eficiente sin ejecutar netstat
        private void RefreshConnectionsForMonitoredProcesses()
        {
            if (isRefreshingConnections || isClosing)
                return;
                
            isRefreshingConnections = true;
            
            try
            {
                // Solo actualizar conexiones de procesos que estamos monitoreando (0-10 segundos)
                var now = DateTime.Now;
                var processesToCheck = new HashSet<int>();
                
                foreach (var kvp in processFirstSeen)
                {
                    var timeSinceStart = (now - kvp.Value).TotalSeconds;
                    if (timeSinceStart >= 0 && timeSinceStart <= 10)
                    {
                        processesToCheck.Add(kvp.Key);
                    }
                }
                
                if (processesToCheck.Count == 0)
                {
                    isRefreshingConnections = false;
                    return;
                }
                
                // Usar método más eficiente: obtener PID directamente desde las conexiones TCP
                // sin ejecutar netstat (más rápido)
                var tcpConnections = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
                
                // Limpiar solo las conexiones de los procesos monitoreados
                foreach (var pid in processesToCheck)
                {
                    if (processConnections.ContainsKey(pid))
                    {
                        processConnections[pid].Clear();
                    }
                }
                
                // Obtener PIDs de conexiones usando método más eficiente
                var connectionPids = GetConnectionPIDsLightweight();
                
                foreach (var conn in tcpConnections)
                {
                    var key = $"{conn.LocalEndPoint.Address}:{conn.LocalEndPoint.Port}-{conn.RemoteEndPoint.Address}:{conn.RemoteEndPoint.Port}";
                    if (connectionPids.ContainsKey(key))
                    {
                        int pid = connectionPids[key];
                        if (processesToCheck.Contains(pid))
                        {
                            var connInfo = new ConnectionInfo
                            {
                                Protocol = "TCP",
                                LocalAddress = conn.LocalEndPoint.Address.ToString(),
                                LocalPort = conn.LocalEndPoint.Port.ToString(),
                                RemoteAddress = conn.RemoteEndPoint.Address.ToString(),
                                RemotePort = conn.RemoteEndPoint.Port.ToString(),
                                State = conn.State.ToString(),
                                RemoteIP = conn.RemoteEndPoint.Address.ToString(),
                                PID = pid.ToString()
                            };
                            
                            try
                            {
                                var proc = Process.GetProcessById(pid);
                                connInfo.ProcessName = proc.ProcessName;
                            }
                            catch { }
                            
                            if (!processConnections.ContainsKey(pid))
                                processConnections[pid] = new List<ConnectionInfo>();
                            processConnections[pid].Add(connInfo);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                isRefreshingConnections = false;
            }
        }
        
        // Método ligero para obtener PIDs de conexiones (más rápido que netstat)
        // Usa cache para evitar ejecutar netstat muy frecuentemente
        private Dictionary<string, int> GetConnectionPIDsLightweight()
        {
            var now = DateTime.Now;
            
            // Usar cache si está actualizado (menos de 3 segundos)
            if ((now - lastNetstatUpdate).TotalSeconds < NETSTAT_CACHE_SECONDS && cachedConnectionPIDs.Count > 0)
            {
                return cachedConnectionPIDs;
            }
            
            // Actualizar cache
            var result = new Dictionary<string, int>();
            
            try
            {
                // Usar netstat solo cuando sea absolutamente necesario
                // Para reducir carga, ejecutarlo con timeout
                var startInfo = new ProcessStartInfo
                {
                    FileName = "netstat",
                    Arguments = "-ano",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process != null)
                    {
                        // Leer output de forma asíncrona para no bloquear
                        string output = process.StandardOutput.ReadToEnd();
                        if (!process.WaitForExit(1500)) // Timeout de 1.5 segundos
                        {
                            process.Kill(); // Matar si tarda demasiado
                        }
                        
                        var lines = output.Split('\n');
                        foreach (var line in lines)
                        {
                            if (line.Contains("TCP") || line.Contains("UDP"))
                            {
                                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                                if (parts.Length >= 5)
                                {
                                    try
                                    {
                                        string local = parts[1];
                                        string remote = parts[2];
                                        string pid = parts[parts.Length - 1];
                                        int pidInt;
                                        
                                        if (int.TryParse(pid, out pidInt))
                                        {
                                            var key = $"{local}-{remote}";
                                            result[key] = pidInt;
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                }
                
                // Actualizar cache
                cachedConnectionPIDs = result;
                lastNetstatUpdate = now;
            }
            catch { }
            
            return result;
        }

        private void RefreshConnections()
        {
            if (isRefreshingConnections)
                return;
                
            connections.Clear();
            processConnections.Clear();

            var netstatConnections = GetNetstatConnections();

            var tcpConnections = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
            foreach (var conn in tcpConnections)
            {
                var key = $"{conn.LocalEndPoint}_{conn.RemoteEndPoint}";
                var connInfo = new ConnectionInfo
                {
                    Protocol = "TCP",
                    LocalAddress = conn.LocalEndPoint.Address.ToString(),
                    LocalPort = conn.LocalEndPoint.Port.ToString(),
                    RemoteAddress = conn.RemoteEndPoint.Address.ToString(),
                    RemotePort = conn.RemoteEndPoint.Port.ToString(),
                    State = conn.State.ToString(),
                    RemoteIP = conn.RemoteEndPoint.Address.ToString()
                };

                var netstatKey = $"{conn.LocalEndPoint.Address}:{conn.LocalEndPoint.Port}-{conn.RemoteEndPoint.Address}:{conn.RemoteEndPoint.Port}";
                if (netstatConnections.ContainsKey(netstatKey))
                {
                    connInfo.PID = netstatConnections[netstatKey].PID;
                    connInfo.ProcessName = netstatConnections[netstatKey].ProcessName;

                    int pid;
                    if (int.TryParse(connInfo.PID, out pid))
                    {
                        if (!processConnections.ContainsKey(pid))
                            processConnections[pid] = new List<ConnectionInfo>();
                        processConnections[pid].Add(connInfo);
                    }
                }

                connections[key] = connInfo;
            }

            var tcpListeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
            foreach (var listener in tcpListeners)
            {
                var key = $"TCP_LISTEN_{listener}";
                var connInfo = new ConnectionInfo
                {
                    Protocol = "TCP",
                    LocalAddress = listener.Address.ToString(),
                    LocalPort = listener.Port.ToString(),
                    RemoteAddress = "0.0.0.0",
                    RemotePort = "0",
                    State = "LISTENING",
                    RemoteIP = ""
                };
                connections[key] = connInfo;
            }

            var udpListeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners();
            foreach (var listener in udpListeners)
            {
                var key = $"UDP_{listener}";
                var connInfo = new ConnectionInfo
                {
                    Protocol = "UDP",
                    LocalAddress = listener.Address.ToString(),
                    LocalPort = listener.Port.ToString(),
                    RemoteAddress = "*",
                    RemotePort = "*",
                    State = "LISTENING",
                    RemoteIP = ""
                };
                connections[key] = connInfo;
            }
        }

        private void ShowAllConnections()
        {
            mainListView.BeginUpdate();
            mainListView.Items.Clear();

            foreach (var conn in connections.Values)
            {
                AddConnectionToList(conn);
            }
            mainListView.EndUpdate();
        }

        private void ShowProcessConnections()
        {
            mainListView.BeginUpdate();
            mainListView.Items.Clear();

            if (processConnections.ContainsKey(selectedProcessPID))
            {
                foreach (var conn in processConnections[selectedProcessPID])
                {
                    if (!ShouldShowConnection(conn))
                        continue;

                    var item = new ListViewItem(conn.Protocol);
                    item.SubItems.Add(conn.LocalAddress);
                    item.SubItems.Add(conn.LocalPort);
                    item.SubItems.Add(conn.RemoteAddress);
                    item.SubItems.Add(conn.RemotePort);
                    
                    // Agregar país
                    string country = GetCountryForIP(conn.RemoteIP);
                    item.SubItems.Add(country);
                    
                    item.SubItems.Add(conn.State);
                    item.Tag = conn;

                    if (conn.State == "ESTABLISHED")
                    {
                        item.BackColor = ModernUIHelper.Colors.Success;
                        item.ForeColor = ModernUIHelper.Colors.TextPrimary;
                    }

                    mainListView.Items.Add(item);
                }
            }
            mainListView.EndUpdate();
        }

        private void AddConnectionToList(ConnectionInfo conn)
        {
            if (!ShouldShowConnection(conn))
                return;

            var item = new ListViewItem(conn.Protocol);
            item.SubItems.Add(conn.LocalAddress);
            item.SubItems.Add(conn.LocalPort);
            item.SubItems.Add(conn.RemoteAddress);
            item.SubItems.Add(conn.RemotePort);
            
            // Agregar país
            string country = GetCountryForIP(conn.RemoteIP);
            item.SubItems.Add(country);
            
            item.SubItems.Add(conn.State);
            
            if (currentView == ViewMode.Connections)
            {
                item.SubItems.Add(conn.PID);
                item.SubItems.Add(conn.ProcessName);
            }
            
            item.Tag = conn;

            if (conn.State == "ESTABLISHED")
            {
                item.BackColor = ModernUIHelper.Colors.Success;
                item.ForeColor = ModernUIHelper.Colors.TextPrimary;
            }
            else if (conn.State == "LISTENING")
            {
                item.BackColor = ModernUIHelper.Colors.Warning;
                item.ForeColor = ModernUIHelper.Colors.TextPrimary;
            }

            mainListView.Items.Add(item);
        }

        private Dictionary<string, ConnectionInfo> GetNetstatConnections()
        {
            var result = new Dictionary<string, ConnectionInfo>();

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "netstat",
                    Arguments = "-ano",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    var lines = output.Split('\n');

                    foreach (var line in lines)
                    {
                        if (line.Contains("TCP") || line.Contains("UDP"))
                        {
                            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            if (parts.Length >= 5)
                            {
                                try
                                {
                                    string local = parts[1];
                                    string remote = parts[2];
                                    string pid = parts[parts.Length - 1];

                                    var key = $"{local}-{remote}";

                                    var connInfo = new ConnectionInfo
                                    {
                                        PID = pid,
                                        ProcessName = GetProcessNameByPID(pid)
                                    };

                                    result[key] = connInfo;
                                }
                                catch { }
                            }
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        private string GetProcessNameByPID(string pidStr)
        {
            try
            {
                int pid = int.Parse(pidStr);
                var proc = Process.GetProcessById(pid);
                return proc.ProcessName;
            }
            catch
            {
                return "N/A";
            }
        }

        private void ShowBlockMenu(ConnectionInfo connInfo, Point location)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = ModernUIHelper.Colors.BackgroundCard;
            menu.ForeColor = ModernUIHelper.Colors.TextPrimary;
            menu.Font = ModernUIHelper.Fonts.Body;

            ToolStripMenuItem separator = new ToolStripMenuItem
            {
                Text = $"📍 IP: {connInfo.RemoteIP} | Puerto: {connInfo.RemotePort}",
                Enabled = false,
                ForeColor = Color.FromArgb(100, 200, 255),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            ToolStripMenuItem blockInbound = new ToolStripMenuItem
            {
                Text = $"🚫 Bloquear Entrada desde esta IP",
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                BackColor = ModernUIHelper.Colors.Danger,
                Padding = new Padding(8, 5, 8, 5)
            };
            blockInbound.Click += (s, e) => ConfirmAndBlockIP(connInfo.RemoteIP, "in", connInfo.Protocol);

            ToolStripMenuItem blockOutbound = new ToolStripMenuItem
            {
                Text = $"🚫 Bloquear Salida hacia esta IP",
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                BackColor = ModernUIHelper.Colors.Warning,
                Padding = new Padding(8, 5, 8, 5)
            };
            blockOutbound.Click += (s, e) => ConfirmAndBlockIP(connInfo.RemoteIP, "out", connInfo.Protocol);

            menu.Items.Add(separator);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(blockInbound);
            menu.Items.Add(blockOutbound);

            menu.Show(mainListView, location);
        }

        private void ConfirmAndBlockIP(string ip, string direction, string protocol)
        {
            string dirText = direction == "in" ? "ENTRANTES desde" : "SALIENTES hacia";

            Form confirmForm = new Form
            {
                Text = "⚠️ Confirmar Bloqueo de Firewall",
                Size = new Size(500, 280),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            Label iconLabel = new Label
            {
                Text = "⚠️",
                Font = new Font("Segoe UI", 48),
                ForeColor = Color.Orange,
                AutoSize = true,
                Location = new Point(30, 30)
            };

            Label messageLabel = new Label
            {
                Text = $"¿Está seguro que desea BLOQUEAR las conexiones\n{dirText}:\n\n" +
                       $"🌐 IP: {ip}\n" +
                       $"📡 Protocolo: {protocol}\n\n" +
                       $"Esta acción creará una regla permanente en el\n" +
                       $"Firewall de Windows.",
                Font = new Font("Segoe UI", 11),
                ForeColor = Color.White,
                Location = new Point(120, 40),
                Size = new Size(350, 140)
            };

            Button blockButton = new Button
            {
                Text = "🚫 BLOQUEAR",
                Size = new Size(140, 40),
                Location = new Point(120, 190),
                BackColor = Color.FromArgb(220, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            blockButton.FlatAppearance.BorderSize = 0;

            Button cancelButton = new Button
            {
                Text = "Cancelar",
                Size = new Size(140, 40),
                Location = new Point(270, 190),
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            cancelButton.FlatAppearance.BorderSize = 0;

            confirmForm.Controls.AddRange(new Control[] { iconLabel, messageLabel, blockButton, cancelButton });
            confirmForm.AcceptButton = blockButton;
            confirmForm.CancelButton = cancelButton;

            if (confirmForm.ShowDialog() == DialogResult.OK)
            {
                BlockIP(ip, direction, protocol);
            }
        }

        private void BlockIP(string ip, string direction, string protocol)
        {
            try
            {
                string ruleName = $"NetMonitor_Block_{direction}_{ip.Replace(".", "_")}_{DateTime.Now.Ticks}";
                string dir = direction == "in" ? "in" : "out";
                string dirText = direction == "in" ? "ENTRANTES desde" : "SALIENTES hacia";

                var startInfo = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"advfirewall firewall add rule name=\"{ruleName}\" dir={dir} action=block remoteip={ip} protocol={protocol.ToLower()}",
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                var process = Process.Start(startInfo);
                process.WaitForExit();

                if (process.ExitCode == 0)
                {
                    Form successForm = new Form
                    {
                        Text = "✅ Bloqueo Exitoso",
                        Size = new Size(500, 320),
                        BackColor = Color.FromArgb(30, 30, 30),
                        ForeColor = Color.White,
                        StartPosition = FormStartPosition.CenterParent,
                        FormBorderStyle = FormBorderStyle.FixedDialog,
                        MaximizeBox = false,
                        MinimizeBox = false
                    };

                    Label iconLabel = new Label
                    {
                        Text = "✅",
                        Font = new Font("Segoe UI", 48),
                        ForeColor = Color.LightGreen,
                        AutoSize = true,
                        Location = new Point(30, 30)
                    };

                    Label messageLabel = new Label
                    {
                        Text = $"Regla de firewall creada exitosamente\n\n" +
                               $"🌐 IP Bloqueada: {ip}\n" +
                               $"📡 Protocolo: {protocol}\n" +
                               $"⬆️⬇️ Dirección: {dirText}\n" +
                               $"📝 Nombre: {ruleName}\n\n" +
                               $"Puedes administrar esta regla en:\n" +
                               $"Panel de Control → Firewall de Windows\n→ Configuración avanzada",
                        Font = new Font("Segoe UI", 10),
                        ForeColor = Color.White,
                        Location = new Point(120, 40),
                        Size = new Size(350, 200)
                    };

                    Button okButton = new Button
                    {
                        Text = "Aceptar",
                        Size = new Size(120, 35),
                        Location = new Point(190, 250),
                        BackColor = Color.FromArgb(0, 120, 215),
                        ForeColor = Color.White,
                        Font = new Font("Segoe UI", 10, FontStyle.Bold),
                        FlatStyle = FlatStyle.Flat,
                        Cursor = Cursors.Hand,
                        DialogResult = DialogResult.OK
                    };
                    okButton.FlatAppearance.BorderSize = 0;

                    successForm.Controls.AddRange(new Control[] { iconLabel, messageLabel, okButton });
                    successForm.AcceptButton = okButton;
                    successForm.ShowDialog();

                    RefreshData();
                }
                else
                {
                    MessageBox.Show(
                        "❌ Error al crear la regla de firewall.\n\n" +
                        "Posibles causas:\n" +
                        "• No tienes permisos de Administrador\n" +
                        "• El Firewall de Windows está deshabilitado\n" +
                        "• La IP ya está bloqueada",
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error: {ex.Message}\n\n" +
                    $"⚠️ Debes ejecutar como Administrador.",
                    "Error de Permisos",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        // ============ Geolocalización ============
        private string GetCountryForIP(string ip)
        {
            if (string.IsNullOrEmpty(ip) || ip == "0.0.0.0" || ip == "127.0.0.1" || 
                ip == "*" || ip == "::" || ip.StartsWith("192.168.") || 
                ip.StartsWith("10.") || ip.StartsWith("172."))
            {
                return "Local";
            }

            if (geoLocationCache.ContainsKey(ip))
            {
                return geoLocationCache[ip].Country;
            }

            // Consulta asíncrona
            Task.Run(async () => await FetchGeoLocation(ip));
            
            return "Consultando...";
        }

        private async Task FetchGeoLocation(string ip)
        {
            try
            {
                string url = $"http://ip-api.com/json/{ip}?fields=status,country,countryCode";
                var response = await httpClient.GetStringAsync(url);
                
                // Parse simple JSON
                var countryMatch = Regex.Match(response, @"""country"":""([^""]+)""");
                if (countryMatch.Success)
                {
                    string country = countryMatch.Groups[1].Value;
                    geoLocationCache[ip] = new GeoLocationInfo { Country = country };
                    
                    // Actualizar UI en el hilo principal (solo si no está refrescando)
                    if (this.InvokeRequired && !isRefreshing)
                    {
                        try
                        {
                            this.Invoke(new Action(() => {
                                if (!isRefreshing)
                                    RefreshData();
                            }));
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        // ============ Filtros ============
        private bool ShouldShowConnection(ConnectionInfo conn)
        {
            // Filtro de búsqueda
            if (!string.IsNullOrEmpty(searchTextBox.Text))
            {
                string search = searchTextBox.Text.ToLower();
                if (!conn.ProcessName.ToLower().Contains(search) &&
                    !conn.LocalAddress.ToLower().Contains(search) &&
                    !conn.RemoteAddress.ToLower().Contains(search) &&
                    !conn.LocalPort.ToLower().Contains(search) &&
                    !conn.RemotePort.ToLower().Contains(search) &&
                    !conn.PID.ToLower().Contains(search))
                {
                    return false;
                }
            }

            // Filtro de estado - Solo mostrar si el filtro está activado Y el estado coincide
            // Comparación case-insensitive para el estado
            string stateUpper = conn.State.ToUpper();
            
            if (filterEstablished != null && filterEstablished.Checked)
            {
                if (stateUpper != "ESTABLISHED")
                    return false;
            }
            
            if (filterListening != null && filterListening.Checked)
            {
                if (stateUpper != "LISTENING")
                    return false;
            }

            // Filtro de país
            if (filterCountryComboBox.SelectedIndex > 0)
            {
                string selectedCountry = filterCountryComboBox.SelectedItem.ToString();
                string country = GetCountryForIP(conn.RemoteIP);
                if (country != selectedCountry)
                    return false;
            }

            return true;
        }

        private void SearchTextBox_TextChanged(object sender, EventArgs e)
        {
            if (!isRefreshing && !isUpdatingFilter)
            {
                RefreshData();
            }
        }

        private void Filter_CheckedChanged(object sender, EventArgs e)
        {
            if (!isRefreshing && !isUpdatingFilter)
            {
                RefreshData();
            }
        }

        // ============ Notificaciones ============
        private void SetupNotifications()
        {
            notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Information,
                Visible = true,
                Text = "MonitorSur - Monitor de Red"
            };
            
            // Crear menú contextual
            ContextMenuStrip contextMenu = new ContextMenuStrip();
            contextMenu.BackColor = Color.FromArgb(40, 40, 40);
            contextMenu.ForeColor = Color.White;
            
            ToolStripMenuItem showItem = new ToolStripMenuItem("📱 Mostrar Ventana");
            showItem.Click += (s, e) => ShowMainWindow();
            contextMenu.Items.Add(showItem);
            
            contextMenu.Items.Add(new ToolStripSeparator());
            
            ToolStripMenuItem exitItem = new ToolStripMenuItem("❌ Cerrar Programa");
            exitItem.Click += (s, e) => CloseApplication();
            contextMenu.Items.Add(exitItem);
            
            notifyIcon.ContextMenuStrip = contextMenu;
            
            // Evento de clic para restaurar ventana
            notifyIcon.MouseClick += NotifyIcon_MouseClick;
            
            // Limpiar al cerrar
            this.Disposed += (s, e) => {
                // Detener timers
                if (refreshTimer != null)
                {
                    refreshTimer.Stop();
                    refreshTimer.Dispose();
                }
                if (processMonitorTimer != null)
                {
                    processMonitorTimer.Stop();
                    processMonitorTimer.Dispose();
                }
                if (notifyIcon != null)
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                }
            };
        }

        private void NotifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowMainWindow();
            }
        }

        private void ShowMainWindow()
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            
            this.Show();
            this.Activate();
            this.BringToFront();
            this.Focus();
        }

        private void CloseApplication()
        {
            isClosing = true;
            
            // Detener timers
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Dispose();
            }
            if (processMonitorTimer != null)
            {
                processMonitorTimer.Stop();
                processMonitorTimer.Dispose();
            }
            
            // Limpiar NotifyIcon antes de cerrar
            if (notifyIcon != null)
            {
                notifyIcon.Visible = false;
                notifyIcon.Dispose();
                notifyIcon = null;
            }
            
            // Cerrar la aplicación completamente
            this.FormClosing -= Form1_FormClosing; // Remover el evento para evitar cancelación
            Application.ExitThread();
            Application.Exit();
            Environment.Exit(0);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Si ya estamos cerrando desde el menú, permitir el cierre
            if (isClosing)
            {
                e.Cancel = false;
                return;
            }
            
            // Si el usuario está cerrando desde la X, minimizar en lugar de cerrar
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                this.WindowState = FormWindowState.Minimized;
                
                // Mostrar notificación
                if (notifyIcon != null)
                {
                    notifyIcon.BalloonTipTitle = "MonitorSur";
                    notifyIcon.BalloonTipText = "El programa sigue ejecutándose en segundo plano. Haz clic derecho en el icono para ver opciones.";
                    notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
                    notifyIcon.ShowBalloonTip(3000);
                }
            }
        }

        private void CheckForNewProcesses()
        {
            // Solo verificar si las notificaciones están habilitadas
            // Ya no depende del auto-actualización
            if (!enableNotificationsCheckBox.Checked)
                return;

            var currentProcesses = Process.GetProcesses().Select(p => p.Id).ToHashSet();
            var now = DateTime.Now;

            foreach (var pid in currentProcesses)
            {
                try
                {
                    var proc = Process.GetProcessById(pid);
                    string processName = proc.ProcessName.ToLower();
                    
                    // Ignorar navegadores
                    if (ignoredBrowsers.Contains(processName))
                        continue;
                    
                    if (!knownProcesses.Contains(pid))
                    {
                        // Nuevo proceso detectado - guardar tiempo de inicio y comenzar monitoreo
                        knownProcesses.Add(pid);
                        processFirstSeen[pid] = now;
                        processNotified[pid] = false; // Aún no se ha notificado
                        
                        // Verificar inmediatamente si el proceso tiene conexiones (0 segundos)
                        // Las conexiones ya están actualizadas porque RefreshData() se llama antes
                        if (processConnections.ContainsKey(pid) && processConnections[pid].Count > 0)
                        {
                            var firstConn = processConnections[pid].FirstOrDefault(c => 
                                !string.IsNullOrEmpty(c.RemoteIP) && 
                                c.RemoteIP != "0.0.0.0" && 
                                c.RemoteIP != "127.0.0.1" &&
                                c.RemoteIP != "*" &&
                                c.RemoteIP != "::");

                            if (firstConn != null)
                            {
                                string country = GetCountryForIP(firstConn.RemoteIP);
                                ShowProcessNotification(proc.ProcessName, firstConn.RemoteIP, 
                                    firstConn.RemotePort, country);
                                
                                // Marcar como notificado para no mostrar múltiples veces
                                processNotified[pid] = true;
                            }
                        }
                    }
                    else
                    {
                        // Proceso conocido - verificar si está en el período de monitoreo (0-10 segundos)
                        if (processFirstSeen.ContainsKey(pid))
                        {
                            // Asegurar que existe la entrada en processNotified
                            if (!processNotified.ContainsKey(pid))
                            {
                                processNotified[pid] = false;
                            }
                            
                            if (!processNotified[pid])
                            {
                                var timeSinceStart = (now - processFirstSeen[pid]).TotalSeconds;
                                
                                // Verificar continuamente entre 0 y 10 segundos
                                if (timeSinceStart >= 0 && timeSinceStart <= 10)
                                {
                                    // Verificar si el proceso tiene conexiones
                                    if (processConnections.ContainsKey(pid) && processConnections[pid].Count > 0)
                                    {
                                        var firstConn = processConnections[pid].FirstOrDefault(c => 
                                            !string.IsNullOrEmpty(c.RemoteIP) && 
                                            c.RemoteIP != "0.0.0.0" && 
                                            c.RemoteIP != "127.0.0.1" &&
                                            c.RemoteIP != "*" &&
                                            c.RemoteIP != "::");

                                        if (firstConn != null)
                                        {
                                            string country = GetCountryForIP(firstConn.RemoteIP);
                                            ShowProcessNotification(proc.ProcessName, firstConn.RemoteIP, 
                                                firstConn.RemotePort, country);
                                            
                                            // Marcar como notificado para no mostrar múltiples veces
                                            processNotified[pid] = true;
                                        }
                                    }
                                }
                                // Si pasaron más de 10 segundos, dejar de intentar notificar
                                else if (timeSinceStart > 10)
                                {
                                    processNotified[pid] = true; // Marcar como procesado aunque no haya conexión
                                }
                            }
                        }
                    }
                }
                catch 
                { 
                    // Proceso puede haber terminado, se limpiará abajo
                }
            }

            // Limpiar procesos que ya no existen - esto permite monitorear nuevas ejecuciones del mismo programa
            var processesToRemove = knownProcesses.Where(pid => !currentProcesses.Contains(pid)).ToList();
            foreach (var pid in processesToRemove)
            {
                knownProcesses.Remove(pid);
                if (processFirstSeen.ContainsKey(pid))
                    processFirstSeen.Remove(pid);
                if (processNotified.ContainsKey(pid))
                    processNotified.Remove(pid);
            }
        }

        private void ShowProcessNotification(string processName, string ip, string port, string country)
        {
            // Asegurar que la notificación se muestre en el hilo de UI
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => ShowProcessNotification(processName, ip, port, country)));
                return;
            }
            
            string title = $"🔔 Nuevo Programa Detectado";
            string message = $"Programa: {processName}\n" +
                           $"Conectado a: {ip}:{port}\n" +
                           $"País: {country}";

            if (notifyIcon != null)
            {
                notifyIcon.BalloonTipTitle = title;
                notifyIcon.BalloonTipText = message;
                notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
                notifyIcon.ShowBalloonTip(5000);
            }

            // Agregar al historial (máximo 5)
            AddToNotificationHistory(processName, ip, port, country);
        }

        private void AddToNotificationHistory(string processName, string ip, string port, string country)
        {
            var historyItem = new NotificationHistoryItem
            {
                DateTime = DateTime.Now,
                ProcessName = processName,
                IP = ip,
                Port = port,
                Country = country,
                Status = "Detectado"
            };

            notificationHistory.Insert(0, historyItem);

            // Mantener solo las últimas 5
            if (notificationHistory.Count > 5)
            {
                notificationHistory.RemoveAt(5);
            }

            // Actualizar la ListView
            UpdateNotificationHistoryListView();
        }

        private void UpdateNotificationHistoryListView()
        {
            if (notificationHistoryListView == null)
                return;

            notificationHistoryListView.BeginUpdate();
            notificationHistoryListView.Items.Clear();

            foreach (var item in notificationHistory)
            {
                var listItem = new ListViewItem(item.DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
                listItem.SubItems.Add(item.ProcessName);
                listItem.SubItems.Add(item.IP);
                listItem.SubItems.Add(item.Port);
                listItem.SubItems.Add(item.Country);
                listItem.SubItems.Add(item.Status);
                listItem.Tag = item;

                notificationHistoryListView.Items.Add(listItem);
            }

            notificationHistoryListView.EndUpdate();
        }

        private void ClearHistoryButton_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "¿Está seguro que desea limpiar el historial de notificaciones?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                notificationHistory.Clear();
                UpdateNotificationHistoryListView();
            }
        }

        private void NotificationHistoryListView_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && notificationHistoryListView.SelectedItems.Count > 0)
            {
                var item = notificationHistoryListView.SelectedItems[0];
                var historyItem = item.Tag as NotificationHistoryItem;

                if (historyItem != null && !string.IsNullOrEmpty(historyItem.IP))
                {
                    ContextMenuStrip menu = new ContextMenuStrip();
                    menu.BackColor = ModernUIHelper.Colors.BackgroundCard;
                    menu.ForeColor = ModernUIHelper.Colors.TextPrimary;
                    menu.Font = ModernUIHelper.Fonts.Body;

                    ToolStripMenuItem copyIPItem = new ToolStripMenuItem
                    {
                        Text = $"📋 Copiar IP: {historyItem.IP}",
                        ForeColor = ModernUIHelper.Colors.TextPrimary,
                        Padding = new Padding(8, 5, 8, 5)
                    };
                    copyIPItem.Click += (s, ev) =>
                    {
                        try
                        {
                            Clipboard.SetText(historyItem.IP);
                            MessageBox.Show(
                                $"IP copiada al portapapeles: {historyItem.IP}",
                                "Copiado",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(
                                $"Error al copiar: {ex.Message}",
                                "Error",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                        }
                    };

                    menu.Items.Add(copyIPItem);
                    menu.Show(notificationHistoryListView, e.Location);
                }
            }
        }

        private void BlockIPButton_Click(object sender, EventArgs e)
        {
            string ip = blockIPTextBox.Text.Trim();

            if (string.IsNullOrEmpty(ip))
            {
                MessageBox.Show(
                    "Por favor ingrese una dirección IP válida.",
                    "Advertencia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Validar formato de IP básico
            if (!IsValidIP(ip))
            {
                MessageBox.Show(
                    "La dirección IP ingresada no es válida.\n\n" +
                    "Formato esperado: XXX.XXX.XXX.XXX (IPv4)",
                    "IP Inválida",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Confirmar bloqueo
            var result = MessageBox.Show(
                $"¿Está seguro que desea BLOQUEAR todas las conexiones (entrantes y salientes) para la IP:\n\n" +
                $"🌐 {ip}\n\n" +
                $"Esta acción creará reglas permanentes en el Firewall de Windows.",
                "⚠️ Confirmar Bloqueo",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                BlockIPBothDirections(ip);
            }
        }

        private void BlockIPBothDirections(string ip)
        {
            try
            {
                // Bloquear entrada
                string ruleNameIn = $"NetMonitor_Block_in_{ip.Replace(".", "_")}_{DateTime.Now.Ticks}";
                var startInfoIn = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"advfirewall firewall add rule name=\"{ruleNameIn}\" dir=in action=block remoteip={ip}",
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                var processIn = Process.Start(startInfoIn);
                processIn.WaitForExit();

                // Bloquear salida
                string ruleNameOut = $"NetMonitor_Block_out_{ip.Replace(".", "_")}_{DateTime.Now.Ticks}";
                var startInfoOut = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"advfirewall firewall add rule name=\"{ruleNameOut}\" dir=out action=block remoteip={ip}",
                    Verb = "runas",
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                var processOut = Process.Start(startInfoOut);
                processOut.WaitForExit();

                if (processIn.ExitCode == 0 && processOut.ExitCode == 0)
                {
                    // Guardar en historial de IPs bloqueadas
                    AddToBlockedIPsHistory(ip, ruleNameIn, ruleNameOut);

                    Form successForm = new Form
                    {
                        Text = "✅ Bloqueo Exitoso",
                        Size = new Size(550, 350),
                        BackColor = Color.FromArgb(30, 30, 30),
                        ForeColor = Color.White,
                        StartPosition = FormStartPosition.CenterParent,
                        FormBorderStyle = FormBorderStyle.FixedDialog,
                        MaximizeBox = false,
                        MinimizeBox = false
                    };

                    Label iconLabel = new Label
                    {
                        Text = "✅",
                        Font = new Font("Segoe UI", 48),
                        ForeColor = Color.LightGreen,
                        AutoSize = true,
                        Location = new Point(30, 30)
                    };

                    Label messageLabel = new Label
                    {
                        Text = $"IP bloqueada exitosamente\n\n" +
                               $"🌐 IP Bloqueada: {ip}\n" +
                               $"⬆️ Conexiones Entrantes: BLOQUEADAS\n" +
                               $"⬇️ Conexiones Salientes: BLOQUEADAS\n\n" +
                               $"Reglas creadas:\n" +
                               $"• {ruleNameIn}\n" +
                               $"• {ruleNameOut}\n\n" +
                               $"Puedes administrar estas reglas en:\n" +
                               $"Panel de Control → Firewall de Windows\n→ Configuración avanzada",
                        Font = new Font("Segoe UI", 10),
                        ForeColor = Color.White,
                        Location = new Point(120, 40),
                        Size = new Size(400, 220)
                    };

                    Button okButton = new Button
                    {
                        Text = "Aceptar",
                        Size = new Size(120, 35),
                        Location = new Point(215, 270),
                        BackColor = Color.FromArgb(0, 120, 215),
                        ForeColor = Color.White,
                        Font = new Font("Segoe UI", 10, FontStyle.Bold),
                        FlatStyle = FlatStyle.Flat,
                        Cursor = Cursors.Hand,
                        DialogResult = DialogResult.OK
                    };
                    okButton.FlatAppearance.BorderSize = 0;

                    successForm.Controls.AddRange(new Control[] { iconLabel, messageLabel, okButton });
                    successForm.AcceptButton = okButton;
                    successForm.ShowDialog();

                    // Limpiar el campo de texto
                    blockIPTextBox.Text = "";

                    // Actualizar reglas de firewall si estamos en esa pestaña
                    if (mainTabControl.SelectedTab != null && mainTabControl.SelectedTab.Text.Contains("Firewall"))
                    {
                        RefreshFirewallRulesButton_Click(null, null);
                    }

                    // Actualizar lista de IPs bloqueadas
                    UpdateBlockedIPsListView();
                }
                else
                {
                    MessageBox.Show(
                        "❌ Error al crear las reglas de firewall.\n\n" +
                        "Posibles causas:\n" +
                        "• No tienes permisos de Administrador\n" +
                        "• El Firewall de Windows está deshabilitado\n" +
                        "• La IP ya está bloqueada",
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error: {ex.Message}\n\n" +
                    $"⚠️ Debes ejecutar como Administrador.",
                    "Error de Permisos",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private bool IsValidIP(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
                return false;

            // Validación básica de IPv4
            string[] parts = ip.Split('.');
            if (parts.Length != 4)
                return false;

            foreach (string part in parts)
            {
                if (!int.TryParse(part, out int num) || num < 0 || num > 255)
                    return false;
            }

            return true;
        }

        private void AddToBlockedIPsHistory(string ip, string ruleNameIn, string ruleNameOut)
        {
            // Verificar si la IP ya está en el historial
            var existing = blockedIPsHistory.FirstOrDefault(b => b.IP == ip);
            if (existing != null)
            {
                // Actualizar si ya existe
                existing.DateTime = DateTime.Now;
                existing.RuleNameIn = ruleNameIn;
                existing.RuleNameOut = ruleNameOut;
                existing.Status = "Bloqueada";
            }
            else
            {
                // Agregar nuevo
                blockedIPsHistory.Add(new BlockedIPItem
                {
                    IP = ip,
                    DateTime = DateTime.Now,
                    RuleNameIn = ruleNameIn,
                    RuleNameOut = ruleNameOut,
                    Status = "Bloqueada"
                });
            }
        }

        private void UpdateBlockedIPsListView()
        {
            if (blockedIPsListView == null)
                return;

            blockedIPsListView.BeginUpdate();
            blockedIPsListView.Items.Clear();

            foreach (var item in blockedIPsHistory.OrderByDescending(b => b.DateTime))
            {
                var listItem = new ListViewItem(item.IP);
                listItem.SubItems.Add(item.DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
                listItem.SubItems.Add(item.RuleNameIn);
                listItem.SubItems.Add(item.RuleNameOut);
                listItem.SubItems.Add(item.Status);
                listItem.Tag = item;

                blockedIPsListView.Items.Add(listItem);
            }

            blockedIPsListView.EndUpdate();
        }

        private void BlockedIPsListView_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && blockedIPsListView.SelectedItems.Count > 0)
            {
                var item = blockedIPsListView.SelectedItems[0];
                var blockedItem = item.Tag as BlockedIPItem;

                if (blockedItem != null && !string.IsNullOrEmpty(blockedItem.IP))
                {
                    ContextMenuStrip menu = new ContextMenuStrip();
                    menu.BackColor = ModernUIHelper.Colors.BackgroundCard;
                    menu.ForeColor = ModernUIHelper.Colors.TextPrimary;
                    menu.Font = ModernUIHelper.Fonts.Body;

                    ToolStripMenuItem copyIPItem = new ToolStripMenuItem
                    {
                        Text = $"📋 Copiar IP: {blockedItem.IP}",
                        ForeColor = ModernUIHelper.Colors.TextPrimary,
                        Padding = new Padding(8, 5, 8, 5)
                    };
                    copyIPItem.Click += (s, ev) =>
                    {
                        try
                        {
                            Clipboard.SetText(blockedItem.IP);
                            MessageBox.Show(
                                $"IP copiada al portapapeles: {blockedItem.IP}",
                                "Copiado",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(
                                $"Error al copiar: {ex.Message}",
                                "Error",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
                        }
                    };

                    ToolStripMenuItem unblockIPItem = new ToolStripMenuItem
                    {
                        Text = $"🔓 Desbloquear IP: {blockedItem.IP}",
                        ForeColor = ModernUIHelper.Colors.Warning,
                        Padding = new Padding(8, 5, 8, 5)
                    };
                    unblockIPItem.Click += (s, ev) => UnblockIP(blockedItem);

                    menu.Items.Add(copyIPItem);
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add(unblockIPItem);
                    menu.Show(blockedIPsListView, e.Location);
                }
            }
        }

        private void UnblockIPButton_Click(object sender, EventArgs e)
        {
            if (blockedIPsListView.SelectedItems.Count == 0)
            {
                MessageBox.Show(
                    "Por favor seleccione una IP para desbloquear.",
                    "Advertencia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = blockedIPsListView.SelectedItems[0];
            var blockedItem = selectedItem.Tag as BlockedIPItem;

            if (blockedItem != null)
            {
                UnblockIP(blockedItem);
            }
        }

        private void UnblockIP(BlockedIPItem blockedItem)
        {
            var result = MessageBox.Show(
                $"¿Está seguro que desea DESBLOQUEAR la IP:\n\n" +
                $"🌐 {blockedItem.IP}\n\n" +
                $"Esto eliminará las reglas de firewall:\n" +
                $"• {blockedItem.RuleNameIn}\n" +
                $"• {blockedItem.RuleNameOut}",
                "⚠️ Confirmar Desbloqueo",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    bool success = true;

                    // Eliminar regla de entrada
                    if (!string.IsNullOrEmpty(blockedItem.RuleNameIn))
                    {
                        var startInfoIn = new ProcessStartInfo
                        {
                            FileName = "netsh",
                            Arguments = $"advfirewall firewall delete rule name=\"{blockedItem.RuleNameIn}\"",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };

                        var processIn = Process.Start(startInfoIn);
                        processIn.WaitForExit();
                        if (processIn.ExitCode != 0)
                            success = false;
                    }

                    // Eliminar regla de salida
                    if (!string.IsNullOrEmpty(blockedItem.RuleNameOut))
                    {
                        var startInfoOut = new ProcessStartInfo
                        {
                            FileName = "netsh",
                            Arguments = $"advfirewall firewall delete rule name=\"{blockedItem.RuleNameOut}\"",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };

                        var processOut = Process.Start(startInfoOut);
                        processOut.WaitForExit();
                        if (processOut.ExitCode != 0)
                            success = false;
                    }

                    if (success)
                    {
                        // Actualizar estado en el historial
                        blockedItem.Status = "Desbloqueada";
                        
                        // Remover del historial o mantenerlo marcado como desbloqueada
                        // Por ahora lo mantenemos pero marcado como desbloqueada
                        
                        MessageBox.Show(
                            $"✅ IP desbloqueada exitosamente: {blockedItem.IP}",
                            "Éxito",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);

                        UpdateBlockedIPsListView();

                        // Actualizar reglas de firewall si estamos en esa pestaña
                        if (mainTabControl.SelectedTab != null && mainTabControl.SelectedTab.Text.Contains("Firewall"))
                        {
                            RefreshFirewallRulesButton_Click(null, null);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            "❌ Error al eliminar las reglas de firewall.\n\n" +
                            "Posibles causas:\n" +
                            "• No tienes permisos de Administrador\n" +
                            "• Las reglas ya fueron eliminadas",
                            "Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Error: {ex.Message}\n\n" +
                        $"⚠️ Debes ejecutar como Administrador.",
                        "Error de Permisos",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void RefreshBlockedIPsButton_Click(object sender, EventArgs e)
        {
            UpdateBlockedIPsListView();
        }

        // ============ Startup ============
        private void CheckStartupStatus()
        {
            try
            {
                if (addToStartupCheckBox != null)
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false))
                    {
                        if (key != null)
                        {
                            string appName = "MonitorSur";
                            addToStartupCheckBox.Checked = key.GetValue(appName) != null;
                        }
                    }
                }
            }
            catch { }
        }

        private void AddToStartupCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    string appName = "MonitorSur";
                    string appPath = Application.ExecutablePath;

                    if (addToStartupCheckBox.Checked)
                    {
                        key.SetValue(appName, appPath);
                        MessageBox.Show("✅ El programa se iniciará automáticamente con Windows.", "Éxito", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        key.DeleteValue(appName, false);
                        MessageBox.Show("✅ El programa ya no se iniciará con Windows.", "Éxito", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al modificar el inicio de Windows: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                addToStartupCheckBox.Checked = !addToStartupCheckBox.Checked;
            }
        }

        // ============ Firewall Rules ============
        private void LoadFirewallRules()
        {
            RefreshFirewallRulesButton_Click(null, null);
        }

        private void RefreshFirewallRulesButton_Click(object sender, EventArgs e)
        {
            firewallRulesListView.Items.Clear();
            
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = "advfirewall firewall show rule name=all type=dynamic",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (var process = Process.Start(startInfo))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    ParseFirewallRules(output);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar reglas: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ParseFirewallRules(string output)
        {
            firewallRulesListView.BeginUpdate();
            
            var lines = output.Split('\n');
            string currentRuleName = "";
            string currentDirection = "";
            string currentProtocol = "";
            string currentRemoteIP = "";
            string currentAction = "";
            string currentEnabled = "";
            bool inRule = false;

            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();
                
                if (trimmedLine.StartsWith("Rule Name:"))
                {
                    if (inRule && currentRuleName.StartsWith("NetMonitor_Block_"))
                    {
                        AddFirewallRuleToList(currentRuleName, currentDirection, currentProtocol, 
                            currentRemoteIP, currentAction, currentEnabled);
                    }
                    currentRuleName = trimmedLine.Substring("Rule Name:".Length).Trim();
                    inRule = true;
                }
                else if (trimmedLine.StartsWith("Direction:"))
                {
                    currentDirection = trimmedLine.Substring("Direction:".Length).Trim();
                }
                else if (trimmedLine.StartsWith("Protocol:"))
                {
                    currentProtocol = trimmedLine.Substring("Protocol:".Length).Trim();
                }
                else if (trimmedLine.StartsWith("RemoteIP:"))
                {
                    currentRemoteIP = trimmedLine.Substring("RemoteIP:".Length).Trim();
                }
                else if (trimmedLine.StartsWith("Action:"))
                {
                    currentAction = trimmedLine.Substring("Action:".Length).Trim();
                }
                else if (trimmedLine.StartsWith("Enabled:"))
                {
                    currentEnabled = trimmedLine.Substring("Enabled:".Length).Trim();
                }
            }

            // Agregar última regla
            if (inRule && currentRuleName.StartsWith("NetMonitor_Block_"))
            {
                AddFirewallRuleToList(currentRuleName, currentDirection, currentProtocol, 
                    currentRemoteIP, currentAction, currentEnabled);
            }

            firewallRulesListView.EndUpdate();
        }

        private void AddFirewallRuleToList(string name, string direction, string protocol, 
            string remoteIP, string action, string enabled)
        {
            var item = new ListViewItem(name);
            item.SubItems.Add(direction);
            item.SubItems.Add(protocol);
            item.SubItems.Add(remoteIP);
            item.SubItems.Add(action);
            item.SubItems.Add(enabled);
            item.SubItems.Add("N/A"); // Fecha creación no disponible fácilmente
            item.Tag = name;
            firewallRulesListView.Items.Add(item);
        }

        private void DeleteFirewallRuleButton_Click(object sender, EventArgs e)
        {
            if (firewallRulesListView.SelectedItems.Count == 0)
            {
                MessageBox.Show("Por favor seleccione una regla para eliminar.", "Advertencia", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedItem = firewallRulesListView.SelectedItems[0];
            string ruleName = selectedItem.Tag.ToString();

            var result = MessageBox.Show(
                $"¿Está seguro que desea eliminar la regla:\n\n{ruleName}?",
                "Confirmar Eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "netsh",
                        Arguments = $"advfirewall firewall delete rule name=\"{ruleName}\"",
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };

                    var process = Process.Start(startInfo);
                    process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        MessageBox.Show("✅ Regla eliminada exitosamente.", "Éxito", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        RefreshFirewallRulesButton_Click(null, null);
                    }
                    else
                    {
                        MessageBox.Show("❌ Error al eliminar la regla. Verifique los permisos.", "Error", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void InfoButton_Click(object sender, EventArgs e)
        {
            Form infoForm = new Form
            {
                Text = "ℹ️ Acerca de MonitorSur",
                Size = new Size(720, 620),
                BackColor = ModernUIHelper.Colors.BackgroundDark,
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Padding = new Padding(10)
            };

            Panel contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(30, 30, 30, 80),
                AutoScroll = true,
                BackColor = ModernUIHelper.Colors.BackgroundDark
            };

            Label titleLabel = new Label
            {
                Text = "MonitorSur",
                Font = ModernUIHelper.Fonts.TitleLarge,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(30, 30)
            };

            Label versionLabel = new Label
            {
                Text = "Versión 1.0",
                Font = ModernUIHelper.Fonts.Body,
                ForeColor = ModernUIHelper.Colors.TextSecondary,
                AutoSize = true,
                Location = new Point(30, 65)
            };

            Label descriptionLabel = new Label
            {
                Text = "Monitor de Red Avanzado para Windows\n\n" +
                       "MonitorSur es una herramienta profesional para monitorear procesos y conexiones de red en tiempo real.",
                Font = ModernUIHelper.Fonts.Body,
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                AutoSize = true,
                Location = new Point(30, 100)
            };

            Label featuresTitle = new Label
            {
                Text = "Características Principales:",
                Font = ModernUIHelper.Fonts.TitleSmall,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(30, 180)
            };

            Label featuresLabel = new Label
            {
                Text = "• Monitoreo en tiempo real de procesos activos\n" +
                       "• Visualización de conexiones de red TCP/UDP\n" +
                       "• Geolocalización de IPs remotas\n" +
                       "• Notificaciones de programas nuevos\n" +
                       "• Gestión de reglas de firewall\n" +
                       "• Sistema de filtros avanzado\n" +
                       "• Búsqueda en tiempo real\n" +
                       "• Información detallada de procesos (memoria, threads, handles)\n" +
                       "• Bloqueo de IPs desde la interfaz\n" +
                       "• Auto-actualización configurable",
                Font = ModernUIHelper.Fonts.Body,
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                AutoSize = true,
                Location = new Point(30, 210)
            };

            Label howItWorksTitle = new Label
            {
                Text = "Cómo Funciona:",
                Font = ModernUIHelper.Fonts.TitleSmall,
                ForeColor = ModernUIHelper.Colors.PrimaryLight,
                AutoSize = true,
                Location = new Point(30, 380)
            };

            Label howItWorksLabel = new Label
            {
                Text = "1. El programa monitorea todos los procesos del sistema\n" +
                       "2. Identifica las conexiones de red de cada proceso\n" +
                       "3. Obtiene información de geolocalización de IPs remotas\n" +
                       "4. Muestra estadísticas en tiempo real\n" +
                       "5. Permite filtrar y buscar información específica\n" +
                       "6. Puedes bloquear conexiones no deseadas desde el firewall\n\n" +
                       "🔔 Sistema de Notificaciones:\n" +
                       "Cuando un nuevo programa se inicia, MonitorSur lo detecta inmediatamente\n" +
                       "y monitorea durante 0 a 10 segundos para verificar si establece conexiones de red.\n" +
                       "Si detecta conexiones activas en ese período, muestra una notificación\n" +
                       "con el nombre del programa, la IP a la que se conecta, el puerto y el país.\n" +
                       "Este sistema solo funciona cuando el auto-actualización está activado.",
                Font = ModernUIHelper.Fonts.Body,
                ForeColor = ModernUIHelper.Colors.TextPrimary,
                AutoSize = true,
                Location = new Point(30, 410)
            };

            // Panel para el botón en la parte inferior
            Panel buttonPanel = new Panel
            {
                Height = 75,
                Dock = DockStyle.Bottom,
                BackColor = ModernUIHelper.Colors.BackgroundDark,
                Padding = new Padding(20)
            };

            Button closeButton = new Button
            {
                Text = "Cerrar",
                Size = new Size(150, 45),
                Anchor = AnchorStyles.None
            };
            closeButton.Location = new Point((buttonPanel.Width - closeButton.Width) / 2, 15);
            ModernUIHelper.ApplyModernButton(closeButton, ModernUIHelper.Colors.Primary, ModernUIHelper.Colors.PrimaryLight);
            closeButton.Click += (s, ev) => infoForm.Close();

            buttonPanel.Controls.Add(closeButton);

            contentPanel.Controls.AddRange(new Control[] {
                titleLabel, versionLabel, descriptionLabel, featuresTitle, featuresLabel,
                howItWorksTitle, howItWorksLabel
            });

            infoForm.Controls.Add(buttonPanel);
            infoForm.Controls.Add(contentPanel);
            infoForm.ShowDialog();
        }

        private void MainTabControl_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Actualizar historial cuando se selecciona la pestaña de historial
            if (mainTabControl.SelectedTab != null && mainTabControl.SelectedTab.Text.Contains("Historial"))
            {
                UpdateNotificationHistoryListView();
            }
            
            // Actualizar lista de IPs bloqueadas cuando se selecciona la pestaña de Bloquear IP
            if (mainTabControl.SelectedTab != null && mainTabControl.SelectedTab.Text.Contains("Bloquear IP"))
            {
                UpdateBlockedIPsListView();
            }
        }

        private void CreditsLabel_Click(object sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start("https://t.me/souuljaaa");
            }
            catch
            {
                MessageBox.Show("No se pudo abrir el enlace. Por favor, visita: https://t.me/souuljaaa",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

    }

    public class ConnectionInfo
    {
        public string Protocol { get; set; }
        public string LocalAddress { get; set; }
        public string LocalPort { get; set; }
        public string RemoteAddress { get; set; }
        public string RemotePort { get; set; }
        public string State { get; set; }
        public string RemoteIP { get; set; }
        public string PID { get; set; } = "N/A";
        public string ProcessName { get; set; } = "N/A";
    }

    public class GeoLocationInfo
    {
        public string Country { get; set; }
        public string CountryCode { get; set; }
    }

    public class NotificationHistoryItem
    {
        public DateTime DateTime { get; set; }
        public string ProcessName { get; set; }
        public string IP { get; set; }
        public string Port { get; set; }
        public string Country { get; set; }
        public string Status { get; set; }
    }

    public class BlockedIPItem
    {
        public string IP { get; set; }
        public DateTime DateTime { get; set; }
        public string RuleNameIn { get; set; }
        public string RuleNameOut { get; set; }
        public string Status { get; set; }
    }

    // Clase para ordenar ListViewItems
    public class ListViewItemComparer : System.Collections.IComparer
    {
        private int col;
        private SortOrder order;

        public ListViewItemComparer(int column, SortOrder sortOrder)
        {
            col = column;
            order = sortOrder;
        }

        public int Compare(object x, object y)
        {
            ListViewItem itemX = (ListViewItem)x;
            ListViewItem itemY = (ListViewItem)y;

            string textX = itemX.SubItems[col].Text;
            string textY = itemY.SubItems[col].Text;

            // Intentar convertir a números si es posible
            double numX, numY;
            bool isNumX = double.TryParse(textX, out numX);
            bool isNumY = double.TryParse(textY, out numY);

            int result;

            if (isNumX && isNumY)
            {
                // Comparación numérica
                result = numX.CompareTo(numY);
            }
            else
            {
                // Comparación de texto
                result = string.Compare(textX, textY, StringComparison.OrdinalIgnoreCase);
            }

            // Aplicar el orden (ascendente o descendente)
            if (order == SortOrder.Descending)
            {
                return -result; // Invertir para orden descendente (mayor a menor)
            }
            else
            {
                return result; // Orden ascendente (menor a mayor)
            }
        }
    }
}