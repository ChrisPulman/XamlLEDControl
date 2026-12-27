# Clipboard text may include a BOM, zero-width spaces or directional marks.
function Format-CertumInput([string]$Value) {
    ($Value -replace '\p{Cf}', '').Trim()
}

function Set-CertumSigningInputs {
    $email = Format-CertumInput $env:CERTUM_USER_ID
    $otp = Format-CertumInput $env:CERTUM_OTP_URI
    if ($email -notmatch '^[^@\s]+@[^@\s]+$') {
        throw 'CERTUM_USER_ID must be a SimplySign email address without embedded spaces.'
    }

    # SafeSign accepts either a Base32 key or a TOTP URI. Only normalize fields it consumes.
    $settings = @{}
    $account = 'no email label'
    if ($otp -imatch '(?s)^otpauth://totp/([^?]*)\?(.+)$') {
        $label = [uri]::UnescapeDataString($Matches[1])
        $query = $Matches[2]
        $address = Format-CertumInput ($label.Split(':')[-1])
        if ($address -match '^[^@\s]+@[^@\s]+$') {
            if ($address -ceq $email) { $account = 'exact match' }
            elseif ($address -ieq $email) { $account = 'case differs' }
            else { $account = 'different email' }
        }
        foreach ($pair in $query.Split('&')) {
            $key, $value = $pair -split '=', 2
            $key = (Format-CertumInput $key).ToLowerInvariant()
            if ($key -notin 'secret', 'algorithm', 'digits', 'period') { continue }
            if ($settings.ContainsKey($key)) { throw "Duplicate $key in CERTUM_OTP_URI." }
            $settings[$key] = Format-CertumInput ([uri]::UnescapeDataString([string]$value))
        }
    }
    elseif ($otp.Contains('://')) {
        throw 'CERTUM_OTP_URI must be a TOTP enrollment URI or a Base32 key.'
    }
    else { $settings.secret = $otp }

    $secret = ([string]$settings.secret -replace '\s', '').ToUpperInvariant()
    if ($secret -cnotmatch '^[A-Z2-7]{2,}={0,6}$') {
        throw 'CERTUM_OTP_URI is missing a valid Base32 secret. Check the SimplySign enrollment.'
    }
    # Use the same defaults as SafeSign 1.5.0 for omitted settings.
    $algorithm = ($settings.algorithm ?? 'SHA256').ToUpperInvariant()
    $digits = $settings.digits ?? '6'
    $period = $settings.period ?? '30'
    if ($algorithm -cnotmatch '^SHA(1|256|512)$' -or $digits -cnotmatch '^[678]$' -or
        $period -cnotmatch '^[1-9][0-9]{0,8}$') {
        throw 'Check the algorithm, digits and period in CERTUM_OTP_URI.'
    }

    # Preserve the registered account spelling. The URI label is descriptive only.
    $env:CERTUM_USER_ID = $email
    $env:CERTUM_OTP_URI = "otpauth://totp/Certum?secret=$secret&algorithm=$algorithm&digits=$digits&period=$period"
    if ($env:GITHUB_ACTIONS -eq 'true') {
        foreach ($value in @($email, $secret, $env:CERTUM_OTP_URI)) {
            Write-Host "::add-mask::$($value.Replace('%', '%25'))"
        }
    }
    Write-Host "SimplySign account label ($account). TOTP uses $algorithm, $digits digits, $period seconds."
}
