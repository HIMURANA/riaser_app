# Creates all ProBix WhatsApp message templates on the WhatsApp Business Account.
# Usage:  .\create-whatsapp-templates.ps1 -WabaId 123456789012345
# Token is read from appsettings.json (WhatsAppCloud:AccessToken) unless -Token is passed.
param(
    [Parameter(Mandatory)] [string] $WabaId,
    [string] $Token,
    [string] $ApiVersion = "v25.0",
    [string[]] $Only
)

if (-not $Token) {
    # appsettings.json contains // comments, so ConvertFrom-Json can't parse it
    $raw = Get-Content (Join-Path $PSScriptRoot "..\appsettings.json") -Raw
    $Token = [regex]::Match($raw, '"AccessToken"\s*:\s*"([^"]+)"').Groups[1].Value
}

# name, category, body (variables {{1}}.. numbered in order), example values
$templates = @(
    @{ name = "probix_lead_assigned"; category = "UTILITY"
       body = "New lead assigned to you by {{1}}. Client: {{2}}, Phone: {{3}}, Purpose: {{4}}, Property type: {{5}}, Area: {{6}}, Budget: {{7}}. Open ProBix to start follow-up."
       example = @("Rahim", "Karim Uddin", "01712345678", "Buy", "Apartment", "Gulshan", "5000000 - 8000000") }
    @{ name = "probix_leads_assigned_bulk"; category = "UTILITY"
       body = "Hello, {{1}} new leads were assigned to you by {{2}}. Open ProBix to view the details and start your follow-up. Thank you."
       example = @("5", "Rahim") }
    @{ name = "probix_followup_reminder"; category = "UTILITY"
       body = "Follow-up reminder for {{1}}. You have {{2}} follow-ups scheduled today: {{3}}. Open ProBix to mark these complete."
       example = @("Sunday, Sep 27, 2026", "3", "Karim Uddin - Call, Apex Tower - Visit") }
    @{ name = "probix_notice_v2"; category = "UTILITY"
       # Windows PowerShell 5.1 has no `u{...} escape (that's PS7+) and literal emoji glyphs in this
       # file risk mis-decoding depending on how the script is read — build code points explicitly.
       body = "$([char]::ConvertFromUtf32(0x1F4E2)) *NEW NOTICE* $([char]0x2014) {{1}}`n`n*{{2}}*`n`nOpen ProBix to read the full notice."
       example = @("$([char]::ConvertFromUtf32(0x1F534)) URGENT", "Office closed Friday") }
    @{ name = "probix_leave_submitted"; category = "UTILITY"
       body = "Your leave request has been submitted. Type: {{1}}, Dates: {{2}}, Status: Pending approval. You will get a message once HR reviews it."
       example = @("Casual Leave", "Oct 01 - Oct 03") }
    @{ name = "probix_leave_coverage"; category = "UTILITY"
       body = "Hello, {{1}} asked you to cover their responsibilities while on {{2}} ({{3}}). Please open ProBix to accept or decline this request."
       example = @("Rahim", "Casual Leave", "Oct 01 - Oct 03") }
    @{ name = "probix_leave_request_hr"; category = "UTILITY"
       body = "New leave request. Employee: {{1}}, Type: {{2}}, Dates: {{3}}, Reason: {{4}}. Open ProBix to approve or reject."
       example = @("Rahim", "Casual Leave", "Oct 01 - Oct 03", "Family event") }
    @{ name = "probix_leave_decision"; category = "UTILITY"
       body = "Your leave request was {{1}} by HR. Leave type: {{2}}. Dates: {{3}}. HR note: {{4}}. Open ProBix to see the full details of your request."
       example = @("approved", "Casual Leave", "Oct 01 - Oct 03", "Enjoy your time off") }
    @{ name = "probix_resignation_hr"; category = "UTILITY"
       body = "New resignation request. Employee: {{1}}, Last working day: {{2}}, Reason: {{3}}. Open ProBix to review."
       example = @("Rahim", "Oct 31, 2026", "Higher studies") }
    @{ name = "probix_resignation_decision"; category = "UTILITY"
       body = "Your resignation request was {{1}} by HR. Your last working day is {{2}}. HR note: {{3}}. Open ProBix to see the full details of your request."
       example = @("approved", "Oct 31, 2026", "Thank you for your service") }
    @{ name = "probix_payslip_ready"; category = "UTILITY"
       body = "Your payslip for {{1}} is ready. Net pay: {{2}}, Earnings: {{3}}, Deductions: {{4}}, Present days: {{5}} of {{6}}. Reply to this message to receive the full payslip PDF."
       example = @("September 2026", "45000.00", "50000.00", "5000.00", "24", "26") }
    @{ name = "probix_birthday_wish"; category = "MARKETING"
       body = "Happy birthday, {{1}}! Wishing you a fantastic year ahead, filled with success and happiness. Team ProBix"
       example = @("Rahim") }
    @{ name = "probix_anniversary_wish"; category = "MARKETING"
       body = "Happy work anniversary, {{1}}! Congratulations on completing {{2}} with us. Thank you for your dedication. Team ProBix"
       example = @("Rahim", "3 years") }
    @{ name = "probix_holiday_reminder"; category = "UTILITY"
       body = "Holiday reminder: tomorrow ({{1}}) is {{2}}. Enjoy your day off! Team ProBix"
       example = @("Friday, Oct 02", "Durga Puja") }
    @{ name = "probix_followup_missed"; category = "UTILITY"
       body = "Follow-up alert: the response deadline for {{1}}'s lead, assigned to {{2}}, has passed. It has been removed from their to-do list and needs to be reassigned. Open ProBix to reassign this lead."
       example = @("Karim Uddin", "Sohel Rana") }
    @{ name = "probix_junk_requested"; category = "UTILITY"
       body = "Junk request to review: {{1}} asked to junk lead #{{2}} (client: {{3}}). Reason: {{4}}. Please call the client, then approve the junk or reassign the lead in ProBix."
       example = @("Sohel Rana", "1024", "Karim Uddin", "Client already bought elsewhere") }
    @{ name = "probix_junk_approved"; category = "UTILITY"
       body = "Your junk request for lead #{{1}} (client: {{2}}) was approved by {{3}}. Note: {{4}}. The lead has been moved to junk in ProBix."
       example = @("1024", "Karim Uddin", "Rahim", "Client confirmed not interested") }
)

$uri = "https://graph.facebook.com/$ApiVersion/$WabaId/message_templates"

foreach ($t in $templates) {
    if ($Only -and $Only -notcontains $t.name) { continue }
    $payload = @{
        name                   = $t.name
        language               = "en_US"
        category               = $t.category
        allow_category_change  = $true
        components             = @(
            @{
                type    = "BODY"
                text    = $t.body
                example = @{ body_text = @(, [string[]]$t.example) }
            }
        )
    } | ConvertTo-Json -Depth 8

    # Send as explicit UTF-8 bytes with an explicit charset — a plain string -Body with
    # "application/json" (no charset) falls back to the system ANSI codepage under Windows
    # PowerShell 5.1, silently turning every non-ASCII character (emoji, Bengali, ...) into '?'.
    $payloadBytes = [System.Text.Encoding]::UTF8.GetBytes($payload)

    try {
        $r = Invoke-RestMethod -Method Post -Uri $uri -Headers @{ Authorization = "Bearer $Token" } `
             -ContentType "application/json; charset=utf-8" -Body $payloadBytes
        Write-Host ("OK    {0,-32} id={1} status={2} category={3}" -f $t.name, $r.id, $r.status, $r.category) -ForegroundColor Green
    } catch {
        $msg = ""
        if ($_.Exception.Response) {
            $msg = (New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd()
        }
        Write-Host ("FAIL  {0,-32} {1}" -f $t.name, $msg) -ForegroundColor Red
    }
}
