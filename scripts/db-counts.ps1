# Print the test-data counts of Northwind2 without showing the connection string.
# Reads the SQL auth from MVC_Sample_Core/MVC_Sample/appsettings.json (ConnectionString_SQL) and runs sqlcmd.
# Output: one line "Orders=.. OrderDetails=.. Customers=.. Products=.. UnitsInStock=.. Unshipped=.. MaxOrderID=..".
# Baseline: Orders=830 OrderDetails=2155 Customers=91 Products=77 UnitsInStock=3119 Unshipped=21 MaxOrderID=11077.
# Read-only (SELECT only). ASCII only (WinPS 5.1 safe). Exit 1 if the DB cannot be read.
# Never prints the file or the connection string (they hold the password).
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$cs = $null
try {
    $path = [System.IO.Path]::Combine($repo, 'MVC_Sample_Core', 'MVC_Sample', 'appsettings.json')
    $text = [System.IO.File]::ReadAllText($path)
    $m = [regex]::Match($text, '"ConnectionString_SQL"\s*:\s*"([^"]*)"')
    if ($m.Success) { $cs = $m.Groups[1].Value }
} catch { $cs = $null }
if (-not $cs) { Write-Output 'ERROR: ConnectionString_SQL not found in appsettings.json'; exit 1 }
$kv = @{}
foreach ($p in $cs.Split(';')) { $i = $p.IndexOf('='); if ($i -gt 0) { $kv[$p.Substring(0, $i).Trim().ToLower()] = $p.Substring($i + 1) } }
$server = $kv['data source']; if ($server -eq 'localhost') { $server = 'localhost,1433' }
$db = $kv['initial catalog']
$q = "SET NOCOUNT ON; SELECT 'Orders=' + CAST((SELECT COUNT(*) FROM Orders) AS varchar)" +
     " + ' OrderDetails=' + CAST((SELECT COUNT(*) FROM [Order Details]) AS varchar)" +
     " + ' Customers=' + CAST((SELECT COUNT(*) FROM Customers) AS varchar)" +
     " + ' Products=' + CAST((SELECT COUNT(*) FROM Products) AS varchar)" +
     " + ' UnitsInStock=' + CAST((SELECT SUM(UnitsInStock) FROM Products) AS varchar)" +
     " + ' Unshipped=' + CAST((SELECT COUNT(*) FROM Orders WHERE ShippedDate IS NULL) AS varchar)" +
     " + ' MaxOrderID=' + CAST((SELECT MAX(OrderID) FROM Orders) AS varchar)"
$env:SQLCMDPASSWORD = $kv['password']
$ErrorActionPreference = 'Continue'   # sqlcmd's stderr must not throw (WinPS 5.1); judged by exit code below
try {
    $out = & sqlcmd -S $server -U $kv['user id'] -C -d $db -h -1 -l 10 -b -Q $q 2>&1
    $code = $LASTEXITCODE
} finally { Remove-Item Env:SQLCMDPASSWORD -ErrorAction SilentlyContinue }
if ($code -ne 0) { Write-Output ('ERROR: cannot read ' + $db + ' on ' + $server + ' (sqlcmd exit ' + $code + ')'); exit 1 }
Write-Output (($out | Where-Object { $_ -match 'Orders=' }) -join '').Trim()
