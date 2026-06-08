using System.Data;
using System.Drawing;
using System.Windows.Forms;
using OfficeOpenXml;

namespace CES_WebCrawler;

public class MainForm : Form
{
    private TextBox txtFilePath = null!;
    private Button btnBrowse = null!;
    private Button btnStart = null!;
    private Button btnCancel = null!;
    private ProgressBar progressBar = null!;
    private Label lblProgress = null!;
    private Label lblStatus = null!;
    private RichTextBox rtbLog = null!;

    private CancellationTokenSource? _cts;

    public MainForm()
    {
        InitializeComponent();
        AppendLog("Welcome to the NCSU CES Plant Toolbox Scraper.");
        AppendLog("Browse for an Excel file that has a sheet named 'Plant Page List'.");
        AppendLog("That sheet needs a table with a 'Page' column containing CES plant URLs.");
        AppendLog("The scraper will add a 'Plant Collection' sheet with all the extracted data.");
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        Text = "NCSU CES Plant Toolbox Scraper";
        ClientSize = new Size(680, 600);
        MinimumSize = new Size(540, 520);
        StartPosition = FormStartPosition.CenterScreen;

        // ── File picker ─────────────────────────────────────────────────────
        var gbFile = new GroupBox
        {
            Text = "Input Excel File",
            Location = new Point(12, 12),
            Size = new Size(656, 55),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        txtFilePath = new TextBox
        {
            Location = new Point(8, 22),
            Size = new Size(548, 23),
            PlaceholderText = "Select an Excel file containing a 'Plant Page List' sheet...",
            ReadOnly = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        btnBrowse = new Button
        {
            Text = "Browse...",
            Location = new Point(562, 21),
            Size = new Size(84, 25),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        btnBrowse.Click += BtnBrowse_Click;
        gbFile.Controls.AddRange(new Control[] { txtFilePath, btnBrowse });

        // ── Action buttons ───────────────────────────────────────────────────
        btnStart = new Button
        {
            Text = "Start Scraping",
            Location = new Point(12, 78),
            Size = new Size(130, 32),
            Enabled = false
        };
        btnStart.Click += BtnStart_Click;

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(150, 78),
            Size = new Size(88, 32),
            Enabled = false
        };
        btnCancel.Click += BtnCancel_Click;

        // ── Progress ─────────────────────────────────────────────────────────
        var gbProgress = new GroupBox
        {
            Text = "Progress",
            Location = new Point(12, 122),
            Size = new Size(656, 68),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        progressBar = new ProgressBar
        {
            Location = new Point(8, 20),
            Size = new Size(640, 22),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        lblProgress = new Label
        {
            Text = "Ready",
            Location = new Point(8, 47),
            Size = new Size(200, 16),
            AutoSize = false
        };
        lblStatus = new Label
        {
            Text = "",
            Location = new Point(214, 47),
            Size = new Size(434, 16),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleRight,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        gbProgress.Controls.AddRange(new Control[] { progressBar, lblProgress, lblStatus });

        // ── Log ──────────────────────────────────────────────────────────────
        var gbLog = new GroupBox
        {
            Text = "Log",
            Location = new Point(12, 202),
            Size = new Size(656, 386),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right
        };
        rtbLog = new RichTextBox
        {
            Location = new Point(8, 18),
            Size = new Size(640, 360),
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            Font = new Font("Consolas", 9f),
            BackColor = Color.FromArgb(22, 22, 22),
            ForeColor = Color.LightGreen,
            BorderStyle = BorderStyle.None,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right
        };
        gbLog.Controls.Add(rtbLog);

        Controls.AddRange(new Control[] { gbFile, btnStart, btnCancel, gbProgress, gbLog });
        ResumeLayout(false);
    }

    // ── Event handlers ───────────────────────────────────────────────────────

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Select Input Excel File",
            Filter = "Excel Files (*.xlsx)|*.xlsx",
            CheckFileExists = true
        };
        if (ofd.ShowDialog() == DialogResult.OK)
        {
            txtFilePath.Text = ofd.FileName;
            btnStart.Enabled = true;
            AppendLog($"Selected: {ofd.FileName}");
        }
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        string filePath = txtFilePath.Text;
        if (!File.Exists(filePath))
        {
            MessageBox.Show("File not found. Please select a valid Excel file.", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        SetUiRunning(true);
        rtbLog.Clear();
        progressBar.Value = 0;
        lblProgress.Text = "Starting...";
        lblStatus.Text = "";

        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var progress = new Progress<ScrapeProgress>(UpdateProgress);

        try
        {
            await Task.Run(() => RunScrape(filePath, progress, token), token);
            AppendLog($"Done! Saved: {filePath}", color: Color.Cyan);
            MessageBox.Show($"Scraping complete!\nSaved: {filePath}", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            AppendLog("Scraping cancelled.", color: Color.Yellow);
            lblProgress.Text = "Cancelled";
            lblStatus.Text = "";
        }
        catch (Exception ex)
        {
            AppendLog($"Fatal error: {ex.Message}", isError: true);
            MessageBox.Show($"An error occurred:\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetUiRunning(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void BtnCancel_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        btnCancel.Enabled = false;
        AppendLog("Cancellation requested...", color: Color.Yellow);
    }

    // ── Scraping logic (runs on background thread) ───────────────────────────

    private static void RunScrape(string filePath, IProgress<ScrapeProgress> progress, CancellationToken token)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var ep = new ExcelPackage();

        Report(progress, 0, 0, "Opening file...", $"Opening: {Path.GetFileName(filePath)}");
        var epl = new ExcelPlantList(ref ep, filePath);
        int total = epl.PlantPages.Count;
        Report(progress, 0, total, $"Found {total} URLs", $"Found {total} plant page URLs to scrape");

        var ppc = new PlantPageCollection();
        int current = 0;

        foreach (string url in epl.PlantPages)
        {
            token.ThrowIfCancellationRequested();
            string plantName = url.TrimEnd('/').Split('/').Last();
            Report(progress, current, total, $"Scraping: {plantName}");

            try
            {
                ppc.Add(PlantPageScraper.Scrape(url));
                current++;
                Report(progress, current, total, $"Done: {plantName}", $"  [OK] {plantName}");
            }
            catch (Exception ex)
            {
                current++;
                Report(progress, current, total, $"Error: {plantName}",
                    $"  [ERR] {plantName}: {ex.Message}", isError: true);
            }
        }

        token.ThrowIfCancellationRequested();
        Report(progress, total, total, "Exporting...", "Building data table...");
        DataTable dt = ppc.ToDataTable();

        if (ep.Workbook.Worksheets["Plant Collection"] != null)
            ep.Workbook.Worksheets.Delete("Plant Collection");

        ep.Workbook.Worksheets.Add("Plant Collection");
        ExcelWorksheet ews = ep.Workbook.Worksheets["Plant Collection"];
        ews.Cells["A1"].LoadFromDataTable(dt, true);
        ews.Tables.Add(ews.Cells[1, 1, dt.Rows.Count + 1, dt.Columns.Count], "table_plants");
        ews.Tables["table_plants"].ShowHeader = true;
        ews.Tables["table_plants"].ShowFilter = true;

        Report(progress, total, total, "Saving...", $"Saving to {Path.GetFileName(filePath)}...");
        ep.SaveAs(new FileInfo(filePath));
    }

    private static void Report(IProgress<ScrapeProgress> p, int current, int total,
        string status, string? message = null, bool isError = false)
    {
        p.Report(new ScrapeProgress
        {
            Current = current,
            Total = total,
            Status = status,
            Message = message,
            IsError = isError
        });
    }

    // ── UI helpers ───────────────────────────────────────────────────────────

    private void UpdateProgress(ScrapeProgress p)
    {
        if (p.Total > 0)
        {
            progressBar.Maximum = p.Total;
            progressBar.Value = Math.Min(p.Current, p.Total);
            lblProgress.Text = $"{p.Current} / {p.Total} plants";
        }
        else
        {
            lblProgress.Text = "Working...";
        }
        lblStatus.Text = p.Status;
        if (p.Message != null)
            AppendLog(p.Message, p.IsError);
    }

    private void SetUiRunning(bool running)
    {
        btnStart.Enabled = !running;
        btnBrowse.Enabled = !running;
        btnCancel.Enabled = running;
    }

    private void AppendLog(string message, bool isError = false, Color? color = null)
    {
        if (InvokeRequired)
        {
            Invoke(() => AppendLog(message, isError, color));
            return;
        }
        rtbLog.SelectionStart = rtbLog.TextLength;
        rtbLog.SelectionLength = 0;
        rtbLog.SelectionColor = color ?? (isError ? Color.Tomato : Color.LightGreen);
        rtbLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
        rtbLog.ScrollToCaret();
    }
}

internal class ScrapeProgress
{
    public int Current { get; set; }
    public int Total { get; set; }
    public string Status { get; set; } = "";
    public string? Message { get; set; }
    public bool IsError { get; set; }
}
