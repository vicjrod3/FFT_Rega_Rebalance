# Assembles the CSVs written by tools/level_comparison.py into an Excel workbook (needs Excel).
# Usage: powershell -File tools/level_comparison_xlsx.ps1 <csv dir> <output .xlsx>
param([string]$CsvDir, [string]$Out)
$ErrorActionPreference = 'Stop'
$xl = New-Object -ComObject Excel.Application
$xl.Visible = $false; $xl.DisplayAlerts = $false
try {
    $wb = $xl.Workbooks.Add()
    $first = $wb.Worksheets.Item(1)
    $files = Get-ChildItem $CsvDir -Filter *.csv | Sort-Object Name
    foreach ($f in $files) {
        $src = $xl.Workbooks.Open($f.FullName)
        $src.Worksheets.Item(1).Copy([Type]::Missing, $wb.Worksheets.Item($wb.Worksheets.Count))
        $src.Close($false)
        $ws = $wb.Worksheets.Item($wb.Worksheets.Count)
        $name = $f.BaseName -replace '^\d_', ''
        if ($name -eq 'Chart_data') { $name = 'Chart' }
        $ws.Name = $name
        if ($name -ne 'Summary') {
            $ws.Rows.Item(1).Font.Bold = $true
            $ws.Activate(); $xl.ActiveWindow.SplitRow = 1; $xl.ActiveWindow.FreezePanes = $true
        } else {
            $ws.Range('A1').Font.Bold = $true; $ws.Range('A1').Font.Size = 14
            $ws.Range('A6').Font.Bold = $true; $ws.Range('A13').Font.Bold = $true
        }
        $ws.UsedRange.Columns.AutoFit() | Out-Null
        if ($name -eq 'Summary') { $ws.Columns.Item(1).ColumnWidth = 160; $ws.Columns.Item(1).WrapText = $true }
    }
    $first.Delete()
    $cs = $wb.Worksheets.Item('Chart')
    $rows = $cs.UsedRange.Rows.Count; $cols = $cs.UsedRange.Columns.Count
    $chartObj = $cs.ChartObjects().Add(20, ($rows + 2) * 15, 900, 450)
    $ch = $chartObj.Chart
    $ch.ChartType = 65  # xlLineMarkers
    $ch.SetSourceData($cs.Range($cs.Cells.Item(1, 1), $cs.Cells.Item($rows, $cols)))
    $ch.PlotBy = 2  # columns
    # first column is the level axis, not a series
    if ($ch.SeriesCollection().Count -eq $cols) { $ch.SeriesCollection(1).Delete() }
    for ($s = 1; $s -le $ch.SeriesCollection().Count; $s++) {
        $ch.SeriesCollection($s).XValues = $cs.Range($cs.Cells.Item(2, 1), $cs.Cells.Item($rows, 1))
    }
    $ch.HasTitle = $true; $ch.ChartTitle.Text = 'Current (2.4.4): normal hits to kill an average enemy of the same level'
    $ch.Axes(1).HasTitle = $true; $ch.Axes(1).AxisTitle.Text = 'Level'
    $ch.Axes(2).HasTitle = $true; $ch.Axes(2).AxisTitle.Text = 'Hits to kill'
    $ch.Axes(2).MaximumScale = 20
    $wb.Worksheets.Item('Summary').Activate()
    $wb.SaveAs($Out, 51)
    $wb.Close($false)
} finally {
    $xl.Quit()
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($xl)
}
"saved $Out"
