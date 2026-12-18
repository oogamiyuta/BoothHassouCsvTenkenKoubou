Imports System.IO
Public Module SelfTestRunner

    Private _pass As Integer = 0
    Private _fail As Integer = 0
    Private ReadOnly _lines As New List(Of String)()
    Private Sub Check(name As String, cond As Boolean)
        If cond Then _pass += 1 : _lines.Add("PASS: " & name) Else _fail += 1 : _lines.Add("FAIL: " & name)
    End Sub
    Private Function Finish(outDir As String) As Integer
        Directory.CreateDirectory(outDir)
        _lines.Add($"結果: {_pass}/{_pass + _fail} 合格")
        File.WriteAllLines(Path.Combine(outDir, "selftest-result.txt"), _lines, New Text.UTF8Encoding(False))
        Console.WriteLine(String.Join(vbLf, _lines))
        Return If(_fail = 0, 0, 1)
    End Function

    Public Function Run(outDir As String) As Integer
        Dim demo = TenkenEngine.Check(TenkenEngine.DemoRows())
        Check("ダミー5件", demo.Rows.Count = 5)
        Check("列自動判定", demo.Map.Postal = 1 AndAlso demo.Map.Address = 2 AndAlso demo.Map.Name = 3)
        Check("ハイフンなし指摘", demo.Issues.Any(Function(i) i.Message.Contains("ハイフンがありません")))
        Check("全角数字指摘", demo.Issues.Any(Function(i) i.Message.Contains("全角数字")))
        Check("郵便番号空はNG", demo.Issues.Any(Function(i) i.Level = "NG" AndAlso i.Message.Contains("郵便番号が空")))
        Check("氏名空はNG", demo.Issues.Any(Function(i) i.Message.Contains("氏名が空")))
        Check("重複指摘", demo.Issues.Any(Function(i) i.Message.Contains("重複")))
        Check("電話桁数指摘", demo.Issues.Any(Function(i) i.Message.Contains("電話番号")))
        Dim ok = TenkenEngine.Check(CsvEngine.Parse("郵便番号,住所,氏名" & vbLf & "100-0001,東京都千代田区千代田1-1,山田 太郎"))
        Check("正常データは指摘なし", ok.Issues.Count = 0)
        Dim bad = TenkenEngine.Check(CsvEngine.Parse("郵便番号,住所,氏名" & vbLf & "12-34,短い,"))
        Check("不正郵便番号はNG", bad.Issues.Any(Function(i) i.Message.Contains("形式が不正")))
        Check("短い住所はNG", bad.Issues.Any(Function(i) i.Message.Contains("短すぎます")))
        Dim noCol = TenkenEngine.Check(CsvEngine.Parse("a,b" & vbLf & "1,2"))
        Check("列なしはNG", noCol.Issues.Where(Function(i) i.Level = "NG").Count() = 3)
        Dim enc As String = ""
        Check("UTF-8 BOM判定", CsvEngine.DecodeBytes({&HEF, &HBB, &HBF, &H61}, enc) = "a" AndAlso enc.Contains("BOM"))
        Dim sjis = CsvEngine.EncodeShiftJis("郵便番号,住所,氏名")
        Dim decoded = CsvEngine.DecodeBytes(sjis, enc)
        Check("Shift_JIS判定と復号", enc.Contains("Shift_JIS") AndAlso decoded.Contains("郵便番号"))
        Dim q = ChrW(34)
        Check("CSV引用符解析", CsvEngine.Parse(q & "a,b" & q & ",c")(0)(0) = "a,b")
        Check("全角→半角", TenkenEngine.ToHalfWidth("１２３") = "123")
        Check("レポートCSV", TenkenEngine.ReportCsv(demo).Contains("レベル"))
        Check("集計文", TenkenEngine.Summary(demo).Contains("データ 5件"))
        Return Finish(outDir)
    End Function
End Module
