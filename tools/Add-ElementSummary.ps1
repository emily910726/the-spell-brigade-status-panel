<#
.SYNOPSIS
Adds the element summary to the timer-patched StatusPanel 0.4.0.
#>
param(
 [Parameter(Mandatory=$true)][string]$GameDirectory,
 [Parameter(Mandatory=$true)][string]$InputDll,
 [Parameter(Mandatory=$true)][string]$HelperDll,
 [Parameter(Mandatory=$true)][string]$OutputDll
)
$ErrorActionPreference='Stop'
$game=(Resolve-Path -LiteralPath $GameDirectory).Path
if((Get-FileHash -LiteralPath $InputDll).Hash -ne 'ABC1FD936878C76EFEF521FAE333F24FD4FFA4D9B2F16FE6608BF91DC3CDA9A3'){throw 'Expected the timer-patched 0.4.0 DLL distributed by this repository before 0.4.1.'}
Add-Type -Path "$game\BepInEx\core\Mono.Cecil.dll"
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($InputDll)
$h=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($HelperDll)
$mod=$a.MainModule
$helper=$h.MainModule.Types | Where-Object FullName -eq 'StatusPanelElements.ElementSummary'
$init=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Initialize'))
$tick=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Tick'))
$summary=$mod.ImportReference(($helper.Methods | Where-Object Name -eq 'Build'))
$snap=$mod.Types | Where-Object Name -eq 'Snapshot'
($snap.Methods | Where-Object Name -eq 'FindLocal').IsAssembly=$true
$panel=$mod.Types | Where-Object Name -eq 'PanelBehaviour'
$plugin=$mod.Types | Where-Object Name -eq 'Plugin'
$row=$mod.Types | Where-Object Name -eq 'RowData'
if(-not ($snap.Methods | Where-Object Name -eq 'GetRunTimeLabel')){throw 'Expected timer-patched StatusPanel'}
if($mod.AssemblyReferences | Where-Object Name -eq 'StatusPanel.Elements' | Select-Object -Skip 1){throw 'Already patched'}
$load=$plugin.Methods | Where-Object Name -eq 'Load'
$il=$load.Body.GetILProcessor();$ret=$load.Body.Instructions[$load.Body.Instructions.Count-1]
$il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldsfld,($plugin.Fields | Where-Object Name -eq 'Logger')))
$il.InsertBefore($ret,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$init))
$update=$panel.Methods | Where-Object Name -eq 'Update'
$il=$update.Body.GetILProcessor();$first=$update.Body.Instructions[0]
$il.InsertBefore($first,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,($snap.Methods | Where-Object Name -eq 'FindLocal')))
$il.InsertBefore($first,[Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$tick))
$build=$snap.Methods | Where-Object Name -eq 'Build'
$ret=$build.Body.Instructions[$build.Body.Instructions.Count-1]
$insert=($build.Body.Instructions | Where-Object {$_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -eq 'Insert'} | Select-Object -First 1).Operand
$stats=($build.Body.Instructions | Where-Object {$_.OpCode.Code -eq 'Stfld' -and $_.Operand.Name -eq 'ps'} | Select-Object -First 1).Operand
$ctor=$row.Methods | Where-Object Name -eq '.ctor'
$text=$row.Fields | Where-Object Name -eq 'Text'
$new=@(
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_1),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Newobj,$ctor),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldloc_0),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld,$stats),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call,$summary),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Stfld,$text),
 [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Callvirt,$insert)
)
$il=$build.Body.GetILProcessor();foreach($i in $new){$il.InsertBefore($ret,$i)}
foreach($i in ($panel.Methods | Where-Object Name -eq 'CreateUi').Body.Instructions){if($i.OpCode.Code -eq 'Ldstr' -and $i.Operand -like '*F6 / L3+R3*'){$i.Operand='<color=#ffd866>状态面板</color>'}}
foreach($attr in $plugin.CustomAttributes){if($attr.AttributeType.Name -eq 'BepInPlugin'){$arg=$attr.ConstructorArguments[2];$attr.ConstructorArguments[2]=[Mono.Cecil.CustomAttributeArgument]::new($arg.Type,'0.4.1')}}
($plugin.Fields | Where-Object Name -eq 'Version').Constant='0.4.1'
foreach($i in $load.Body.Instructions){if($i.OpCode.Code -eq 'Ldstr' -and $i.Operand -like 'Status Panel 0.4.0 loaded*'){$i.Operand='Status Panel 0.4.1 loaded: timer and element summary.'}}
$a.Write($OutputDll);$a.Dispose();$h.Dispose()
'Patched StatusPanel 0.4.1: timer, element summary, hint removed.'
