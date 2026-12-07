param(
    [string]$JsonPath = (Join-Path $PSScriptRoot '../App_Data/yeu_cau_giang_vien.json'),
    [string]$Database = 'EnglishListeningDb',
    [string]$MySqlPath = 'mysql',
    [string]$LoginPath = 'client'
)

$ErrorActionPreference = 'Stop'
$json = Get-Content -LiteralPath $JsonPath -Raw -Encoding UTF8
if (!$json.TrimStart().StartsWith('[')) {
    throw 'Expected a JSON array of pending instructor requests.'
}

# Chạy một lần sau migration, khi ứng dụng cũ đã dừng ghi tệp JSON.
# Mã hóa hex để truyền JSON qua stdin, tránh chèn dữ liệu trực tiếp vào cú pháp SQL.
$hex = [Convert]::ToHexString([Text.Encoding]::UTF8.GetBytes($json))
$sql = @"
INSERT INTO TaiKhoan (HoTen, TenDangNhap, Email, MatKhau, VaiTro, TrangThaiTK, ChoDuyet)
SELECT r.HoTen, r.TenDangNhap, r.Email, r.MatKhauDaBam, 'Instructor', 0, 1
FROM JSON_TABLE(CONVERT(UNHEX('$hex') USING utf8mb4), '`$[*]' COLUMNS (
    HoTen VARCHAR(100) PATH '`$.HoTen' ERROR ON EMPTY ERROR ON ERROR,
    TenDangNhap VARCHAR(50) PATH '`$.TenDangNhap' ERROR ON EMPTY ERROR ON ERROR,
    Email VARCHAR(150) PATH '`$.Email' ERROR ON EMPTY ERROR ON ERROR,
    MatKhauDaBam VARCHAR(255) PATH '`$.MatKhauDaBam' ERROR ON EMPTY ERROR ON ERROR
)) AS r
WHERE NOT EXISTS (
    SELECT 1 FROM TaiKhoan AS t
    WHERE t.VaiTro = 'Instructor' AND t.TenDangNhap = r.TenDangNhap AND t.Email = r.Email
      AND CAST(t.MatKhau AS BINARY) = CAST(r.MatKhauDaBam AS BINARY)
);
"@

$sql | & $MySqlPath "--login-path=$LoginPath" "--database=$Database" --default-character-set=utf8mb4 --batch
if ($LASTEXITCODE -ne 0) {
    throw 'MySQL could not import the instructor requests. The JSON file has been kept.'
}
Write-Output 'Pending instructor requests imported. The source JSON file was kept.'
