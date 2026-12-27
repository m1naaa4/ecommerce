param([string]$BaseUrl = "http://localhost:5080")
$ErrorActionPreference = "Stop"
function Get-Page([string]$Path, $Session) {
    Invoke-WebRequest -Uri "$BaseUrl$Path" -WebSession $Session -UseBasicParsing -TimeoutSec 20
}
function Get-Token($Page) {
    $match = [regex]::Match($Page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (!$match.Success) { throw "Missing antiforgery token at $($Page.BaseResponse.RequestMessage.RequestUri)" }
    [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
}
function Post-Form([string]$Path, $Session, [hashtable]$Fields, $Page) {
    $Fields["__RequestVerificationToken"] = Get-Token $Page
    Invoke-WebRequest -Uri "$BaseUrl$Path" -Method Post -WebSession $Session -Body $Fields -UseBasicParsing -TimeoutSec 30
}
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$homePage = Get-Page "/" $session
if ($homePage.Content -notmatch "New arrivals") { throw "Homepage missing arrivals" }
$catalog = Get-Page "/Catalog?search=Shirt&size=S&sort=low" $session
if ($catalog.Content -notmatch "Relaxed Cotton Shirt") { throw "Search/filter failed" }
$detailLink = [regex]::Match($catalog.Content, 'href="(/Catalog/Details/\d+)"').Groups[1].Value
if (!$detailLink) { throw "No product details link" }
$detail = Get-Page $detailLink $session
$variant = [regex]::Match($detail.Content, '<option value="(\d+)" data-color=').Groups[1].Value
if (!$variant) { throw "No variant" }
$email = "verification-$([guid]::NewGuid().ToString('N'))@fashionstore.test"
$register = Get-Page "/Account/Register" $session
$profile = Post-Form "/Account/Register" $session @{Email=$email;Password="FashionStore!2026";FirstName="Verification";LastName="Client"} $register
if ($profile.Content -notmatch "Shipping addresses") { throw "Registration failed" }
$profile = Post-Form "/Account/Address" $session @{Line="12 Test Street";City="Paris";PostalCode="75001";Country="France"} $profile
if ($profile.Content -notmatch "12 Test Street") { throw "Address save failed" }
$detail = Get-Page $detailLink $session
$bag = Post-Form "/Bag/Add" $session @{variantId=$variant;quantity=2} $detail
if ($bag.Content -notmatch "Your shopping bag") { throw "Add to bag failed" }
$checkout = Get-Page "/Bag/Checkout" $session
$address = [regex]::Match($checkout.Content, '<option value="(\d+)">12 Test Street').Groups[1].Value
if (!$address) { throw "Address not found" }
$failed = Post-Form "/Bag/Confirm" $session @{addressId=$address;outcome="failure"} $checkout
if ($failed.Content -notmatch "Failed" -or $failed.Content -notmatch "PendingPayment") { throw "Failed payment not recorded" }
$checkout = Get-Page "/Bag/Checkout" $session
$paid = Post-Form "/Bag/Confirm" $session @{addressId=$address;outcome="success"} $checkout
if ($paid.Content -notmatch "Paid") { throw "Successful payment not recorded" }
$orderId = [regex]::Match($paid.BaseResponse.RequestMessage.RequestUri.AbsolutePath, '/Orders/Details/(\d+)').Groups[1].Value
if (!$orderId) { throw "Order id missing" }
$cancel = Post-Form "/Orders/Cancel" $session @{id=$orderId} $paid
if ($cancel.Content -notmatch "Cancelled") { throw "Cancellation failed" }
$detail = Get-Page $detailLink $session
$null = Post-Form "/Bag/Add" $session @{variantId=$variant;quantity=1} $detail
$checkout = Get-Page "/Bag/Checkout" $session
$second = Post-Form "/Bag/Confirm" $session @{addressId=$address;outcome="success"} $checkout
$shipId = [regex]::Match($second.BaseResponse.RequestMessage.RequestUri.AbsolutePath, '/Orders/Details/(\d+)').Groups[1].Value
if (!$shipId) { throw "Second order missing" }
try {
    $null = Get-Page "/Admin/Store" $session
    throw "Client unexpectedly accessed administration"
} catch {
    if ($_.Exception.Message -eq "Client unexpectedly accessed administration") { throw }
    if ([int]$_.Exception.Response.StatusCode -ne 403) { throw }
}
$logout = Get-Page "/Account/Profile" $session
$login = Post-Form "/Account/Logout" $session @{} $logout
$login = Get-Page "/Account/Login" $session
$admin = Post-Form "/Account/Login" $session @{Email="admin@fashionstore.test";Password="FashionStore!2026";ChooseRole="true";Mode="admin"} $login
$dashboard = Get-Page "/Admin/Store" $session
if ($dashboard.Content -notmatch "Store overview") { throw "Admin dashboard failed" }
$orderForm = Get-Page "/Admin/Store/Order/$shipId" $session
$shipped = Post-Form "/Admin/Store/Status" $session @{id=$shipId;status="Shipped"} $orderForm
if ($shipped.Content -notmatch "Shipped") { throw "Shipping failed" }
$delivered = Post-Form "/Admin/Store/Status" $session @{id=$shipId;status="Delivered"} $shipped
if ($delivered.Content -notmatch "Delivered") { throw "Delivery failed" }
$invalid = Post-Form "/Admin/Store/Status" $session @{id=$shipId;status="Paid"} $delivered
if ($invalid.Content -notmatch "Delivered") { throw "Invalid transition accepted" }
foreach ($path in @("/Admin/Store/Products","/Admin/Store/Categories","/Admin/Store/Variants","/Admin/Store/Stock","/Admin/Store/Promotions","/Admin/Store/Orders","/Admin/Store/Customers")) {
    $page = Get-Page $path $session
    if ($page.StatusCode -ne 200) { throw "Failed $path" }
}
Write-Output "Passed storefront, registration, address, bag, failed/successful payment, cancellation and admin pages. Test user $email, order $orderId."





