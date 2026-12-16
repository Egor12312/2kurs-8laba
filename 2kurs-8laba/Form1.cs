using System.Diagnostics;
using System.Globalization;

namespace Lab6Slae;

public partial class Form1 : Form {
  private readonly NumericUpDown sizeInput = new() { Minimum = 2, Maximum = 50, Value = 3, Width = 60 };
  private readonly DataGridView gridA = new();
  private readonly DataGridView gridB = new();
  private readonly DataGridView gridX = new();
  private readonly Label timeLabel = new() { AutoSize = true, Text = "Время: —" };
  private readonly ToolStripMenuItem calculateMenu = new("Рассчитать");
  private readonly ToolStripMenuItem gaussItem = new("Метод Гаусса") { CheckOnClick = true };
  private readonly ToolStripMenuItem jordanItem = new("Метод Жордана — Гаусса") { CheckOnClick = true };
  private readonly ToolStripMenuItem cramerItem = new("Метод Крамера") { CheckOnClick = true };

  public Form1()
  {
    InitializeComponent();
    CreateInterface();
    CreateGrids(3);
  }

  private void CreateInterface()
  {
    var menu = new MenuStrip();
    var file = new ToolStripMenuItem("Файл");
    file.DropDownItems.Add("Загрузить из Excel", null, (_, _) => LoadExcel());
    file.DropDownItems.Add("Загрузить из Google Таблиц", null, async (_, _) => await LoadGoogle());
    file.DropDownItems.Add("Экспорт в Excel", null, (_, _) => ExportExcel());
    file.DropDownItems.Add("Экспорт в Google Таблицы", null, async (_, _) => await ExportGoogle());
    var data = new ToolStripMenuItem("Данные");
    data.DropDownItems.Add("Создать матрицу", null, (_, _) => ResizeMatrix());
    data.DropDownItems.Add("Сгенерировать", null, (_, _) => Generate());
    data.DropDownItems.Add("Очистить", null, (_, _) => Clear());
    gaussItem.Click += async (_, _) => await CalculateSelected();
    jordanItem.Click += async (_, _) => await CalculateSelected();
    cramerItem.Click += async (_, _) => await CalculateSelected();
    calculateMenu.DropDownItems.Add(gaussItem);
    calculateMenu.DropDownItems.Add(jordanItem);
    calculateMenu.DropDownItems.Add(cramerItem);
    calculateMenu.DropDownItems.Add(new ToolStripSeparator());
    calculateMenu.DropDownItems.Add("Рассчитать отмеченные", null, async (_, _) => await CalculateSelected());
    menu.Items.Add(file);
    menu.Items.Add(data);
    menu.Items.Add(calculateMenu);
    MainMenuStrip = menu;

    var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new System.Windows.Forms.Padding(8, 8, 0, 0) };
    top.Controls.Add(new Label { Text = "Размерность:", AutoSize = true, Padding = new System.Windows.Forms.Padding(0, 4, 0, 0) });
    top.Controls.Add(sizeInput);
    top.Controls.Add(timeLabel);
    timeLabel.Padding = new System.Windows.Forms.Padding(12, 4, 0, 0);

    var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2, Padding = new System.Windows.Forms.Padding(8) };
    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.5f));
    layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.5f));
    layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
    layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
    layout.Controls.Add(new Label { Text = "Коэффициенты матрицы A", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 0, 0);
    layout.Controls.Add(new Label { Text = "Свободные члены B", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 1, 0);
    layout.Controls.Add(new Label { Text = "Решение X (вывод)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 2, 0);
    gridA.Dock = gridB.Dock = gridX.Dock = DockStyle.Fill;
    ConfigureGrid(gridA); ConfigureGrid(gridB); ConfigureGrid(gridX);
    layout.Controls.Add(gridA, 0, 1); layout.Controls.Add(gridB, 1, 1); layout.Controls.Add(gridX, 2, 1);
    // Сначала добавляем заполняемую область, затем верхние панели.
    Controls.Add(layout);
    Controls.Add(top);
    Controls.Add(menu);
  }

  private static void ConfigureGrid(DataGridView grid)
  {
    grid.AllowUserToAddRows = false;
    grid.AllowUserToDeleteRows = false;
    grid.RowHeadersVisible = true;
    grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
    grid.AllowUserToResizeRows = false;
  }

  private void CreateGrids(int n)
  {
    gridA.Columns.Clear(); gridB.Columns.Clear(); gridX.Columns.Clear();
    gridA.Rows.Clear(); gridB.Rows.Clear(); gridX.Rows.Clear();
    for (int j = 0; j < n; j++) gridA.Columns.Add("A" + j, "a" + (j + 1));
    gridB.Columns.Add("B", "b"); gridX.Columns.Add("X", "x");
    gridA.Rows.Add(n); gridB.Rows.Add(n); gridX.Rows.Add(n);
    for (int i = 0; i < n; i++) { gridB.Rows[i].HeaderCell.Value = (i + 1).ToString(); gridX.Rows[i].HeaderCell.Value = (i + 1).ToString(); }
    gridX.ReadOnly = true;
  }

  private void ResizeMatrix()
  {
    int oldSize = gridA.RowCount;
    int newSize = (int)sizeInput.Value;
    var oldA = new object?[oldSize, oldSize];
    var oldB = new object?[oldSize];
    gridA.EndEdit();
    gridB.EndEdit();
    for (int i = 0; i < oldSize; i++)
    {
      for (int j = 0; j < oldSize; j++) oldA[i, j] = gridA.Rows[i].Cells[j].Value;
      oldB[i] = gridB.Rows[i].Cells[0].Value;
    }
    CreateGrids(newSize);
    int copySize = Math.Min(oldSize, newSize);
    for (int i = 0; i < copySize; i++)
    {
      for (int j = 0; j < copySize; j++) gridA.Rows[i].Cells[j].Value = oldA[i, j];
      gridB.Rows[i].Cells[0].Value = oldB[i];
    }
    ClearResult();
  }

  private void Generate()
  {
    var random = new Random();
    for (int i = 0; i < gridA.RowCount; i++)
    {
      for (int j = 0; j < gridA.ColumnCount; j++) gridA.Rows[i].Cells[j].Value = random.Next(-10, 11);
      gridB.Rows[i].Cells[0].Value = random.Next(-10, 11);
    }
    ClearResult();
  }

  private void Clear()
  {
    foreach (DataGridViewRow row in gridA.Rows) foreach (DataGridViewCell cell in row.Cells) cell.Value = null;
    foreach (DataGridViewRow row in gridB.Rows) row.Cells[0].Value = null;
    ClearResult();
  }

  private void ClearResult()
  {
    foreach (DataGridViewRow row in gridX.Rows) row.Cells[0].Value = null;
    timeLabel.Text = "Время: —";
  }

  private bool ReadInput(out double[,] A, out double[] B)
  {
    int n = gridA.RowCount;
    A = new double[n, n]; B = new double[n];
    try
    {
      for (int i = 0; i < n; i++)
      {
        for (int j = 0; j < n; j++) A[i, j] = ReadNumber(gridA.Rows[i].Cells[j].Value);
        B[i] = ReadNumber(gridB.Rows[i].Cells[0].Value);
      }
      return true;
    }
    catch (FormatException) { MessageBox.Show("Заполните все ячейки числами."); return false; }
  }

  private static double ReadNumber(object? value)
  {
    string s = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
    if (double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out double x) && double.IsFinite(x)) return x;
    if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.IsFinite(x)) return x;
    throw new FormatException();
  }

  private async Task CalculateSelected()
  {
    var methods = new List<int>();
    if (gaussItem.Checked) methods.Add(0);
    if (jordanItem.Checked) methods.Add(1);
    if (cramerItem.Checked) methods.Add(2);
    if (methods.Count == 0)
    {
      ClearResult();
      return;
    }
    if (!ReadInput(out double[,] A, out double[] B)) return;
    SetBusy(true); ClearResult();
    try
    {
      var result = await Task.Run(() =>
      {
        var results = new List<(int method, double[] X, double milliseconds)>();
        for (int i = 0; i < methods.Count; i++)
        {
          int method = methods[i];
          var watch = Stopwatch.StartNew();
          double[] X = method == 0 ? SlaeSolver.Gauss(A, B) : method == 1 ? SlaeSolver.JordanGauss(A, B) : SlaeSolver.Cramer(A, B);
          watch.Stop();
          results.Add((method, X, watch.Elapsed.TotalMilliseconds));
        }
        return results;
      });
      double[] X = result[result.Count - 1].X;
      for (int i = 0; i < X.Length; i++) gridX.Rows[i].Cells[0].Value = X[i].ToString("G10", CultureInfo.CurrentCulture);
      string times = "Время: ";
      for (int i = 0; i < result.Count; i++)
      {
        if (i > 0) times += "; ";
        times += GetMethodName(result[i].method) + " — " + result[i].milliseconds.ToString("F3", CultureInfo.CurrentCulture) + " мс";
      }
      timeLabel.Text = times;
    }
    catch (InvalidOperationException ex) { MessageBox.Show(ex.Message); }
    catch (Exception ex) { MessageBox.Show("Ошибка вычисления: " + ex.Message); }
    finally { SetBusy(false); }
  }

  private void SetBusy(bool busy)
  {
    MainMenuStrip!.Enabled = !busy;
    sizeInput.Enabled = !busy;
    gridA.Enabled = !busy;
    gridB.Enabled = !busy;
    Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
  }

  private static string GetMethodName(int method)
  {
    if (method == 0) return "Гаусс";
    if (method == 1) return "Жордан — Гаусс";
    return "Крамер";
  }

  private void LoadExcel()
  {
    using var dialog = new OpenFileDialog { Filter = "Книги Excel (*.xlsx)|*.xlsx" };
    if (dialog.ShowDialog() != DialogResult.OK) return;
    try
    {
      ShowTable(SpreadsheetService.LoadExcel(dialog.FileName));
    }
    catch (Exception ex) { MessageBox.Show("Не удалось загрузить Excel: " + ex.Message); }
  }

  private void ExportExcel()
  {
    using var dialog = new SaveFileDialog { Filter = "Книги Excel (*.xlsx)|*.xlsx", FileName = "Результат.xlsx" };
    if (dialog.ShowDialog() != DialogResult.OK) return;
    try
    {
      SpreadsheetTable? table = ReadTable();
      if (table == null) return;
      SpreadsheetService.SaveExcel(dialog.FileName, table);
    }
    catch (Exception ex) { MessageBox.Show("Не удалось сохранить Excel: " + ex.Message); }
  }

  private async Task LoadGoogle()
  {
    try
    {
      string id = GetSpreadsheetId();
      ShowTable(await SpreadsheetService.LoadGoogle(id));
    }
    catch (OperationCanceledException) { }
    catch (Exception ex) { MessageBox.Show("Не удалось загрузить таблицу: " + ex.Message); }
  }

  private async Task ExportGoogle()
  {
    try
    {
      string id = GetSpreadsheetId();
      SpreadsheetTable? table = ReadTable();
      if (table == null) return;
      await SpreadsheetService.SaveGoogle(id, table);
      MessageBox.Show("Данные экспортированы на новый лист.");
    }
    catch (OperationCanceledException) { }
    catch (Exception ex) { MessageBox.Show("Не удалось экспортировать таблицу: " + ex.Message); }
  }

  private SpreadsheetTable? ReadTable()
  {
    if (!ReadInput(out double[,] A, out double[] B)) return null;
    var X = new double?[B.Length];
    for (int i = 0; i < X.Length; i++)
    {
      object? value = gridX.Rows[i].Cells[0].Value;
      if (value != null && !string.IsNullOrWhiteSpace(value.ToString())) X[i] = ReadNumber(value);
    }
    return new SpreadsheetTable(A, B, X);
  }

  private void ShowTable(SpreadsheetTable table)
  {
    CreateGrids(table.Size);
    sizeInput.Value = table.Size;
    for (int i = 0; i < table.Size; i++)
    {
      for (int j = 0; j < table.Size; j++) gridA.Rows[i].Cells[j].Value = table.A[i, j];
      gridB.Rows[i].Cells[0].Value = table.B[i];
      if (table.X[i].HasValue) gridX.Rows[i].Cells[0].Value = table.X[i]!.Value;
    }
    timeLabel.Text = "Время: —";
  }

  private static string GetSpreadsheetId()
  {
    string? value = Microsoft.VisualBasic.Interaction.InputBox("Введите ссылку или ID таблицы:", "Google Таблицы");
    if (string.IsNullOrWhiteSpace(value)) throw new OperationCanceledException();
    int p = value.IndexOf("/d/", StringComparison.Ordinal);
    if (p >= 0)
    {
      string rest = value.Substring(p + 3);
      int slash = rest.IndexOf('/');
      return slash >= 0 ? rest[..slash] : rest;
    }
    return value.Trim();
  }
}
