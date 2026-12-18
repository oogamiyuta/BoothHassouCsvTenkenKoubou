Imports System.Text.RegularExpressions
Public Class ColumnMap
    Public Property Postal As Integer = -1
    Public Property Address As Integer = -1
    Public Property Name As Integer = -1
    Public Property Phone As Integer = -1
    Public Property OrderId As Integer = -1
End Class
Public Class Issue
    Public Property RowNumber As Integer
    Public Property Level As String = "注意"
    Public Property Message As String = ""
    Public Property SourceFile As String = ""
End Class
Public Class TenkenResult
    Public Property Headers As New List(Of String)()
    Public Property Rows As New List(Of List(Of String))()
    Public Property Map As New ColumnMap()
    Public Property Issues As New List(Of Issue)()
    Public Property EncodingName As String = ""
    Public Property SourceFile As String = ""
End Class
Public Module TenkenEngine
    Public Function DetectColumns(headers As List(Of String)) As ColumnMap
        Dim map As New ColumnMap()
        For i = 0 To headers.Count - 1
            Dim h = headers(i).Trim().ToLower()
            If map.Postal < 0 AndAlso (h.Contains("郵便") OrElse h.Contains("〒") OrElse h.Contains("zip") OrElse h.Contains("postal")) Then map.Postal = i
            If map.Address < 0 AndAlso (h.Contains("住所") OrElse h.Contains("address") OrElse h.Contains("都道府県")) Then map.Address = i
            If map.Name < 0 AndAlso (h.Contains("氏名") OrElse h.Contains("名前") OrElse h.Contains("宛名") OrElse h = "name") Then map.Name = i
            If map.Phone < 0 AndAlso (h.Contains("電話") OrElse h.Contains("tel") OrElse h.Contains("phone")) Then map.Phone = i
            If map.OrderId < 0 AndAlso (h.Contains("注文") OrElse h.Contains("order")) Then map.OrderId = i
        Next
        Return map
    End Function
    Public Function Check(rows As List(Of List(Of String)), Optional map As ColumnMap = Nothing, Optional sourceFile As String = "") As TenkenResult
        Dim result As New TenkenResult With {.SourceFile = sourceFile}
        If rows.Count = 0 Then
            result.Issues.Add(New Issue With {.RowNumber = 0, .Level = "NG", .Message = "データがありません。", .SourceFile = sourceFile})
            Return result
        End If
        result.Headers = rows(0)
        result.Rows = rows.Skip(1).ToList()
        result.Map = If(map, DetectColumns(result.Headers))
        Dim m = result.Map
        If m.Postal < 0 Then result.Issues.Add(MakeIssue(1, "NG", "郵便番号の列が見つかりません。", sourceFile))
        If m.Address < 0 Then result.Issues.Add(MakeIssue(1, "NG", "住所の列が見つかりません。", sourceFile))
        If m.Name < 0 Then result.Issues.Add(MakeIssue(1, "NG", "氏名の列が見つかりません。", sourceFile))
        Dim seen As New Dictionary(Of String, Integer)()
        For i = 0 To result.Rows.Count - 1
            Dim row = result.Rows(i)
            Dim rowNo = i + 2
            If row.All(Function(c) String.IsNullOrWhiteSpace(c)) Then
                result.Issues.Add(MakeIssue(rowNo, "注意", "空行です。", sourceFile)) : Continue For
            End If
            Dim postal = Cell(row, m.Postal), address = Cell(row, m.Address), name = Cell(row, m.Name), phone = Cell(row, m.Phone)
            If m.Postal >= 0 Then CheckPostal(postal, rowNo, result, sourceFile)
            If m.Name >= 0 AndAlso String.IsNullOrWhiteSpace(name) Then result.Issues.Add(MakeIssue(rowNo, "NG", "氏名が空です。", sourceFile))
            If m.Address >= 0 Then
                If String.IsNullOrWhiteSpace(address) Then
                    result.Issues.Add(MakeIssue(rowNo, "NG", "住所が空です。", sourceFile))
                Else
                    If address.Trim().Length < 6 Then result.Issues.Add(MakeIssue(rowNo, "NG", $"住所が短すぎます: {address}", sourceFile))
                    If Not Regex.IsMatch(address, "(都|道|府|県)") Then result.Issues.Add(MakeIssue(rowNo, "注意", "住所に都道府県が含まれていない可能性があります。", sourceFile))
                    If Not Regex.IsMatch(address, "[0-9０-９]") Then result.Issues.Add(MakeIssue(rowNo, "注意", "住所に番地(数字)が含まれていません。", sourceFile))
                    If address.Length > 100 Then result.Issues.Add(MakeIssue(rowNo, "注意", "住所が100文字を超えています。宛名ラベルに収まるか確認してください。", sourceFile))
                End If
            End If
            If m.Phone >= 0 AndAlso phone.Trim() <> "" Then
                Dim digits = Regex.Replace(ToHalfWidth(phone), "[^0-9]", "")
                If digits.Length < 10 OrElse digits.Length > 11 Then result.Issues.Add(MakeIssue(rowNo, "注意", $"電話番号の桁数が不自然です: {phone}", sourceFile))
            End If
            For Each c In row
                If c <> c.Trim() Then result.Issues.Add(MakeIssue(rowNo, "注意", "前後に空白が含まれています。", sourceFile)) : Exit For
            Next
            If row.Any(Function(c) Regex.IsMatch(c, "[ｱ-ﾝﾞﾟ]")) Then result.Issues.Add(MakeIssue(rowNo, "注意", "半角カナが含まれています。", sourceFile))
            Dim key = postal.Trim() & "|" & address.Trim() & "|" & name.Trim()
            If name.Trim() <> "" Then
                If seen.ContainsKey(key) Then
                    result.Issues.Add(MakeIssue(rowNo, "注意", $"重複の可能性があります({seen(key)}行目と同じ宛先)。", sourceFile))
                Else
                    seen(key) = rowNo
                End If
            End If
        Next
        Return result
    End Function
    Private Sub CheckPostal(postal As String, rowNo As Integer, result As TenkenResult, sourceFile As String)
        Dim p = postal.Trim()
        If p = "" Then result.Issues.Add(MakeIssue(rowNo, "NG", "郵便番号が空です。", sourceFile)) : Return
        If Regex.IsMatch(p, "[０-９]") Then result.Issues.Add(MakeIssue(rowNo, "注意", $"郵便番号に全角数字が含まれています: {p}", sourceFile))
        Dim half = ToHalfWidth(p).Replace("〒", "")
        If Regex.IsMatch(half, "^[0-9]{7}$") Then
            result.Issues.Add(MakeIssue(rowNo, "注意", $"郵便番号にハイフンがありません: {p}", sourceFile))
        ElseIf Not Regex.IsMatch(half, "^[0-9]{3}-[0-9]{4}$") Then
            result.Issues.Add(MakeIssue(rowNo, "NG", $"郵便番号の形式が不正です: {p}", sourceFile))
        End If
    End Sub
    Public Function ToHalfWidth(s As String) As String
        Dim sb As New Text.StringBuilder()
        For Each c In s
            If c >= "０"c AndAlso c <= "９"c Then
                sb.Append(ChrW(AscW(c) - AscW("０"c) + AscW("0"c)))
            ElseIf c = "－"c Then
                sb.Append("-"c)
            Else
                sb.Append(c)
            End If
        Next
        Return sb.ToString()
    End Function
    Public Function Cell(row As List(Of String), idx As Integer) As String
        Return If(idx >= 0 AndAlso idx < row.Count, row(idx), "")
    End Function
    Private Function MakeIssue(rowNo As Integer, level As String, message As String, sourceFile As String) As Issue
        Return New Issue With {.RowNumber = rowNo, .Level = level, .Message = message, .SourceFile = sourceFile}
    End Function
    Public Function ReportCsv(result As TenkenResult) As String
        Dim rows As New List(Of IEnumerable(Of String)) From {New List(Of String) From {"ファイル", "行", "レベル", "指摘"}}
        For Each i In result.Issues
            rows.Add(New List(Of String) From {i.SourceFile, i.RowNumber.ToString(), i.Level, i.Message})
        Next
        Return CsvEngine.ToCsv(rows)
    End Function
    Public Function Summary(result As TenkenResult) As String
        Dim ng = result.Issues.Where(Function(i) i.Level = "NG").Count()
        Return $"データ {result.Rows.Count}件 / 指摘 {result.Issues.Count}件(NG {ng}件・注意 {result.Issues.Count - ng}件)" &
               If(result.EncodingName <> "", $" / 文字コード {result.EncodingName}", "")
    End Function
    Public Function DemoRows() As List(Of List(Of String))
        Return CsvEngine.Parse(
            "注文番号,郵便番号,住所,氏名,電話番号" & vbLf &
            "DUMMY-001,100-0001,東京都千代田区千代田1-1,山田 太郎(ダミー),090-0000-0001" & vbLf &
            "DUMMY-002,5300001,大阪府大阪市北区梅田1-1,佐藤 花子(ダミー),090-0000-0002" & vbLf &
            "DUMMY-003,１２３-４５６７,北海道札幌市中央区大通1-1,鈴木 一郎(ダミー)," & vbLf &
            "DUMMY-004,,住所未入力の例,,123" & vbLf &
            "DUMMY-005,100-0001,東京都千代田区千代田1-1,山田 太郎(ダミー),090-0000-0001")
    End Function
End Module
