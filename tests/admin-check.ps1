param([string]$BaseUrl = "http://localhost:5080")
$ErrorActionPreference = "Stop"
function Page([string]$Path, $Session) { Invoke-WebRequest "$BaseUrl$Path" -WebSession $Session -UseBasicParsing -TimeoutSec 20 }
function Post([string]$Path, $Session, [hashtable]$Fields, $Form) {
    $token = [regex]::Match($Form.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value
    if (!$token) { throw "Missing token for $Path" }
    $Fields["__RequestVerificationToken"] = [System.Net.WebUtility]::HtmlDecode($token)
    Invoke-WebRequest "$BaseUrl$Path" -Method Post -WebSession $Session -Body $Fields -UseBasicParsing -TimeoutSec 30
}
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$login = Page "/Account/Login" $session
$null = Post "/Account/Login" $session @{Email="admin@fashionstore.test";Password="FashionStore!2026";ChooseRole="true";Mode="admin"} $login
$tag = "Verification-$([guid]::NewGuid().ToString('N').Substring(0,8))"
$form = Page "/Admin/Store/Category" $session
$categories = Post "/Admin/Store/Category" $session @{Name=$tag;Active="true"} $form
if ($categories.Content -notmatch $tag) { throw "Category create failed" }
$categoryId = [regex]::Match($categories.Content, 'href="/Admin/Store/Category/(\d+)"[^>]*>Edit</a></td></tr>\s*</tbody>').Groups[1].Value
if (!$categoryId) {
    $row = [regex]::Match($categories.Content, "<tr><td>$tag</td>.*?</tr>", [System.Text.RegularExpressions.RegexOptions]::Singleline).Value
    $categoryId = [regex]::Match($row, '/Admin/Store/Category/(\d+)').Groups[1].Value
}
if (!$categoryId) { throw "Category id missing" }
$form = Page "/Admin/Store/Product" $session
$products = Post "/Admin/Store/Product" $session @{Name=$tag;Description="Test garment";Price="25.00";CategoryId=$categoryId;Active="true"} $form
$row = [regex]::Match($products.Content, "<tr><td>$tag</td>.*?</tr>", [System.Text.RegularExpressions.RegexOptions]::Singleline).Value
$productId = [regex]::Match($row, '/Admin/Store/Product/(\d+)').Groups[1].Value
if (!$productId) { throw "Product create failed" }
$form = Page "/Admin/Store/Variant" $session
$variants = Post "/Admin/Store/Variant" $session @{ProductId=$productId;Size="M";Color="Black";Sku=$tag;Stock=4} $form
$row = [regex]::Match($variants.Content, "<tr><td>$tag</td>.*?</tr>", [System.Text.RegularExpressions.RegexOptions]::Singleline).Value
$variantId = [regex]::Match($row, '/Admin/Store/Variant/(\d+)').Groups[1].Value
if (!$variantId) { throw "Variant create failed" }
$form = Page "/Admin/Store/Variant/$variantId" $session
$version = [System.Net.WebUtility]::HtmlDecode([regex]::Match($form.Content, 'name="Version"[^>]*value="([^"]+)"').Groups[1].Value)
$null = Post "/Admin/Store/Variant" $session @{Id=$variantId;Version=$version;ProductId=$productId;Size="M";Color="Black";Sku=$tag;Stock=7} $form
$stock = Page "/Admin/Store/Stock" $session
if ($stock.Content -notmatch "Admin adjustment") { throw "Stock movement missing" }
$form = Page "/Admin/Store/Promotion" $session
$promos = Post "/Admin/Store/Promotion" $session @{Name=$tag;Kind="Code";Code=$tag;Amount="10";IsFixed="false";Starts="2026-01-01T00:00";Ends="2030-01-01T00:00";Active="true"} $form
if ($promos.Content -notmatch $tag) { throw "Promotion create failed" }
$row = [regex]::Match($promos.Content, "<tr><td>$tag</td>.*?</tr>", [System.Text.RegularExpressions.RegexOptions]::Singleline).Value
$promotionId = [regex]::Match($row, '/Admin/Store/Promotion/(\d+)').Groups[1].Value
if (!$promotionId) { throw "Promotion id missing" }
$form = Page "/Admin/Store/Promotion/$promotionId" $session
$null = Post "/Admin/Store/Promotion" $session @{Id=$promotionId;Name=$tag;Kind="Code";Code=$tag;Amount="10";IsFixed="false";Starts="2026-01-01T00:00";Ends="2030-01-01T00:00";Active="false"} $form
$form = Page "/Admin/Store/Product/$productId" $session
$token = [System.Net.WebUtility]::HtmlDecode([regex]::Match($form.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value)
$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.CookieContainer = $session.Cookies
$client = [System.Net.Http.HttpClient]::new($handler)
$multipart = [System.Net.Http.MultipartFormDataContent]::new()
try {
    $fields = @{Id=$productId;Name=$tag;Description="Test garment";Price="25.00";CategoryId=$categoryId;Active="true";__RequestVerificationToken=$token}
    foreach ($key in $fields.Keys) { $multipart.Add([System.Net.Http.StringContent]::new([string]$fields[$key]), $key) }
    $bytes = [Convert]::FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRZkAAAAASUVORK5CYII=")
    $image = [System.Net.Http.ByteArrayContent]::new($bytes)
    $image.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::new("image/png")
    $multipart.Add($image, "Image", "test.png")
    $response = $client.PostAsync("$BaseUrl/Admin/Store/Product", $multipart).GetAwaiter().GetResult()
    if (!$response.IsSuccessStatusCode) { throw "Upload returned $($response.StatusCode)" }
    $form = Page "/Admin/Store/Product/$productId" $session
    if ($form.Content -notmatch "/uploads/") { throw "Image upload failed" }
} finally {
    $multipart.Dispose(); $client.Dispose(); $handler.Dispose()
}
$null = Post "/Admin/Store/Product" $session @{Id=$productId;Name=$tag;Description="Test garment";Price="25.00";CategoryId=$categoryId;Active="false"} $form
$form = Page "/Admin/Store/Category/$categoryId" $session
$null = Post "/Admin/Store/Category" $session @{Id=$categoryId;Name=$tag;Active="false"} $form
Write-Output "Admin category, product, variant, stock history and promotion CRUD passed. Test records deactivated where applicable."



