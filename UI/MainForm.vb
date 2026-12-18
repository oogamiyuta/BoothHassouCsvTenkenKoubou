Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms
Public Class MainForm
    Inherits Form
    Private ReadOnly _grid As New DataGridView()
    Private ReadOnly _status As New Label()
    Private _result As TenkenResult = Nothing
    Public Sub New()
        Text = Edition.AppName & " v" & Edition.VersionText
        Width = 1180 : Height = 720 : Font = New Font("Yu Gothic UI", 10)
        _grid.Dock = DockStyle.Fill : _grid.ReadOnly = True : _grid.AllowUserToAddRows = False
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect : _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        For Each h In {"行", "レベル", "指摘"}
            _grid.Columns.Add(h, h)
        Next
        Dim top As New Panel With {.Dock = DockStyle.Top, .Height = 60, .Padding = New Padding(10)}
        Dim btn As New Button With {.Text = "発送CSVを選んで点検(元のファイルは変更しません)", .Left = 10, .Top = 10, .Width = 460, .Height = 40}
        AddHandler btn.Click, Sub() PickFile()
        top.Controls.Add(btn)
        Dim btnReport As New Button With {.Text = "指摘レポートCSV出力", .Left = 490, .Top = 10, .Width = 260, .Height = 40}
        AddHandler btnReport.Click, Sub() ExportReport()
        top.Controls.Add(btnReport)
        Dim note As New Label With {.Dock = DockStyle.Bottom, .Height = 44,
            .Text = "住所の実在確認は行いません(形式チェックのみ)。外部送信は行いません。有料版では複数ファイル一括・修正候補プレビュー・修正済みコピー出力が使えます。"}
        _status.Dock = DockStyle.Bottom : _status.Height = 30
        Dim ad As New Label With {.Dock = DockStyle.Bottom, .Height = 34, .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = Color.FromArgb(255, 243, 205), .Text = "広告: 有料版では一括点検・修正候補プレビュー・修正済みコピー出力が使えます"}
        Controls.Add(_grid) : Controls.Add(top) : Controls.Add(note) : Controls.Add(_status) : Controls.Add(ad)
    End Sub
    Public Sub LoadDemoData()
        _result = TenkenEngine.Check(TenkenEngine.DemoRows(), Nothing, "demo.csv(ダミー)")
        _result.EncodingName = "UTF-8"
        RefreshGrid()
    End Sub
    Private Sub PickFile()
        Using dlg As New OpenFileDialog With {.Filter = "CSV|*.csv"}
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Dim enc As String = ""
            Dim text = CsvEngine.DecodeBytes(File.ReadAllBytes(dlg.FileName), enc)
            _result = TenkenEngine.Check(CsvEngine.Parse(text), Nothing, Path.GetFileName(dlg.FileName))
            _result.EncodingName = enc
            RefreshGrid()
        End Using
    End Sub
    Private Sub RefreshGrid()
        _grid.Rows.Clear()
        If _result Is Nothing Then Return
        For Each i In _result.Issues
            Dim idx = _grid.Rows.Add(i.RowNumber.ToString(), i.Level, i.Message)
            If i.Level = "NG" Then _grid.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(248, 215, 218)
            If i.Level = "注意" Then _grid.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(255, 243, 205)
        Next
        _status.Text = TenkenEngine.Summary(_result)
    End Sub
    Private Sub ExportReport()
        If _result Is Nothing Then MessageBox.Show("先に点検を実行してください。") : Return
        Using dlg As New SaveFileDialog With {.FileName = "発送CSV点検レポート.csv", .Filter = "CSV|*.csv"}
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Dim path = CsvEngine.NonOverwritePath(dlg.FileName)
            File.WriteAllText(path, TenkenEngine.ReportCsv(_result), New System.Text.UTF8Encoding(True))
            MessageBox.Show("出力しました(上書きしていません): " & path, "完了")
        End Using
    End Sub
End Class
