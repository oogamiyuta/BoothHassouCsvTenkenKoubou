Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text
''' <summary>CSV解析と文字コード判定。Shift_JISはWindows標準APIで変換し外部ライブラリを使わない。</summary>
Public Module CsvEngine
    <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function MultiByteToWideChar(codePage As Integer, flags As Integer, src As Byte(), srcLen As Integer, dst As Char(), dstLen As Integer) As Integer
    End Function
    <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Function WideCharToMultiByte(codePage As Integer, flags As Integer, src As Char(), srcLen As Integer, dst As Byte(), dstLen As Integer, defChar As IntPtr, usedDef As IntPtr) As Integer
    End Function
    Public Function DecodeBytes(bytes As Byte(), ByRef encodingName As String) As String
        If bytes.Length >= 3 AndAlso bytes(0) = &HEF AndAlso bytes(1) = &HBB AndAlso bytes(2) = &HBF Then
            encodingName = "UTF-8(BOM付き)"
            Return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
        End If
        Try
            Dim strict As New UTF8Encoding(False, True)
            Dim text = strict.GetString(bytes)
            encodingName = "UTF-8"
            Return text
        Catch
            encodingName = "Shift_JIS(推定)"
            Return DecodeShiftJis(bytes)
        End Try
    End Function
    Public Function DecodeShiftJis(bytes As Byte()) As String
        Dim needed = MultiByteToWideChar(932, 0, bytes, bytes.Length, Nothing, 0)
        If needed <= 0 Then Return Encoding.Latin1.GetString(bytes)
        Dim chars(needed - 1) As Char
        MultiByteToWideChar(932, 0, bytes, bytes.Length, chars, needed)
        Return New String(chars)
    End Function
    Public Function EncodeShiftJis(text As String) As Byte()
        Dim chars = text.ToCharArray()
        Dim needed = WideCharToMultiByte(932, 0, chars, chars.Length, Nothing, 0, IntPtr.Zero, IntPtr.Zero)
        If needed <= 0 Then Return Encoding.UTF8.GetBytes(text)
        Dim bytes(needed - 1) As Byte
        WideCharToMultiByte(932, 0, chars, chars.Length, bytes, needed, IntPtr.Zero, IntPtr.Zero)
        Return bytes
    End Function
    Public Function Parse(text As String) As List(Of List(Of String))
        Dim rows As New List(Of List(Of String))()
        Dim row As New List(Of String)()
        Dim sb As New StringBuilder()
        Dim inQuotes = False
        Dim normalized = text.Replace(vbCrLf, vbLf)
        Dim i = 0
        While i < normalized.Length
            Dim c = normalized(i)
            If inQuotes Then
                If c = ChrW(34) Then
                    If i + 1 < normalized.Length AndAlso normalized(i + 1) = ChrW(34) Then sb.Append(ChrW(34)) : i += 1 Else inQuotes = False
                Else
                    sb.Append(c)
                End If
            ElseIf c = ChrW(34) Then
                inQuotes = True
            ElseIf c = ","c Then
                row.Add(sb.ToString()) : sb.Clear()
            ElseIf c = vbLf Then
                row.Add(sb.ToString()) : sb.Clear() : rows.Add(row) : row = New List(Of String)()
            Else
                sb.Append(c)
            End If
            i += 1
        End While
        If sb.Length > 0 OrElse row.Count > 0 Then row.Add(sb.ToString()) : rows.Add(row)
        Return rows
    End Function
    Public Function Escape(value As String) As String
        If value Is Nothing Then Return ""
        Dim q = ChrW(34)
        If value.Contains(",") OrElse value.Contains(q) OrElse value.Contains(vbLf) Then Return q & value.Replace(q, q & q) & q
        Return value
    End Function
    Public Function ToCsv(rows As IEnumerable(Of IEnumerable(Of String))) As String
        Return String.Join(vbCrLf, rows.Select(Function(r) String.Join(",", r.Select(Function(c) Escape(c))))) & vbCrLf
    End Function
    Public Function NonOverwritePath(path As String) As String
        If Not File.Exists(path) Then Return path
        Dim dir = IO.Path.GetDirectoryName(path) : Dim name = IO.Path.GetFileNameWithoutExtension(path) : Dim ext = IO.Path.GetExtension(path)
        Dim n = 2
        While File.Exists(IO.Path.Combine(dir, $"{name}({n}){ext}")) : n += 1 : End While
        Return IO.Path.Combine(dir, $"{name}({n}){ext}")
    End Function
End Module
