param(
    [string] $Exe = "publish/FocusTimer.exe"
)

Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes

$script:Passed = 0
$script:Failed = 0

function Assert-Step([string] $name, [bool] $condition) {
    if ($condition) {
        $script:Passed++
        Write-Output "PASS: $name"
    }
    else {
        $script:Failed++
        Write-Output "FAIL: $name"
    }
}

function Find-Element([System.Windows.Automation.AutomationElement] $root, [string] $name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Invoke-Button([System.Windows.Automation.AutomationElement] $root, [string] $name) {
    $element = Find-Element $root $name
    if ($null -eq $element) {
        return $false
    }
    $pattern = $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
    return $true
}

function Select-Nav([System.Windows.Automation.AutomationElement] $root, [string] $key) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "NavigationItem { Key = $key")
    # Name matching is prefix-based because the generated ToString includes the ViewModel.
    $items = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($item in $items) {
        if ($item.Current.Name -like "NavigationItem { Key = $key*") {
            $pattern = $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
            $pattern.Select()
            return $true
        }
    }
    return $false
}

function Find-TextContaining([System.Windows.Automation.AutomationElement] $root, [string] $fragment) {
    $items = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($item in $items) {
        if ($item.Current.ControlType -eq [System.Windows.Automation.ControlType]::Text -and
            $item.Current.Name -like "*$fragment*") {
            return $item.Current.Name
        }
    }
    return $null
}

function Find-FirstEdit([System.Windows.Automation.AutomationElement] $root) {
    $items = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($item in $items) {
        if ($item.Current.ControlType -eq [System.Windows.Automation.ControlType]::Edit) {
            return $item
        }
    }
    return $null
}

$proc = Start-Process -FilePath $Exe -PassThru
Start-Sleep -Seconds 4

$root = [System.Windows.Automation.AutomationElement]::RootElement
$windowCondition = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::NameProperty, "Focus Timer")
$window = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $windowCondition)
Assert-Step "Ventana principal visible" ($null -ne $window)

if ($null -eq $window) {
    Stop-Process -Id $proc.Id -Force
    Write-Output "UI QA ABORTED"
    exit 1
}

Assert-Step "Estado inicial LISTO" ($null -ne (Find-TextContaining $window "LISTO"))

Assert-Step "Clic Iniciar enfoque" (Invoke-Button $window "Iniciar enfoque")
Start-Sleep -Seconds 2
Assert-Step "Enfoque en curso" ($null -ne (Find-TextContaining $window "ENFOQUE EN CURSO"))

Assert-Step "Clic Pausar" (Invoke-Button $window "Pausar")
Start-Sleep -Milliseconds 600
Assert-Step "Enfoque en pausa" ($null -ne (Find-TextContaining $window "ENFOQUE EN PAUSA"))

Assert-Step "Clic Reanudar" (Invoke-Button $window "Reanudar")
Start-Sleep -Milliseconds 600
Assert-Step "Enfoque reanudado" ($null -ne (Find-TextContaining $window "ENFOQUE EN CURSO"))

Assert-Step "Clic Detener" (Invoke-Button $window "Detener")
Start-Sleep -Milliseconds 600
Assert-Step "Estado LISTO tras detener" ($null -ne (Find-TextContaining $window "LISTO"))

Assert-Step "Navegar a Panel" (Select-Nav $window "Panel")
Start-Sleep -Milliseconds 600
Assert-Step "Panel renderizado" ($null -ne (Find-TextContaining $window "PANEL DEL"))

Assert-Step "Navegar a Reglas" (Select-Nav $window "Reglas")
Start-Sleep -Milliseconds 600
Assert-Step "Reglas renderizadas" ($null -ne (Find-TextContaining $window "REGLAS DE"))

Assert-Step "Navegar a Ajustes" (Select-Nav $window "Ajustes")
Start-Sleep -Milliseconds 600
Assert-Step "Ajustes renderizados" ($null -ne (Find-TextContaining $window "AJUSTES"))

$focusBox = Find-FirstEdit $window
if ($null -ne $focusBox) {
    $valuePattern = $focusBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
    $valuePattern.SetValue("999")
    Assert-Step "Clic Guardar ajustes con valor invalido" (Invoke-Button $window "Guardar ajustes")
    Start-Sleep -Milliseconds 600
    Assert-Step "Valor invalido rechazado" ($null -ne (Find-TextContaining $window "Duraciones inv"))
    Assert-Step "Clic Recargar" (Invoke-Button $window "Recargar")
}

Stop-Process -Id $proc.Id -Force
Write-Output "UI QA: $script:Passed passed, $script:Failed failed"
if ($script:Failed -gt 0) { exit 1 }
