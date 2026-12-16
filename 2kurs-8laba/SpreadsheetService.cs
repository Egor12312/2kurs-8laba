using System.Globalization;
using ClosedXML.Excel;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Util.Store;

namespace Lab6Slae;

internal sealed class SpreadsheetTable {
  public double[,] A { get; }
  public double[] B { get; }
  public double?[] X { get; }
  public int Size => B.Length;

  public SpreadsheetTable(double[,] A, double[] B, double?[] X)
  {
    this.A = A;
    this.B = B;
    this.X = X;
  }
}

internal static class SpreadsheetService {
  public static SpreadsheetTable LoadExcel(string path)
  {
    using var book = new XLWorkbook(path);
    var sheet = book.Worksheet(1);
    int n = sheet.LastRowUsed()?.RowNumber() ?? 0;
    if (n < 2 || n > 50) throw new FormatException("Размер таблицы должен быть от 2 до 50.");
    if ((sheet.LastColumnUsed()?.ColumnNumber() ?? 0) < n + 1)
      throw new FormatException("В таблице нужны столбцы A и B.");

    var A = new double[n, n];
    var B = new double[n];
    var X = new double?[n];
    for (int i = 0; i < n; i++)
    {
      for (int j = 0; j < n; j++) A[i, j] = ReadNumber(sheet.Cell(i + 1, j + 1).GetValue<string>());
      B[i] = ReadNumber(sheet.Cell(i + 1, n + 1).GetValue<string>());
      if (sheet.LastColumnUsed()?.ColumnNumber() >= n + 2)
        X[i] = ReadOptionalNumber(sheet.Cell(i + 1, n + 2).GetValue<string>());
    }
    return new SpreadsheetTable(A, B, X);
  }

  public static void SaveExcel(string path, SpreadsheetTable table)
  {
    using var book = new XLWorkbook();
    var sheet = book.AddWorksheet("Расчет");
    int n = table.Size;
    for (int i = 0; i < n; i++)
    {
      for (int j = 0; j < n; j++) sheet.Cell(i + 1, j + 1).Value = table.A[i, j];
      sheet.Cell(i + 1, n + 1).Value = table.B[i];
      if (table.X[i].HasValue) sheet.Cell(i + 1, n + 2).Value = table.X[i]!.Value;
    }
    sheet.Columns().AdjustToContents();
    book.SaveAs(path);
  }

  public static async Task<SpreadsheetTable> LoadGoogle(string spreadsheetId)
  {
    using var service = await GetSheetsService();
    var info = await service.Spreadsheets.Get(spreadsheetId).ExecuteAsync();
    string title = info.Sheets![0].Properties!.Title!;
    var response = await service.Spreadsheets.Values
        .Get(spreadsheetId, "'" + title.Replace("'", "''") + "'!A1:AZ51")
        .ExecuteAsync();

    var values = response.Values;
    if (values == null || values.Count < 2) throw new FormatException("В таблице нет данных.");
    int n = values.Count;
    if (n > 50) throw new FormatException("Размер таблицы должен быть от 2 до 50.");

    var A = new double[n, n];
    var B = new double[n];
    var X = new double?[n];
    for (int i = 0; i < n; i++)
    {
      if (values[i].Count < n + 1) throw new FormatException("В таблице нужны столбцы A и B.");
      for (int j = 0; j < n; j++) A[i, j] = ReadNumber(values[i][j]);
      B[i] = ReadNumber(values[i][n]);
      if (values[i].Count > n + 1) X[i] = ReadOptionalNumber(values[i][n + 1]);
    }
    return new SpreadsheetTable(A, B, X);
  }

  public static async Task SaveGoogle(string spreadsheetId, SpreadsheetTable table)
  {
    using var service = await GetSheetsService();
    var add = new AddSheetRequest
    {
      Properties = new SheetProperties { Title = "Результат " + DateTime.Now.ToString("yyyyMMdd_HHmmss") }
    };
    var batch = new BatchUpdateSpreadsheetRequest
    {
      Requests = new List<Request> { new() { AddSheet = add } }
    };
    var response = await service.Spreadsheets.BatchUpdate(batch, spreadsheetId).ExecuteAsync();
    string title = response.Replies![0].AddSheet!.Properties!.Title!;

    int n = table.Size;
    var rows = new List<IList<object>>();
    for (int i = 0; i < n; i++)
    {
      var row = new List<object>();
      for (int j = 0; j < n; j++) row.Add(table.A[i, j]);
      row.Add(table.B[i]);
      row.Add(table.X[i].HasValue ? table.X[i]!.Value : "");
      rows.Add(row);
    }
    var body = new ValueRange { Values = rows };
    var update = service.Spreadsheets.Values.Update(body, spreadsheetId, "'" + title + "'!A1");
    update.ValueInputOption = SpreadsheetsResource.ValuesResource.UpdateRequest.ValueInputOptionEnum.USERENTERED;
    await update.ExecuteAsync();
  }

  private static async Task<SheetsService> GetSheetsService()
  {
    string secretPath = Path.Combine(AppContext.BaseDirectory, "client_secret.json");
    using var stream = new FileStream(secretPath, FileMode.Open, FileAccess.Read);
    var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
        GoogleClientSecrets.FromStream(stream).Secrets,
        new[] { SheetsService.Scope.Spreadsheets }, "user", CancellationToken.None,
        new FileDataStore(Path.Combine(AppContext.BaseDirectory, "token.json"), true));
    return new SheetsService(new BaseClientService.Initializer
    {
      HttpClientInitializer = credential,
      ApplicationName = "Lab6Slae"
    });
  }

  private static double ReadNumber(object? value)
  {
    string text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
    if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out double number) && double.IsFinite(number)) return number;
    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && double.IsFinite(number)) return number;
    throw new FormatException("В таблице есть пустая или некорректная ячейка.");
  }

  private static double? ReadOptionalNumber(object? value)
  {
    string text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "";
    if (string.IsNullOrWhiteSpace(text)) return null;
    return ReadNumber(value);
  }
}
