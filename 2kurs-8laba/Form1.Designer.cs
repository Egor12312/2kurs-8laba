#nullable enable

namespace Lab6Slae;

partial class Form1 {
  private System.ComponentModel.IContainer? components = null;

  protected override void Dispose(bool disposing)
  {
    if (disposing) components?.Dispose();
    base.Dispose(disposing);
  }

  private void InitializeComponent()
  {
    components = new System.ComponentModel.Container();
    AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
    ClientSize = new System.Drawing.Size(1100, 620);
    MinimumSize = new System.Drawing.Size(850, 500);
    StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
    Text = "Лабораторная работа №8 — решение СЛАУ";
  }
}
